using UnityEngine;

/// <summary>
/// 把 Level_SO（配置）和 SaveData（进度）接起来的工具类
///
/// Level_SO.data      = 当前进行到第几关
/// Level_SO.levels[i] = 第 i+1 关的 TargetScore（配置，不改）
/// 存档里存的是：每关是否通关 / 最高分 / 星级
/// </summary>
public static class LevelProgress
{
    // ---------------- 关卡号 ----------------

    /// <summary>当前关卡（从存档读，取不到就用 SO 里的 data）</summary>
    public static int CurrentLevel(Level_SO so = null)
    {
        if (SaveSystem.IsLoaded)
            return Mathf.Max(1, SaveSystem.Data.currentLevel);

        return so != null ? Mathf.Max(1, so.data) : 1;
    }

    /// <summary>进入某关时调用（切场景前）</summary>
    public static void EnterLevel(Level_SO so)
    {
        if (so == null) return;

        SaveSystem.Load();
        SaveSystem.Data.currentLevel = Mathf.Max(1, so.data);
        SaveSystem.Save();
    }

    // ---------------- 配置查询 ----------------

    /// <summary>第 levelIndex 关（1 起）的分数目标</summary>
    public static float GetTarget(Level_SO so, int levelIndex)
    {
        if (so == null || so.levels == null) return 0f;

        int i = levelIndex - 1;
        if (i < 0 || i >= so.levels.Count) return 0f;

        return so.levels[i].TargetScore;
    }

    public static int LevelCount(Level_SO so)
        => (so != null && so.levels != null) ? so.levels.Count : 0;

    // ---------------- 进度查询 ----------------

    public static bool IsCleared(int levelIndex)
    {
        SaveSystem.Load();
        return SaveSystem.Data.IsCleared(levelIndex);
    }

    public static int GetStars(int levelIndex)
    {
        SaveSystem.Load();
        return SaveSystem.Data.GetStars(levelIndex);
    }

    public static int GetBestScore(int levelIndex)
    {
        SaveSystem.Load();
        return SaveSystem.Data.GetBestScore(levelIndex);
    }

    /// <summary>关卡是否已解锁（第 1 关永远解锁，其余要求上一关通关）</summary>
    public static bool IsUnlocked(int levelIndex)
    {
        if (levelIndex <= 1) return true;
        return IsCleared(levelIndex - 1);
    }

    // ---------------- 结算 ----------------

    /// <summary>
    /// 根据分数算星级
    /// 达到目标 = 1 星，1.5 倍 = 2 星，2 倍 = 3 星
    /// </summary>
    public static int CalcStars(float target, int score)
    {
        if (target <= 0f) return score > 0 ? 1 : 0;

        float r = score / target;
        if (r >= 2.0f) return 3;
        if (r >= 1.5f) return 2;
        if (r >= 1.0f) return 1;
        return 0;
    }

    /// <summary>
    /// 结算时调用：写成绩 + 存盘
    /// 返回本次星级
    /// </summary>
    public static int ReportVictory(Level_SO so, int levelIndex, int score)
    {
        SaveSystem.Load();

        float target = GetTarget(so, levelIndex);
        int stars = CalcStars(target, score);

        SaveSystem.Data.ReportResult(levelIndex, score, stars);
        SaveSystem.Save();

        Debug.Log($"[LevelProgress] 第 {levelIndex} 关通关：{score}/{target}，{stars} 星");
        return stars;
    }

    public static void ReportDefeat(int levelIndex)
    {
        SaveSystem.Load();
        SaveSystem.Data.ReportFail(levelIndex);
        SaveSystem.Save();
    }

    // ---------------- 重置 ----------------

    public static void ResetAll()
    {
        SaveSystem.Delete();
        SaveSystem.Save();
        Debug.Log("[LevelProgress] 进度已清空");
    }
}
