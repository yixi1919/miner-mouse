using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MinerMouse.World.Grid;

public partial class FlowFieldManager : Node2D
{
    [Export] public NodePath GridPath { get; set; } = "../SharedGrid";
    [Export] public NodePath TargetPath { get; set; } = new();
    [Export(PropertyHint.Range, "0.05,2,0.05")] public float UpdateInterval { get; set; } = 0.2f;
    [Export] public bool AutoBakeObstacleGroup { get; set; } = true;
    [Export] public bool BakeTileMapCollisionCells { get; set; } = true;
    [Export] public bool BakeStaticPhysicsColliders { get; set; } = true;
    [Export(PropertyHint.Layers2DPhysics)] public uint ObstacleCollisionMask { get; set; } = 1;
    [Export] public StringName ObstacleGroup { get; set; } = "flow_obstacle";
    [Export(PropertyHint.Range, "0,70,1")] public float NavigationAgentRadius { get; set; } = 28f;
    [Export(PropertyHint.Range, "0,35,1")] public float NavigationSafetyMargin { get; set; } = 12f;
    [Export(PropertyHint.Range, "1,16,1")] public int RecoverySearchRadius { get; set; } = 6;
    [Export] public bool DrawDebugFlow { get; set; }
    [Export] public Key DebugToggleKey { get; set; } = Key.F3;
    [Export] public Color DebugFlowColor { get; set; } = new(0.2f, 0.9f, 1f, 0.65f);
    [Export] public Color DebugBlockedColor { get; set; } = new(1f, 0.15f, 0.15f, 0.2f);

    public SharedGrid2D? Grid { get; private set; }
    public Node2D? Target { get; private set; }
    public bool IsActive => Grid is not null && Target is not null && Grid.IsCellInBounds(Grid.FlowTargetCell);
    public bool IsDirty => _isDirty;
    public int BuildRevision { get; private set; }
    public int LastBakedObstacleCellCount { get; private set; }
    public int LastBakedTileMapCellCount { get; private set; }

    private float _updateRemaining;
    private bool _isDirty = true;
    private bool _isBaking;
    private bool _obstacleBakeQueued;
    private Vector2I _lastTargetCell = new(-1, -1);

    public override void _Ready()
    {
        Grid = GetNodeOrNull<SharedGrid2D>(GridPath);
        if (Grid is null)
        {
            GD.PushError($"{Name} requires a SharedGrid2D at GridPath.");
            SetProcess(false);
            return;
        }

        Grid.NavigationDataChanged += OnNavigationDataChanged;
        GetTree().NodeAdded += OnTreeNodeAdded;
        GetTree().NodeRemoved += OnTreeNodeRemoved;
        AddToGroup("flow_field_manager");
        ResolveTarget();
        _obstacleBakeQueued = true;
        SetPhysicsProcess(true);
    }

    public override void _ExitTree()
    {
        if (Grid is not null) Grid.NavigationDataChanged -= OnNavigationDataChanged;
        GetTree().NodeAdded -= OnTreeNodeAdded;
        GetTree().NodeRemoved -= OnTreeNodeRemoved;
    }

    public override void _Process(double delta)
    {
        if (Grid is null) return;
        if (Target is null || !IsInstanceValid(Target)) ResolveTarget();
        if (Target is null) return;

        _updateRemaining -= (float)delta;
        Vector2I targetCell = ResolveNavigationTargetCell(Target.GlobalPosition);
        if (_updateRemaining <= 0f || targetCell != _lastTargetCell || _isDirty)
        {
            RebuildNow();
            _updateRemaining = Mathf.Max(0.05f, UpdateInterval);
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_obstacleBakeQueued) return;
        _obstacleBakeQueued = false;
        SetPhysicsProcess(false);
        BakeObstacles();
    }

    public override void _UnhandledKeyInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventKey { Pressed: true, Echo: false } key || key.Keycode != DebugToggleKey) return;
        DrawDebugFlow = !DrawDebugFlow;
        Grid!.DrawDebugGrid = DrawDebugFlow;
        Grid.QueueRedraw();
        QueueRedraw();
        GetViewport().SetInputAsHandled();
    }

    public override void _Draw()
    {
        if (!DrawDebugFlow || Grid is null) return;
        for (int index = 0; index < Grid.CellCount; index++)
        {
            if (!Grid.TryIndexToCell(index, out Vector2I cell)) continue;
            Rect2 rect = Grid.GetCellWorldRect(cell);
            if (Grid.IsNavigationBlocked(cell))
            {
                DrawRect(new Rect2(ToLocal(rect.Position), rect.Size), DebugBlockedColor);
                continue;
            }

            Vector2 direction = Grid.GetFlowDirection(cell);
            if (direction.IsZeroApprox()) continue;
            Vector2 center = ToLocal(Grid.CellToWorldCenter(cell));
            DrawLine(center, center + direction * Grid.CellSize * 0.32f, DebugFlowColor, 2f);
        }
    }

    public void SetTarget(Node2D? target)
    {
        Target = target;
        _lastTargetCell = new Vector2I(-1, -1);
        _isDirty = true;
    }

    public void MarkDirty() => _isDirty = true;

    public void RequestObstacleBake()
    {
        QueueObstacleBake();
    }

    public Vector2 GetDirection(Vector2 worldPosition)
    {
        if (!IsActive || Grid is null) return Vector2.Zero;
        Vector2I cell = Grid.WorldToCell(worldPosition);
        if (!Grid.IsCellInBounds(cell)) return Vector2.Zero;
        return Grid.IsNavigationBlocked(cell)
            ? GetRecoveryDirection(worldPosition, cell)
            : Grid.GetFlowDirection(cell);
    }

    private Vector2 GetRecoveryDirection(Vector2 worldPosition, Vector2I blockedCell)
    {
        for (int radius = 1; radius <= RecoverySearchRadius; radius++)
        {
            Vector2 bestCenter = Vector2.Zero;
            float bestDistanceSquared = float.PositiveInfinity;
            float bestIntegrationCost = float.PositiveInfinity;

            for (int y = blockedCell.Y - radius; y <= blockedCell.Y + radius; y++)
            for (int x = blockedCell.X - radius; x <= blockedCell.X + radius; x++)
            {
                if (Math.Max(Math.Abs(x - blockedCell.X), Math.Abs(y - blockedCell.Y)) != radius) continue;
                Vector2I candidate = new(x, y);
                if (!Grid!.IsCellInBounds(candidate) || Grid.IsNavigationBlocked(candidate)) continue;

                float integrationCost = Grid.GetIntegrationCost(candidate);
                if (float.IsPositiveInfinity(integrationCost)) continue;
                Vector2 center = Grid.CellToWorldCenter(candidate);
                float distanceSquared = worldPosition.DistanceSquaredTo(center);
                if (distanceSquared > bestDistanceSquared ||
                    (Mathf.IsEqualApprox(distanceSquared, bestDistanceSquared) &&
                     integrationCost >= bestIntegrationCost)) continue;

                bestCenter = center;
                bestDistanceSquared = distanceSquared;
                bestIntegrationCost = integrationCost;
            }

            if (!float.IsPositiveInfinity(bestDistanceSquared))
                return bestCenter - worldPosition;
        }

        return Vector2.Zero;
    }

    public void BakeObstaclesFromGroup()
    {
        BakeObstacles();
    }

    public void BakeObstacles()
    {
        if (Grid is null) return;
        _obstacleBakeQueued = false;
        var blockedCells = new HashSet<Vector2I>();
        Node levelRoot = GetParent();

        foreach (Node node in GetTree().GetNodesInGroup(ObstacleGroup))
        {
            if (node is MinerMouse.World.GrassClump) continue;
            if (!levelRoot.IsAncestorOf(node) && node != levelRoot) continue;
            CollectObstacleCells(node, blockedCells);
        }

        int beforeTileMapBake = blockedCells.Count;
        if (BakeTileMapCollisionCells) CollectTileMapObstacleCells(levelRoot, blockedCells);
        LastBakedTileMapCellCount = blockedCells.Count - beforeTileMapBake;
        if (BakeStaticPhysicsColliders) CollectPhysicsObstacleCells(blockedCells);
        LastBakedObstacleCellCount = blockedCells.Count;

        _isBaking = true;
        Grid.ReplaceBakedNavigationObstacles(blockedCells);
        _isBaking = false;
        _isDirty = true;
        RebuildNow();
        Grid.QueueRedraw();
        QueueRedraw();
        if (DrawDebugFlow)
            GD.Print($"FLOW_FIELD_BAKE: {Name} marked {LastBakedObstacleCellCount} blocked cells " +
                $"({LastBakedTileMapCellCount} added directly from TileMap collision tiles).");
    }

    public bool RebuildNow()
    {
        if (Grid is null || Target is null || !IsInstanceValid(Target)) return false;
        Vector2I targetCell = ResolveNavigationTargetCell(Target.GlobalPosition);
        if (!Grid.IsCellInBounds(targetCell)) return false;

        Grid.BeginFlowField(targetCell);
        BuildIntegrationField(targetCell);
        BuildDirectionField();
        _lastTargetCell = targetCell;
        _isDirty = false;
        BuildRevision++;
        QueueRedraw();
        return true;
    }

    private Vector2I ResolveNavigationTargetCell(Vector2 worldPosition)
    {
        if (Grid is null) return new Vector2I(-1, -1);
        Vector2I sourceCell = Grid.WorldToCell(worldPosition);
        if (!Grid.IsCellInBounds(sourceCell)) return new Vector2I(-1, -1);
        if (!Grid.IsNavigationBlocked(sourceCell)) return sourceCell;

        for (int radius = 1; radius <= RecoverySearchRadius; radius++)
        {
            Vector2I bestCell = new(-1, -1);
            float bestDistanceSquared = float.PositiveInfinity;
            for (int y = sourceCell.Y - radius; y <= sourceCell.Y + radius; y++)
            for (int x = sourceCell.X - radius; x <= sourceCell.X + radius; x++)
            {
                if (Math.Max(Math.Abs(x - sourceCell.X), Math.Abs(y - sourceCell.Y)) != radius) continue;
                Vector2I candidate = new(x, y);
                if (!Grid.IsCellInBounds(candidate) || Grid.IsNavigationBlocked(candidate)) continue;
                float distanceSquared = worldPosition.DistanceSquaredTo(Grid.CellToWorldCenter(candidate));
                if (distanceSquared >= bestDistanceSquared) continue;
                bestCell = candidate;
                bestDistanceSquared = distanceSquared;
            }
            if (Grid.IsCellInBounds(bestCell)) return bestCell;
        }

        return new Vector2I(-1, -1);
    }

    private void ResolveTarget()
    {
        if (!TargetPath.IsEmpty)
        {
            SetTarget(GetNodeOrNull<Node2D>(TargetPath));
            return;
        }
        SetTarget(GetTree().GetFirstNodeInGroup("player") as Node2D);
    }

    private void OnNavigationDataChanged(int revision)
    {
        if (!_isBaking) _isDirty = true;
    }

    private void OnTreeNodeAdded(Node node)
    {
        if (AutoBakeObstacleGroup && node.IsInGroup(ObstacleGroup)) QueueObstacleBake();
    }

    private void OnTreeNodeRemoved(Node node)
    {
        if (AutoBakeObstacleGroup && node.IsInGroup(ObstacleGroup)) QueueObstacleBake();
    }

    private void QueueObstacleBake()
    {
        if (_obstacleBakeQueued || !IsInsideTree()) return;
        _obstacleBakeQueued = true;
        SetPhysicsProcess(true);
    }

    private void BuildIntegrationField(Vector2I targetCell)
    {
        var frontier = new PriorityQueue<Vector2I, float>();
        frontier.Enqueue(targetCell, 0f);
        while (frontier.Count > 0)
        {
            Vector2I current = frontier.Dequeue();
            float currentCost = Grid!.GetIntegrationCost(current);
            foreach (Vector2I next in Grid.GetFlowNeighbors(current))
            {
                if (Grid.IsNavigationBlocked(next) || CutsBlockedCorner(current, next)) continue;
                bool diagonal = current.X != next.X && current.Y != next.Y;
                float stepCost = Grid.GetTraversalCost(next) * (diagonal ? Mathf.Sqrt(2f) : 1f);
                float candidate = currentCost + stepCost;
                if (candidate >= Grid.GetIntegrationCost(next)) continue;
                Grid.SetIntegrationCost(next, candidate);
                frontier.Enqueue(next, candidate);
            }
        }
    }

    private void BuildDirectionField()
    {
        for (int index = 0; index < Grid!.CellCount; index++)
        {
            if (!Grid.TryIndexToCell(index, out Vector2I cell) || Grid.IsNavigationBlocked(cell)) continue;
            float bestCost = Grid.GetIntegrationCost(cell);
            Vector2I bestCell = cell;
            foreach (Vector2I neighbor in Grid.GetFlowNeighbors(cell))
            {
                if (Grid.IsNavigationBlocked(neighbor) || CutsBlockedCorner(cell, neighbor)) continue;
                float cost = Grid.GetIntegrationCost(neighbor);
                if (cost >= bestCost) continue;
                bestCost = cost;
                bestCell = neighbor;
            }
            Grid.SetFlowDirection(cell, bestCell == cell
                ? Vector2.Zero
                : Grid.CellToWorldCenter(bestCell) - Grid.CellToWorldCenter(cell));
        }
    }

    private bool CutsBlockedCorner(Vector2I from, Vector2I to)
    {
        if (from.X == to.X || from.Y == to.Y) return false;
        return Grid!.IsNavigationBlocked(new Vector2I(to.X, from.Y)) ||
            Grid.IsNavigationBlocked(new Vector2I(from.X, to.Y));
    }

    private void CollectObstacleCells(Node node, HashSet<Vector2I> blockedCells)
    {
        if (node is CollisionShape2D collision && !collision.Disabled && collision.Shape is RectangleShape2D rectangle)
        {
            Vector2 half = rectangle.Size * 0.5f;
            Vector2[] corners =
            {
                collision.GlobalTransform * new Vector2(-half.X, -half.Y),
                collision.GlobalTransform * new Vector2(half.X, -half.Y),
                collision.GlobalTransform * new Vector2(half.X, half.Y),
                collision.GlobalTransform * new Vector2(-half.X, half.Y)
            };
            float minX = MathF.Min(MathF.Min(corners[0].X, corners[1].X), MathF.Min(corners[2].X, corners[3].X));
            float maxX = MathF.Max(MathF.Max(corners[0].X, corners[1].X), MathF.Max(corners[2].X, corners[3].X));
            float minY = MathF.Min(MathF.Min(corners[0].Y, corners[1].Y), MathF.Min(corners[2].Y, corners[3].Y));
            float maxY = MathF.Max(MathF.Max(corners[0].Y, corners[1].Y), MathF.Max(corners[2].Y, corners[3].Y));
            Rect2 obstacleRect = new(new Vector2(minX, minY), new Vector2(maxX - minX, maxY - minY));
            float clearance = Mathf.Max(0f, NavigationAgentRadius + NavigationSafetyMargin);
            Rect2 navigationRect = obstacleRect.Grow(clearance);
            Rect2 worldRect = Grid!.WorldBounds;
            Rect2 clippedRect = navigationRect.Intersection(worldRect);
            if (clippedRect.Size.X <= 0f || clippedRect.Size.Y <= 0f) return;
            Vector2I first = Grid.WorldToCell(clippedRect.Position);
            Vector2I last = Grid.WorldToCell(clippedRect.End - Vector2.One * 0.001f);
            for (int y = first.Y; y <= last.Y; y++)
            for (int x = first.X; x <= last.X; x++)
            {
                Vector2I cell = new(x, y);
                if (Grid.IsCellInBounds(cell) &&
                    DistanceSquaredToRect(Grid.CellToWorldCenter(cell), obstacleRect) <= clearance * clearance)
                    blockedCells.Add(cell);
            }
        }

        foreach (Node child in node.GetChildren()) CollectObstacleCells(child, blockedCells);
    }

    private static float DistanceSquaredToRect(Vector2 point, Rect2 rect)
    {
        float deltaX = MathF.Max(MathF.Max(rect.Position.X - point.X, 0f), point.X - rect.End.X);
        float deltaY = MathF.Max(MathF.Max(rect.Position.Y - point.Y, 0f), point.Y - rect.End.Y);
        return deltaX * deltaX + deltaY * deltaY;
    }

    private void CollectPhysicsObstacleCells(HashSet<Vector2I> blockedCells)
    {
        PhysicsDirectSpaceState2D space = GetWorld2D().DirectSpaceState;
        var probe = new RectangleShape2D();
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = probe,
            CollisionMask = ObstacleCollisionMask,
            CollideWithBodies = true,
            CollideWithAreas = false
        };

        for (int index = 0; index < Grid!.CellCount; index++)
        {
            if (!Grid.TryIndexToCell(index, out Vector2I cell)) continue;
            Rect2 rect = Grid.GetCellWorldRect(cell);
            probe.Size = new Vector2(Mathf.Max(1f, rect.Size.X - 2f), Mathf.Max(1f, rect.Size.Y - 2f));
            query.Transform = new Transform2D(0f, rect.GetCenter());
            Godot.Collections.Array<Godot.Collections.Dictionary> hits = space.IntersectShape(query, 16);
            foreach (Godot.Collections.Dictionary hit in hits)
            {
                if (!hit.TryGetValue("collider", out Variant colliderValue)) continue;
                GodotObject? collider = colliderValue.AsGodotObject();
                if (collider is MinerMouse.World.GrassClump) continue;
                if (collider is Node groupedObstacle && groupedObstacle.IsInGroup(ObstacleGroup)) continue;
                if (collider is StaticBody2D || collider is TileMapLayer)
                {
                    blockedCells.Add(cell);
                    break;
                }
            }
        }
    }

    private void CollectTileMapObstacleCells(Node node, HashSet<Vector2I> blockedCells)
    {
        if (node is TileMapLayer tileMap && tileMap.TileSet is { } tileSet)
        {
            Vector2 halfTile = new Vector2(tileSet.TileSize.X, tileSet.TileSize.Y) * 0.5f;
            foreach (Vector2I mapCell in tileMap.GetUsedCells())
            {
                TileData? tileData = tileMap.GetCellTileData(mapCell);
                if (tileData is null || !TileHasCollision(tileData, tileSet)) continue;

                Vector2 localCenter = tileMap.MapToLocal(mapCell);
                Vector2[] corners =
                {
                    tileMap.ToGlobal(localCenter + new Vector2(-halfTile.X, -halfTile.Y)),
                    tileMap.ToGlobal(localCenter + new Vector2(halfTile.X, -halfTile.Y)),
                    tileMap.ToGlobal(localCenter + new Vector2(halfTile.X, halfTile.Y)),
                    tileMap.ToGlobal(localCenter + new Vector2(-halfTile.X, halfTile.Y))
                };
                float minX = corners.Min(point => point.X);
                float maxX = corners.Max(point => point.X);
                float minY = corners.Min(point => point.Y);
                float maxY = corners.Max(point => point.Y);
                MarkCellsIntersectingRect(new Rect2(minX, minY, maxX - minX, maxY - minY), blockedCells);
            }
        }

        foreach (Node child in node.GetChildren()) CollectTileMapObstacleCells(child, blockedCells);
    }

    private static bool TileHasCollision(TileData tileData, TileSet tileSet)
    {
        for (int layer = 0; layer < tileSet.GetPhysicsLayersCount(); layer++)
        {
            if (tileData.GetCollisionPolygonsCount(layer) > 0) return true;
        }
        return false;
    }

    private void MarkCellsIntersectingRect(Rect2 obstacleRect, HashSet<Vector2I> blockedCells)
    {
        Rect2 clippedRect = obstacleRect.Intersection(Grid!.WorldBounds);
        if (clippedRect.Size.X <= 0f || clippedRect.Size.Y <= 0f) return;
        Vector2I first = Grid.WorldToCell(clippedRect.Position + Vector2.One * 0.001f);
        Vector2I last = Grid.WorldToCell(clippedRect.End - Vector2.One * 0.001f);
        if (!Grid.IsCellInBounds(first) || !Grid.IsCellInBounds(last)) return;
        for (int y = first.Y; y <= last.Y; y++)
        for (int x = first.X; x <= last.X; x++)
        {
            Vector2I cell = new(x, y);
            if (Grid.GetCellWorldRect(cell).Intersects(obstacleRect)) blockedCells.Add(cell);
        }
    }
}
