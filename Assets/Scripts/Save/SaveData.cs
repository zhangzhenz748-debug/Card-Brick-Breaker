using System;
using System.Collections.Generic;

/// <summary>
/// 单关成绩记录（存在存档里，不是 Level_SO 的配置）
/// </summary>
[Serializable]
public class LevelRecord
{
    public int index;          // 关卡序号（对应 Level_SO.levels 的下标 + 1）
    public bool cleared;       // 是否通关过
    public int bestScore;      // 历史最高分
    public int stars;          // 最佳星级 0~3
    public int playCount;      // 玩过几次
}

/// <summary>
/// 全部存档数据（序列化成 JSON）
/// 注意：字段类型尽量只用 int / float / bool / string / List，别放 Vector3 之类的
/// </summary>
[Serializable]
public class SaveData
{
    /// <summary>存档版本号，以后加字段时用来做迁移</summary>
    public int version = 1;

    /// <summary>当前进行到第几关（对应 Level_SO.data）</summary>
    public int currentLevel = 1;

    /// <summary>累计总分</summary>
    public int totalScore = 0;

    /// <summary>总游玩次数</summary>
    public int playCount = 0;

    /// <summary>每关的成绩</summary>
    public List<LevelRecord> levels = new List<LevelRecord>();

    // ---------- 设置类（和你 AudioManager 的 PlayerPrefs 可以二选一） ----------
    public float bgmVolume = 0.8f;
    public float sfxVolume = 1.0f;
    public bool muted = false;

    // ---------- 查询 / 修改 ----------

    public LevelRecord GetRecord(int levelIndex)
    {
        for (int i = 0; i < levels.Count; i++)
            if (levels[i].index == levelIndex)
                return levels[i];

        var rec = new LevelRecord { index = levelIndex };
        levels.Add(rec);
        return rec;
    }

    public bool IsCleared(int levelIndex) => GetRecord(levelIndex).cleared;

    public int GetStars(int levelIndex) => GetRecord(levelIndex).stars;

    public int GetBestScore(int levelIndex) => GetRecord(levelIndex).bestScore;

    /// <summary>记录一次通关结果（只在成绩更好时覆盖）</summary>
    public void ReportResult(int levelIndex, int score, int stars)
    {
        var rec = GetRecord(levelIndex);
        rec.playCount++;
        rec.cleared = true;

        if (score > rec.bestScore)
        {
            totalScore += score - rec.bestScore;
            rec.bestScore = score;
        }

        if (stars > rec.stars)
            rec.stars = stars;

        // 通关后把当前关卡推进到下一关
        if (levelIndex >= currentLevel)
            currentLevel = levelIndex + 1;
    }

    /// <summary>记录一次失败（只加次数）</summary>
    public void ReportFail(int levelIndex)
    {
        var rec = GetRecord(levelIndex);
        rec.playCount++;
    }
}
