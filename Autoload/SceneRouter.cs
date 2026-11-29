using Godot;

namespace MinerMouse.Autoload;

public partial class SceneRouter : Node
{
    public const string MainMenuScenePath = "res://Scenes/Main/MainMenu.tscn";
    public const string GameRootScenePath = "res://Scenes/Gameplay/GameRoot.tscn";

    public void OpenMainMenu()
    {
        GetTree().Paused = false;
        ChangeScene(MainMenuScenePath, GameState.MainMenu);
    }

    public void StartNewGame()
    {
        GetNode<GameManager>("/root/GameManager").BeginGameplaySession();
        ChangeScene(GameRootScenePath, GameState.Preparing);
    }

    public void ContinueGame()
    {
        GetNode<GameManager>("/root/GameManager").BeginGameplaySession();
        ChangeScene(GameRootScenePath, GameState.Preparing);
    }

    public void ReloadGameplayScene(string scenePath)
    {
        GetTree().Paused = false;
        ChangeScene(scenePath, GameState.Playing);
    }

    private void ChangeScene(string scenePath, GameState destinationState)
    {
        Error error = GetTree().ChangeSceneToFile(scenePath);
        if (error != Error.Ok)
        {
            GD.PushError($"Failed to change scene to '{scenePath}': {error}");
            return;
        }

        GetNode<GameManager>("/root/GameManager").SetState(destinationState);
    }
}
