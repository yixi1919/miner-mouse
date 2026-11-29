using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MinerMouse.World.Grid;

[Flags]
public enum GridCellFlags : byte
{
    None = 0,
    NavigationBlocked = 1 << 0,
    ResourceOccupied = 1 << 1,
    BakedNavigationBlocked = 1 << 2
}

public partial class SharedGrid2D : Node2D
{
    [Signal]
    public delegate void NavigationDataChangedEventHandler(int revision);

    [Export] public SharedGridConfig? Config { get; set; }
    [Export] public bool UseBoundsShape { get; set; } = true;
    [Export] public NodePath BoundsShapePath { get; set; } = "../CameraBounds/CollisionShape2D";
    [Export] public bool DrawDebugGrid { get; set; }
    [Export] public Color DebugGridColor { get; set; } = new(0.34f, 0.58f, 0.72f, 0.18f);

    public int CellSize => Config?.CellSize ?? 0;
    public Vector2I GridDimensions { get; private set; }
    public int CellCount => GridDimensions.X * GridDimensions.Y;
    public Vector2I FlowTargetCell { get; private set; } = new(-1, -1);
    public int NavigationRevision { get; private set; }
    public Rect2 WorldBounds { get; private set; }

    private GridCellFlags[] _cellFlags = Array.Empty<GridCellFlags>();
    private byte[] _traversalCosts = Array.Empty<byte>();
    private float[] _integrationCosts = Array.Empty<float>();
    private Vector2[] _flowDirections = Array.Empty<Vector2>();

    public override void _Ready()
    {
        if (Config is null || Config.CellSize <= 0)
        {
            GD.PushError($"{Name} requires a valid SharedGridConfig.");
            SetProcess(false);
            return;
        }

        WorldBounds = ResolveWorldBounds();
        if (WorldBounds.Size.X <= 0f || WorldBounds.Size.Y <= 0f)
        {
            GD.PushError($"{Name} requires positive world bounds.");
            SetProcess(false);
            return;
        }
        GridDimensions = new Vector2I(
            Mathf.CeilToInt(WorldBounds.Size.X / Config.CellSize),
            Mathf.CeilToInt(WorldBounds.Size.Y / Config.CellSize));
        _cellFlags = new GridCellFlags[CellCount];
        _traversalCosts = new byte[CellCount];
        _integrationCosts = new float[CellCount];
        _flowDirections = new Vector2[CellCount];
        ResetNavigationData();
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!DrawDebugGrid || Config is null) return;
        for (int column = 0; column <= GridDimensions.X; column++)
        {
            float x = WorldBounds.Position.X + Mathf.Min(column * Config.CellSize, WorldBounds.Size.X);
            DrawLine(ToLocal(new Vector2(x, WorldBounds.Position.Y)), ToLocal(new Vector2(x, WorldBounds.End.Y)), DebugGridColor, 1f);
        }
        for (int row = 0; row <= GridDimensions.Y; row++)
        {
            float y = WorldBounds.Position.Y + Mathf.Min(row * Config.CellSize, WorldBounds.Size.Y);
            DrawLine(ToLocal(new Vector2(WorldBounds.Position.X, y)), ToLocal(new Vector2(WorldBounds.End.X, y)), DebugGridColor, 1f);
        }
    }

    public bool IsCellInBounds(Vector2I cell) =>
        cell.X >= 0 && cell.Y >= 0 && cell.X < GridDimensions.X && cell.Y < GridDimensions.Y;

    public Vector2I WorldToCell(Vector2 worldPosition)
    {
        if (Config is null) return new Vector2I(-1, -1);
        Vector2 local = worldPosition - WorldBounds.Position;
        if (local.X < 0f || local.Y < 0f || local.X >= WorldBounds.Size.X || local.Y >= WorldBounds.Size.Y)
            return new Vector2I(-1, -1);
        return new Vector2I(Mathf.FloorToInt(local.X / Config.CellSize), Mathf.FloorToInt(local.Y / Config.CellSize));
    }

    public Vector2 CellToWorldCenter(Vector2I cell) => Config is null
        ? Vector2.Zero
        : WorldBounds.Position + new Vector2((cell.X + 0.5f) * Config.CellSize, (cell.Y + 0.5f) * Config.CellSize);

    public Vector2 SnapWorldToCellCenter(Vector2 worldPosition)
    {
        Vector2I cell = WorldToCell(worldPosition);
        return IsCellInBounds(cell) ? CellToWorldCenter(cell) : worldPosition;
    }

    public Rect2 GetCellWorldRect(Vector2I cell)
    {
        if (Config is null || !IsCellInBounds(cell)) return new Rect2();
        Vector2 position = WorldBounds.Position + new Vector2(cell.X, cell.Y) * Config.CellSize;
        Vector2 remaining = WorldBounds.End - position;
        return new Rect2(position, new Vector2(Mathf.Min(Config.CellSize, remaining.X), Mathf.Min(Config.CellSize, remaining.Y)));
    }

    public int CellToIndex(Vector2I cell) => IsCellInBounds(cell) ? cell.Y * GridDimensions.X + cell.X : -1;

    public bool TryIndexToCell(int index, out Vector2I cell)
    {
        if (index < 0 || index >= CellCount)
        {
            cell = new Vector2I(-1, -1);
            return false;
        }
        cell = new Vector2I(index % GridDimensions.X, index / GridDimensions.X);
        return true;
    }

    public GridCellFlags GetCellFlags(Vector2I cell)
    {
        int index = CellToIndex(cell);
        return index >= 0 ? _cellFlags[index] : GridCellFlags.NavigationBlocked;
    }

    public void SetCellFlag(Vector2I cell, GridCellFlags flag, bool enabled)
    {
        int index = CellToIndex(cell);
        if (index < 0) return;
        GridCellFlags previous = _cellFlags[index];
        _cellFlags[index] = enabled ? previous | flag : previous & ~flag;
        GridCellFlags navigationFlags = GridCellFlags.NavigationBlocked | GridCellFlags.BakedNavigationBlocked;
        if (_cellFlags[index] != previous && (flag & navigationFlags) != 0) MarkNavigationDirty();
    }

    public void ReplaceBakedNavigationObstacles(IEnumerable<Vector2I> blockedCells)
    {
        bool changed = false;
        for (int index = 0; index < _cellFlags.Length; index++)
        {
            GridCellFlags previous = _cellFlags[index];
            _cellFlags[index] &= ~GridCellFlags.BakedNavigationBlocked;
            changed |= _cellFlags[index] != previous;
        }

        foreach (Vector2I cell in blockedCells)
        {
            int index = CellToIndex(cell);
            if (index < 0) continue;
            GridCellFlags previous = _cellFlags[index];
            _cellFlags[index] |= GridCellFlags.BakedNavigationBlocked;
            changed |= _cellFlags[index] != previous;
        }

        if (changed) MarkNavigationDirty();
    }

    public bool CanSpawnResource(Vector2I cell)
    {
        GridCellFlags flags = GetCellFlags(cell);
        return IsCellInBounds(cell) &&
            (flags & (GridCellFlags.NavigationBlocked | GridCellFlags.BakedNavigationBlocked |
                GridCellFlags.ResourceOccupied)) == GridCellFlags.None;
    }

    public bool TryReserveResourceCell(Vector2I cell)
    {
        if (!CanSpawnResource(cell)) return false;
        SetCellFlag(cell, GridCellFlags.ResourceOccupied, true);
        return true;
    }

    public void ReleaseResourceCell(Vector2I cell) => SetCellFlag(cell, GridCellFlags.ResourceOccupied, false);

    public void SetTraversalCost(Vector2I cell, int cost)
    {
        int index = CellToIndex(cell);
        if (index < 0) return;
        byte nextCost = (byte)Mathf.Clamp(cost, 1, 255);
        if (_traversalCosts[index] == nextCost) return;
        _traversalCosts[index] = nextCost;
        MarkNavigationDirty();
    }

    public int GetTraversalCost(Vector2I cell)
    {
        int index = CellToIndex(cell);
        return index >= 0 ? _traversalCosts[index] : 255;
    }

    public bool IsNavigationBlocked(Vector2I cell) => !IsCellInBounds(cell) ||
        (GetCellFlags(cell) & (GridCellFlags.NavigationBlocked | GridCellFlags.BakedNavigationBlocked)) !=
        GridCellFlags.None;

    public Godot.Collections.Array<Vector2I> GetFlowNeighbors(Vector2I cell)
    {
        var neighbors = new Godot.Collections.Array<Vector2I>();
        AddNeighborIfValid(neighbors, cell + Vector2I.Left);
        AddNeighborIfValid(neighbors, cell + Vector2I.Right);
        AddNeighborIfValid(neighbors, cell + Vector2I.Up);
        AddNeighborIfValid(neighbors, cell + Vector2I.Down);
        if (Config?.AllowDiagonalFlow == true)
        {
            AddNeighborIfValid(neighbors, cell + new Vector2I(-1, -1));
            AddNeighborIfValid(neighbors, cell + new Vector2I(1, -1));
            AddNeighborIfValid(neighbors, cell + new Vector2I(-1, 1));
            AddNeighborIfValid(neighbors, cell + new Vector2I(1, 1));
        }
        return neighbors;
    }

    public void BeginFlowField(Vector2I targetCell)
    {
        FlowTargetCell = IsCellInBounds(targetCell) ? targetCell : new Vector2I(-1, -1);
        Array.Fill(_integrationCosts, float.PositiveInfinity);
        Array.Fill(_flowDirections, Vector2.Zero);
        if (IsCellInBounds(FlowTargetCell)) _integrationCosts[CellToIndex(FlowTargetCell)] = 0f;
    }

    public float GetIntegrationCost(Vector2I cell)
    {
        int index = CellToIndex(cell);
        return index >= 0 ? _integrationCosts[index] : float.PositiveInfinity;
    }

    public void SetIntegrationCost(Vector2I cell, float cost)
    {
        int index = CellToIndex(cell);
        if (index >= 0) _integrationCosts[index] = Mathf.Max(0f, cost);
    }

    public Vector2 GetFlowDirection(Vector2I cell)
    {
        int index = CellToIndex(cell);
        return index >= 0 ? _flowDirections[index] : Vector2.Zero;
    }

    public void SetFlowDirection(Vector2I cell, Vector2 direction)
    {
        int index = CellToIndex(cell);
        if (index >= 0) _flowDirections[index] = direction.IsZeroApprox() ? Vector2.Zero : direction.Normalized();
    }

    public void ResetNavigationData()
    {
        byte defaultCost = (byte)Mathf.Clamp(Config?.DefaultTraversalCost ?? 1, 1, 255);
        Array.Fill(_traversalCosts, defaultCost);
        Array.Fill(_integrationCosts, float.PositiveInfinity);
        Array.Fill(_flowDirections, Vector2.Zero);
        FlowTargetCell = new Vector2I(-1, -1);
        MarkNavigationDirty();
    }

    public void MarkNavigationDirty()
    {
        NavigationRevision++;
        EmitSignal(SignalName.NavigationDataChanged, NavigationRevision);
    }

    private void AddNeighborIfValid(Godot.Collections.Array<Vector2I> neighbors, Vector2I cell)
    {
        if (IsCellInBounds(cell)) neighbors.Add(cell);
    }

    private Rect2 ResolveWorldBounds()
    {
        if (UseBoundsShape && !BoundsShapePath.IsEmpty &&
            GetNodeOrNull<CollisionShape2D>(BoundsShapePath) is { Shape: RectangleShape2D rectangle } shape)
        {
            Vector2 half = rectangle.Size * 0.5f;
            Vector2[] corners =
            {
                shape.GlobalTransform * new Vector2(-half.X, -half.Y),
                shape.GlobalTransform * new Vector2(half.X, -half.Y),
                shape.GlobalTransform * new Vector2(half.X, half.Y),
                shape.GlobalTransform * new Vector2(-half.X, half.Y)
            };
            float minX = corners.Min(point => point.X);
            float maxX = corners.Max(point => point.X);
            float minY = corners.Min(point => point.Y);
            float maxY = corners.Max(point => point.Y);
            return new Rect2(minX, minY, maxX - minX, maxY - minY);
        }
        return new Rect2(Config!.WorldOrigin, Config.WorldSize).Abs();
    }
}
