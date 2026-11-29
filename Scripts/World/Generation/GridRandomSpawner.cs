using System.Collections.Generic;
using Godot;
using MinerMouse.Player;
using MinerMouse.Rendering;
using MinerMouse.Upgrades;
using MinerMouse.World.Grid;

namespace MinerMouse.World.Generation;

public partial class GridRandomSpawner : Node
{
    private const int Region1RefreshMaxLevel = 10;
    private const int Region1InitialEnemyBonusAtMax = 3;
    private const float Region1Group1GlobalMultiplierAtMax = 1.1f;
    private const float Region1CombinedMultiplierAtMax = 10f;
    [Export] public RandomSpawnConfig? Config { get; set; }
    [Export] public NodePath GridPath { get; set; } = "../SharedGrid";
    [Export] public NodePath ResourceContainerPath { get; set; } = "../Generated/Resources";
    [Export] public NodePath EnemyContainerPath { get; set; } = "../Generated/Enemies";

    private readonly Dictionary<RandomSpawnEntry, List<Node2D>> _aliveByEntry = new();
    private readonly Dictionary<RandomSpawnPool, float> _spawnCredits = new();
    private readonly RandomNumberGenerator _random = new();
    private readonly Dictionary<PackedScene, float> _enemyScreenMargins = new();
    private SharedGrid2D _grid = null!;
    private Node _resourceContainer = null!;
    private Node _enemyContainer = null!;
    private bool _initialSpawnPending = true;
    public float OreRefreshRateMultiplier { get; private set; } = 1f;
    public float SmallMonsterRefreshRateMultiplier { get; private set; } = 1f;
    public int Region1MonsterRefreshLevel { get; private set; }
    public float EffectiveMonsterRefreshRateMultiplier => SmallMonsterRefreshRateMultiplier *
        (Config?.RegionId == 1 ? 1f + Region1MonsterRefreshLevel *
            ((Region1CombinedMultiplierAtMax / Region1Group1GlobalMultiplierAtMax - 1f) / Region1RefreshMaxLevel) : 1f);
    public float RareOreSpawnChance { get; private set; }
    public float RareMonsterSpawnChance { get; private set; }

    public override void _Ready()
    {
        AddToGroup("random_spawner");
        if (Config is null)
        {
            GD.PushError($"{Name} requires a RandomSpawnConfig.");
            SetProcess(false);
            SetPhysicsProcess(false);
            return;
        }

        _grid = GetNode<SharedGrid2D>(GridPath);
        _resourceContainer = GetNode(ResourceContainerPath);
        _enemyContainer = GetNode(EnemyContainerPath);
        if (Config.RandomSeed == 0) _random.Randomize();
        else _random.Seed = Config.RandomSeed;

        foreach (RandomSpawnPool pool in Config.Pools)
        {
            _spawnCredits[pool] = 0f;
            foreach (RandomSpawnEntry entry in pool.Entries)
                _aliveByEntry.TryAdd(entry, new List<Node2D>());
        }
        SetPhysicsProcess(true);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_initialSpawnPending) return;
        _initialSpawnPending = false;
        SetPhysicsProcess(false);
        SpawnInitialPopulation();
    }

    public override void _Process(double delta)
    {
        if (Config is null || _initialSpawnPending || GetTree().Paused) return;
        foreach (RandomSpawnPool pool in Config.Pools)
        {
            if (pool.Entries.Count == 0 || pool.SpawnRatePerMinute <= 0f) continue;
            float rateMultiplier = pool.Kind == RandomSpawnKind.Enemy
                ? EffectiveMonsterRefreshRateMultiplier
                : OreRefreshRateMultiplier;
            float credit = _spawnCredits.GetValueOrDefault(pool) + pool.SpawnRatePerMinute * rateMultiplier * (float)delta / 60f;
            while (credit >= 1f)
            {
                if (!TrySpawn(pool, false)) break;
                credit -= 1f;
            }
            _spawnCredits[pool] = Mathf.Min(credit, 1f);
        }
    }

    public void SpawnInitialPopulation()
    {
        if (Config is null) return;
        foreach (RandomSpawnPool pool in Config.Pools)
        {
            int initialCount = pool.InitialCount;
            if (pool.Kind == RandomSpawnKind.Enemy && Config.RegionId == 1)
                initialCount += Mathf.RoundToInt((float)Region1InitialEnemyBonusAtMax *
                    Region1MonsterRefreshLevel / Region1RefreshMaxLevel);
            for (int index = 0; index < initialCount; index++)
            {
                if (!TrySpawn(pool, true)) break;
            }
        }
    }

    public bool TrySpawn(RandomSpawnPool pool, bool initialPopulation)
    {
        if (Config is null || (pool.MaximumAlive > 0 && GetAliveCount(pool) >= pool.MaximumAlive)) return false;
        // Fail closed for enemies until a real active camera defines what the player can see.
        if (pool.Kind == RandomSpawnKind.Enemy && GetViewport().GetCamera2D() is null) return false;

        var normalEntries = new List<RandomSpawnEntry>();
        var rareEntries = new List<RandomSpawnEntry>();
        foreach (RandomSpawnEntry entry in pool.Entries)
        {
            if (entry.Scene is null || entry.Weight <= 0f ||
                (entry.MaximumAlive > 0 && GetAliveList(entry).Count >= entry.MaximumAlive)) continue;
            (entry.IsRare ? rareEntries : normalEntries).Add(entry);
        }

        float rareChance = pool.BaseRareSpawnChance +
            (pool.Kind == RandomSpawnKind.Enemy ? RareMonsterSpawnChance : RareOreSpawnChance);
        bool chooseRare = rareEntries.Count > 0 && rareChance > 0f &&
            (normalEntries.Count == 0 || _random.Randf() < Mathf.Clamp(rareChance, 0f, 1f));

        HashSet<Vector2I> occupiedCells = CollectOccupiedCells();
        Rect2 visibleRect = GetCameraWorldRect();
        PlayerController? player = GetTree().GetFirstNodeInGroup("player") as PlayerController;
        Vector2I playerCell = player is null ? new Vector2I(-10000, -10000) : _grid.WorldToCell(player.GlobalPosition);

        if (chooseRare && TrySpawnFromCandidates(pool, rareEntries, initialPopulation, occupiedCells, visibleRect, playerCell))
            return true;
        return TrySpawnFromCandidates(pool, normalEntries, initialPopulation, occupiedCells, visibleRect, playerCell);
    }

    private bool TrySpawnFromCandidates(RandomSpawnPool pool, List<RandomSpawnEntry> candidates,
        bool initialPopulation, HashSet<Vector2I> occupiedCells, Rect2 visibleRect, Vector2I playerCell)
    {
        while (candidates.Count > 0)
        {
            RandomSpawnEntry entry = ChooseWeightedEntry(candidates);
            if (TrySpawnEntry(pool, entry, initialPopulation, occupiedCells, visibleRect, playerCell)) return true;
            candidates.Remove(entry);
        }
        return false;
    }

    private RandomSpawnEntry ChooseWeightedEntry(List<RandomSpawnEntry> candidates)
    {
        float totalWeight = 0f;
        foreach (RandomSpawnEntry entry in candidates) totalWeight += entry.Weight;
        float roll = _random.Randf() * totalWeight;
        foreach (RandomSpawnEntry entry in candidates)
        {
            roll -= entry.Weight;
            if (roll <= 0f) return entry;
        }
        return candidates[^1];
    }

    private bool TrySpawnEntry(RandomSpawnPool pool, RandomSpawnEntry entry, bool initialPopulation,
        HashSet<Vector2I> occupiedCells, Rect2 visibleRect, Vector2I playerCell)
    {
        bool outsideCameraView = pool.Kind == RandomSpawnKind.Enemy || !initialPopulation || entry.InitialSpawnOutsideView;
        float screenMargin = entry.OutsideViewMarginCells * _grid.CellSize;
        if (pool.Kind == RandomSpawnKind.Enemy)
            screenMargin = Mathf.Max(_grid.CellSize, screenMargin) + GetEnemyScreenMargin(entry.Scene!);
        int attempts = Mathf.Max(1, Config?.PositionSearchAttempts ?? 1);
        for (int attempt = 0; attempt < attempts; attempt++)
        {
            Vector2I cell = new(
                _random.RandiRange(0, _grid.GridDimensions.X - 1),
                _random.RandiRange(0, _grid.GridDimensions.Y - 1));
            if (IsValidSpawnCell(entry, cell, outsideCameraView, screenMargin, occupiedCells, visibleRect, playerCell))
                return SpawnAtCell(pool, entry, cell, initialPopulation);
        }

        int startIndex = _random.RandiRange(0, _grid.CellCount - 1);
        for (int offset = 0; offset < _grid.CellCount; offset++)
        {
            int cellIndex = (startIndex + offset) % _grid.CellCount;
            Vector2I cell = new(cellIndex % _grid.GridDimensions.X, cellIndex / _grid.GridDimensions.X);
            if (IsValidSpawnCell(entry, cell, outsideCameraView, screenMargin, occupiedCells, visibleRect, playerCell))
                return SpawnAtCell(pool, entry, cell, initialPopulation);
        }
        return false;
    }

    private bool IsValidSpawnCell(RandomSpawnEntry entry, Vector2I cell, bool outsideCameraView, float screenMargin,
        HashSet<Vector2I> occupiedCells, Rect2 visibleRect, Vector2I playerCell)
    {
        Rect2 cellRect = _grid.GetCellWorldRect(cell);
        Vector2 position = _grid.CellToWorldCenter(cell);
        if (cellRect.Size.X < _grid.CellSize || cellRect.Size.Y < _grid.CellSize) return false;
        if (!_grid.CanSpawnResource(cell) || IsWithinClearance(cell, occupiedCells, entry.ClearanceCells)) return false;
        for (int y = -entry.FootprintRadiusCells; y <= entry.FootprintRadiusCells; y++)
        for (int x = -entry.FootprintRadiusCells; x <= entry.FootprintRadiusCells; x++)
        {
            Vector2I footprint = cell + new Vector2I(x, y);
            if (!_grid.CanSpawnResource(footprint) || occupiedCells.Contains(footprint)) return false;
        }
        if (ChebyshevDistance(cell, playerCell) < entry.MinimumPlayerDistanceCells) return false;
        return !outsideCameraView ||
            !visibleRect.Grow(screenMargin).HasPoint(position);
    }

    private float GetEnemyScreenMargin(PackedScene scene)
    {
        if (_enemyScreenMargins.TryGetValue(scene, out float margin)) return margin;
        Node2D preview = scene.Instantiate<Node2D>();
        try
        {
            WorldVisualPresentation.ApplyEnemy(preview);
            Rect2 bounds = WorldVisualPresentation.GetArtworkBounds(preview, includeHealthBar: true);
            margin = Mathf.Max(Mathf.Max(Mathf.Abs(bounds.Position.X), Mathf.Abs(bounds.End.X)),
                Mathf.Max(Mathf.Abs(bounds.Position.Y), Mathf.Abs(bounds.End.Y)));
            margin *= Mathf.Max(preview.Scale.Abs().X, preview.Scale.Abs().Y);
            _enemyScreenMargins[scene] = margin;
            return margin;
        }
        finally { preview.Free(); }
    }

    private bool SpawnAtCell(RandomSpawnPool pool, RandomSpawnEntry entry, Vector2I cell, bool initialPopulation)
    {
        Node2D instance = entry.Scene!.Instantiate<Node2D>();
        (pool.Kind == RandomSpawnKind.Enemy ? _enemyContainer : _resourceContainer).AddChild(instance);
        instance.GlobalPosition = _grid.CellToWorldCenter(cell);
        instance.GetNodeOrNull<WorldDepthSorter>("WorldDepthSorter")?.RefreshDepth();
        if (initialPopulation && instance is FlowRock obstacle)
            obstacle.PlaySpawnAnimation((float)_random.RandfRange(0.04f, 0.22f));
        List<Node2D> alive = GetAliveList(entry);
        alive.Add(instance);
        instance.TreeExited += () => alive.Remove(instance);
        return true;
    }

    private int GetAliveCount(RandomSpawnPool pool)
    {
        int count = 0;
        foreach (RandomSpawnEntry entry in pool.Entries) count += GetAliveList(entry).Count;
        return count;
    }

    public void ApplyUpgradeStats(UpgradeRuntimeStats stats)
    {
        OreRefreshRateMultiplier = stats.OreRefreshRateMultiplier;
        SmallMonsterRefreshRateMultiplier = stats.SmallMonsterRefreshRateMultiplier;
        Region1MonsterRefreshLevel = Mathf.Clamp(stats.Region1MonsterRefreshLevel, 0, Region1RefreshMaxLevel);
        RareOreSpawnChance = stats.RareOreSpawnChance;
        RareMonsterSpawnChance = stats.RareMonsterSpawnChance;
    }

    private List<Node2D> GetAliveList(RandomSpawnEntry entry)
    {
        if (_aliveByEntry.TryGetValue(entry, out List<Node2D>? alive))
        {
            alive.RemoveAll(node => !IsInstanceValid(node) || !node.IsInsideTree());
            return alive;
        }
        alive = new List<Node2D>();
        _aliveByEntry[entry] = alive;
        return alive;
    }

    private HashSet<Vector2I> CollectOccupiedCells()
    {
        var occupied = new HashSet<Vector2I>();
        foreach (var pair in _aliveByEntry)
        foreach (Node2D instance in pair.Value)
        {
            if (!IsInstanceValid(instance) || !instance.IsInsideTree()) continue;
            Vector2I cell = _grid.WorldToCell(instance.GlobalPosition);
            for (int y = -pair.Key.FootprintRadiusCells; y <= pair.Key.FootprintRadiusCells; y++)
            for (int x = -pair.Key.FootprintRadiusCells; x <= pair.Key.FootprintRadiusCells; x++)
            {
                Vector2I footprint = cell + new Vector2I(x, y);
                if (_grid.IsCellInBounds(footprint)) occupied.Add(footprint);
            }
        }
        return occupied;
    }

    private Rect2 GetCameraWorldRect()
    {
        if (GetViewport().GetCamera2D() is not Camera2D camera)
            return new Rect2(float.MaxValue, float.MaxValue, 0f, 0f);
        // The actual canvas transform includes camera limits, smoothing, rotation and offset/shake.
        return camera.GetViewport().CanvasTransform.AffineInverse() * camera.GetViewportRect();
    }

    private static bool IsWithinClearance(Vector2I candidate, HashSet<Vector2I> occupied, int clearance)
    {
        foreach (Vector2I cell in occupied)
        {
            if (ChebyshevDistance(candidate, cell) <= clearance) return true;
        }
        return false;
    }

    private static int ChebyshevDistance(Vector2I a, Vector2I b) =>
        Mathf.Max(Mathf.Abs(a.X - b.X), Mathf.Abs(a.Y - b.Y));
}
