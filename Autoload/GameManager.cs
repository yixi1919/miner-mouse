using Godot;
using System.Collections.Generic;
using MinerMouse.Core;
using MinerMouse.Economy;

namespace MinerMouse.Autoload;

public enum GameState
{
    MainMenu,
    Preparing,
    Playing,
    Paused,
    GameOver,
    Victory
}

public partial class GameManager : Node
{
    public const int CurrencyTypeCount = 3;
    public const string DefaultLevelScenePath = "res://Scenes/Gameplay/Levels/Region1.tscn";

    [Signal]
    public delegate void StateChangedEventHandler(int previousState, int currentState);

    [Signal]
    public delegate void CoinsChangedEventHandler(int currentCoins);

    [Signal]
    public delegate void MagicParticlesChangedEventHandler(int currentMagicParticles);

    [Signal]
    public delegate void GemsChangedEventHandler(int currentGems);

    [Signal]
    public delegate void CurrencyChangedEventHandler(int currencyType, int currentAmount);

    [Signal]
    public delegate void RemainingTimeChangedEventHandler(double remainingSeconds);

    [Signal]
    public delegate void RoundEndedEventHandler(int reason);

    [Signal]
    public delegate void RoundStartedEventHandler();

    public GameState CurrentState { get; private set; } = GameState.MainMenu;
    public int CurrentCoins => GetCurrency(CurrencyType.Coin);
    public int CurrentGems => GetCurrency(CurrencyType.Gem);
    public int CurrentMagicParticles => GetCurrency(CurrencyType.MagicParticle);
    public double RunElapsedSeconds { get; private set; }
    public int RunCoinsEarned { get; private set; }
    public int RunMagicParticlesEarned { get; private set; }
    public int RunNormalEnemiesKilled { get; private set; }
    public int RunElitesKilled { get; private set; }
    public int RunOresDestroyed { get; private set; }
    public int RunCratesDestroyed { get; private set; }
    public int RunArrowsUsed { get; private set; }
    public int RunGrenadesUsed { get; private set; }
    public double BossFightElapsedSeconds { get; private set; }
    public bool IsBossFightActive { get; private set; }
    public bool IsRunActive { get; private set; }
    public double RemainingTimeSeconds { get; private set; }
    public double RoundDurationSeconds { get; private set; }
    public void RestoreEnergy(double amount)
    {
        if (!IsRunActive || amount<=0d) return;
        RemainingTimeSeconds=Mathf.Min(RoundDurationSeconds,RemainingTimeSeconds+amount);
        EmitSignal(SignalName.RemainingTimeChanged,RemainingTimeSeconds);
    }
    public bool TryConsumeEnergy(double amount)
    {
        if (amount < 0d || !IsRunActive || CurrentState != GameState.Playing || RemainingTimeSeconds < amount) return false;
        RemainingTimeSeconds -= amount;
        EmitSignal(SignalName.RemainingTimeChanged, RemainingTimeSeconds);
        if (RemainingTimeSeconds <= 0d) EndRound(RoundEndReason.TimeExpired);
        return true;
    }
    public string SelectedLevelScenePath { get; private set; } = string.Empty;

    private readonly int[] _currencies = new int[CurrencyTypeCount];
    private readonly Dictionary<string, int> _sessionTechLevels = new();
    private readonly Dictionary<string, int> _temporaryTechLevels = new();
    private readonly Dictionary<string, int> _activeTemporaryTechLevels = new();
    private readonly Dictionary<string, string> _selectedTechChoices = new();
    private bool _preparationRequested;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Process(double delta)
    {
        if (IsRunActive && CurrentState == GameState.Playing)
        {
            RunElapsedSeconds += delta;
            RemainingTimeSeconds = Mathf.Max(0d, RemainingTimeSeconds - delta);
            EmitSignal(SignalName.RemainingTimeChanged, RemainingTimeSeconds);
            if (IsBossFightActive)
            {
                BossFightElapsedSeconds += delta;
            }

            if (RemainingTimeSeconds <= 0d)
            {
                EndRound(RoundEndReason.TimeExpired);
            }
        }
    }

    public void SetState(GameState nextState)
    {
        if (CurrentState == nextState)
        {
            return;
        }

        GameState previousState = CurrentState;
        CurrentState = nextState;
        EmitSignal(SignalName.StateChanged, (int)previousState, (int)CurrentState);
    }

    public void AddCoins(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        AddCurrency(CurrencyType.Coin, amount);
    }

    public bool TrySpendCoins(int amount)
    {
        return TrySpendCurrency(CurrencyType.Coin, amount);
    }

    public void AddMagicParticles(int amount)
    {
        AddCurrency(CurrencyType.MagicParticle, amount);
    }

    public bool TrySpendMagicParticles(int amount)
    {
        return TrySpendCurrency(CurrencyType.MagicParticle, amount);
    }

    public void BeginGameplaySession()
    {
        ResetRun();
        _sessionTechLevels.Clear();
        ClearTechChoicesAndTemporary();
        _preparationRequested = true;
        SetState(GameState.Preparing);
    }

    public bool SelectLevel(string scenePath)
    {
        int index = LevelCatalog.IndexOf(scenePath);
        if (index < 0 || !IsLevelUnlocked(index)) return false;
        if (string.IsNullOrWhiteSpace(scenePath) || !ResourceLoader.Exists(scenePath, "PackedScene"))
        {
            GD.PushError($"Cannot select missing level scene '{scenePath}'.");
            return false;
        }

        SelectedLevelScenePath = scenePath;
        return true;
    }

    public bool IsLevelUnlocked(int index) => index >= 0 && index < LevelCatalog.Names.Length &&
        index < GetNode<SaveManager>("/root/SaveManager").Data.UnlockedLevelCount;

    public void UnlockNextLevel()
    {
        int index = LevelCatalog.IndexOf(SelectedLevelScenePath);
        if (index < 0) return;
        SaveManager save = GetNode<SaveManager>("/root/SaveManager");
        save.Data.UnlockedLevelCount = Mathf.Max(save.Data.UnlockedLevelCount, Mathf.Min(index + 2, LevelCatalog.Names.Length));
        save.SaveGame();
    }

    public void EnterPreparation()
    {
        IsRunActive = false;
        IsBossFightActive = false;
        SetState(GameState.Preparing);
    }

    public void BeginRun(double durationSeconds = 120d)
    {
        _preparationRequested = false;
        ResetRun();
        RoundDurationSeconds = Mathf.Max(1d, durationSeconds);
        RemainingTimeSeconds = RoundDurationSeconds;
        EmitSignal(SignalName.RemainingTimeChanged, RemainingTimeSeconds);
        _activeTemporaryTechLevels.Clear();
        foreach ((string id, int level) in _temporaryTechLevels) _activeTemporaryTechLevels[id] = level;
        _temporaryTechLevels.Clear();
        IsRunActive = true;
        SetState(GameState.Playing);
        EmitSignal(SignalName.RoundStarted);
    }

    public void EndRound(RoundEndReason reason)
    {
        if (!IsRunActive) return;
        IsRunActive = false;
        IsBossFightActive = false;
        SetState(GameState.Preparing);
        _temporaryTechLevels.Clear();
        _activeTemporaryTechLevels.Clear();
        EmitSignal(SignalName.RoundEnded, (int)reason);
    }

    public void FinishRun(GameState outcome)
    {
        IsRunActive = false;
        SetState(outcome);
    }

    public void BeginBossFight()
    {
        if (!IsRunActive || IsBossFightActive)
        {
            return;
        }
        BossFightElapsedSeconds = 0d;
        IsBossFightActive = true;
    }

    public double FinishBossFight()
    {
        IsBossFightActive = false;
        return BossFightElapsedSeconds;
    }

    public void RecordNormalEnemyKill() { if (IsRunActive) RunNormalEnemiesKilled++; }
    public void RecordEliteKill() { if (IsRunActive) RunElitesKilled++; }
    public void RecordOreDestroyed() { if (IsRunActive) RunOresDestroyed++; }
    public void RecordCrateDestroyed() { if (IsRunActive) RunCratesDestroyed++; }
    public void RecordArrowUsed() { if (IsRunActive) RunArrowsUsed++; }
    public void RecordGrenadeUsed() { if (IsRunActive) RunGrenadesUsed++; }

    public RunStatistics GetRunStatistics()
    {
        return new RunStatistics(
            RunElapsedSeconds,
            RunCoinsEarned,
            RunMagicParticlesEarned,
            RunNormalEnemiesKilled,
            RunElitesKilled,
            RunOresDestroyed,
            RunCratesDestroyed,
            RunArrowsUsed,
            RunGrenadesUsed);
    }

    public void ResetRun()
    {
        IsRunActive = false;
        ClearCurrencies();
        RunElapsedSeconds = 0d;
        RunCoinsEarned = 0;
        RunMagicParticlesEarned = 0;
        RunNormalEnemiesKilled = 0;
        RunElitesKilled = 0;
        RunOresDestroyed = 0;
        RunCratesDestroyed = 0;
        RunArrowsUsed = 0;
        RunGrenadesUsed = 0;
        BossFightElapsedSeconds = 0d;
        IsBossFightActive = false;
        RemainingTimeSeconds = 0d;
        RoundDurationSeconds = 0d;
        EmitSignal(SignalName.RemainingTimeChanged, RemainingTimeSeconds);
    }

    public void ResetRunEconomy()
    {
        ResetRun();
    }

    public int GetCurrency(CurrencyType type) => _currencies[(int)type];

    public void AddCurrency(CurrencyType type, int amount)
    {
        if (amount <= 0) return;
        int index = (int)type;
        _currencies[index] += amount;
        if (IsRunActive && type == CurrencyType.Coin) RunCoinsEarned += amount;
        if (IsRunActive && type == CurrencyType.MagicParticle) RunMagicParticlesEarned += amount;
        EmitSignal(SignalName.CurrencyChanged, index, _currencies[index]);
        EmitDedicatedCurrencySignal(type, _currencies[index]);
    }

    public bool TrySpendCurrency(CurrencyType type, int amount)
    {
        int index = (int)type;
        if (amount < 0 || _currencies[index] < amount) return false;
        _currencies[index] -= amount;
        EmitSignal(SignalName.CurrencyChanged, index, _currencies[index]);
        EmitDedicatedCurrencySignal(type, _currencies[index]);
        return true;
    }

    public int GetSessionTechLevel(string techId) => _sessionTechLevels.GetValueOrDefault(techId);
    public int GetTemporaryTechLevel(string techId) => IsRunActive
        ? _activeTemporaryTechLevels.GetValueOrDefault(techId)
        : _temporaryTechLevels.GetValueOrDefault(techId);
    public int GetActiveTemporaryTechLevel(string techId) => _activeTemporaryTechLevels.GetValueOrDefault(techId);
    public string GetSelectedTechChoice(string group) => _selectedTechChoices.GetValueOrDefault(group, string.Empty);

    public void SetTemporaryTechLevel(string techId, int level)
    {
        if (string.IsNullOrWhiteSpace(techId)) return;
        _temporaryTechLevels[techId] = Mathf.Max(0, level);
    }

    public void SelectTechChoice(string group, string techId)
    {
        if (string.IsNullOrWhiteSpace(group) || string.IsNullOrWhiteSpace(techId)) return;
        _selectedTechChoices[group] = techId;
    }

    public void ClearTechChoicesAndTemporary()
    {
        _temporaryTechLevels.Clear();
        _activeTemporaryTechLevels.Clear();
        _selectedTechChoices.Clear();
    }

    public void ResetSessionTechLevels() => _sessionTechLevels.Clear();

    public bool ConsumePreparationRequest()
    {
        bool requested = _preparationRequested;
        _preparationRequested = false;
        return requested;
    }

    public void SetSessionTechLevel(string techId, int level)
    {
        if (string.IsNullOrWhiteSpace(techId)) return;
        _sessionTechLevels[techId] = Mathf.Max(0, level);
    }

    private void ClearCurrencies()
    {
        for (int index = 0; index < _currencies.Length; index++)
        {
            _currencies[index] = 0;
            EmitSignal(SignalName.CurrencyChanged, index, 0);
        }
        EmitSignal(SignalName.CoinsChanged, 0);
        EmitSignal(SignalName.GemsChanged, 0);
        EmitSignal(SignalName.MagicParticlesChanged, 0);
    }

    private void EmitDedicatedCurrencySignal(CurrencyType type, int amount)
    {
        switch (type)
        {
            case CurrencyType.Coin:
                EmitSignal(SignalName.CoinsChanged, amount);
                break;
            case CurrencyType.Gem:
                EmitSignal(SignalName.GemsChanged, amount);
                break;
            case CurrencyType.MagicParticle:
                EmitSignal(SignalName.MagicParticlesChanged, amount);
                break;
        }
    }
}

public enum RoundEndReason
{
    PlayerDefeated,
    TimeExpired,
    BossDefeated
}
