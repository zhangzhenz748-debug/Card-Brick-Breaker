using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 存档系统（JSON · 原子写入 · 自动备份 · 自动保存）
///
/// 【用法】
///   SaveSystem.Data.currentLevel           // 读
///   SaveSystem.Data.ReportResult(1, 860, 2) // 记成绩
///   SaveSystem.Save()                       // 存盘
///
/// 【位置】
///   Application.persistentDataPath/save.json
///   Windows : C:/Users/xxx/AppData/LocalLow/<公司名>/<游戏名>/save.json
///   Android : /storage/emulated/0/Android/data/<包名>/files/save.json
///   iOS     : 应用沙盒 Documents 下
/// </summary>
public static class SaveSystem
{
    private const string FILE_NAME = "save.json";
    private const string BACKUP_NAME = "save.bak.json";

    public static SaveData Data { get; private set; }
    public static bool IsLoaded => Data != null;

    /// <summary>存盘成功后触发</summary>
    public static event Action OnSaved;
    /// <summary>读档完成后触发（参数是读到的数据）</summary>
    public static event Action<SaveData> OnLoaded;

    public static string SavePath => Path.Combine(Application.persistentDataPath, FILE_NAME);
    public static string BackupPath => Path.Combine(Application.persistentDataPath, BACKUP_NAME);

    // =========================================================
    // 读
    // =========================================================
    public static SaveData Load()
    {
        if (Data != null) return Data;

        Data = ReadFrom(SavePath);

        // 主档坏了 → 尝试备份
        if (Data == null)
            Data = ReadFrom(BackupPath);

        if (Data == null)
        {
            Data = new SaveData();
            Debug.Log("[SaveSystem] 没有存档，创建新档");
        }
        else
        {
            // 版本迁移预留
            if (Data.version < 1) Data.version = 1;
        }

        OnLoaded?.Invoke(Data);
        return Data;
    }

    private static SaveData ReadFrom(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;

            string json = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(json)) return null;

            var d = JsonUtility.FromJson<SaveData>(json);

            // 防御：JsonUtility 读坏数据会返回 "空对象"（字段全 null）
            if (d == null || d.levels == null)
            {
                Debug.LogWarning($"[SaveSystem] 存档格式错误：{path}");
                return null;
            }
            return d;
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] 读档失败 {path}\n{e}");
            return null;
        }
    }

    // =========================================================
    // 写
    // =========================================================
    public static void Save()
    {
        if (Data == null)
        {
            Debug.LogWarning("[SaveSystem] Data 为空，先 Load()");
            return;
        }

        try
        {
            string json = JsonUtility.ToJson(Data, true);
            string tmp = SavePath + ".tmp";

            // ① 先写临时文件
            File.WriteAllText(tmp, json);

            // ② 旧存档先备份
            if (File.Exists(SavePath))
            {
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                File.Copy(SavePath, BackupPath);
            }

            // ③ 原子替换（避免写一半断电把存档搞坏）
            if (File.Exists(SavePath)) File.Delete(SavePath);
            File.Move(tmp, SavePath);

            OnSaved?.Invoke();
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] 存盘失败：{e}");
        }
    }

    // =========================================================
    // 其他
    // =========================================================
    public static bool HasSave => File.Exists(SavePath);

    /// <summary>删档（测试用，记得别在正式版误调）</summary>
    public static void Delete()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
        }
        catch (Exception e)
        {
            Debug.LogError($"[SaveSystem] 删档失败：{e}");
        }

        Data = new SaveData();
    }

    /// <summary>重新从磁盘读（丢弃内存里的修改）</summary>
    public static void Reload()
    {
        Data = null;
        Load();
    }

    // =========================================================
    // 启动时自动读档
    // =========================================================
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        Load();
    }
}

/// <summary>
/// 自动存盘：切后台、退出、每 30 秒兜底存一次
/// 会在第一个场景自动创建，不需要手动挂
/// </summary>
public class SaveAutoSaver : MonoBehaviour
{
    [Tooltip("定时自动存盘的间隔（秒），0 = 关闭")]
    public float interval = 30f;

    private float _timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        var go = new GameObject("[SaveAutoSaver]");
        go.AddComponent<SaveAutoSaver>();
        DontDestroyOnLoad(go);
    }

    void Update()
    {
        if (interval <= 0f) return;

        // 用 unscaled，暂停时也走
        _timer += Time.unscaledDeltaTime;
        if (_timer >= interval)
        {
            _timer = 0f;
            SaveSystem.Save();
        }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) SaveSystem.Save();     // 手机切后台
    }

    void OnApplicationQuit()
    {
        SaveSystem.Save();                 // 退出游戏
    }
}
