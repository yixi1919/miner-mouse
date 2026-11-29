namespace MinerMouse.Core;

public static class LevelCatalog
{
    public static readonly string[] Names =
        { "矿山外围", "废弃矿坑", "地下菌窟", "爆破作业区", "魔晶矿脉", "古代矿井核心", "古墓矿层" };

    public static string ScenePath(int index) => $"res://Scenes/Gameplay/Levels/Region{index + 1}.tscn";

    public static int IndexOf(string scenePath)
    {
        for (int index = 0; index < Names.Length; index++)
            if (ScenePath(index) == scenePath) return index;
        return -1;
    }
}
