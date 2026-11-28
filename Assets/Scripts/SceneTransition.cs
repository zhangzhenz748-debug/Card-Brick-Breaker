using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
/// <summary>
/// 场景切换管理器（单例 · 淡入淡出 + 异步加载 + 进度回调）
///
/// 【最简用法】
///   SceneTransition.To("Game");                       // 淡出 → 加载 → 淡入
///   SceneTransition.To("Game", 0.4f, 0.4f);           // 指定淡出/淡入时长
///
/// 【订阅事件做 Loading 界面】
///   SceneTransition.OnProgress += p => bar.fillAmount = p;
///   SceneTransition.OnLoadComplete += name => Debug.Log(name + " 加载完");
///
/// 【场景里需要准备】
///   Canvas 下放一个全屏 Image（黑色），CanvasGroup 可选；
///   挂上本脚本，把 curtain 拖进去即可。
///   如果场景里没有，会自动创建一个（黑屏 + 文字），保证不会卡死。
/// </summary>
[DisallowMultipleComponent]
public class SceneTransition : MonoBehaviour
{
    // ---------------- 单例 ----------------
    public static SceneTransition Instance { get; private set; }
    /// <summary>是否正在切换中（外部可用来禁用输入）</summary>
    public static bool IsLoading { get; private set; }
    // ---------------- 事件 ----------------
    /// <summary>开始切换到某个场景</summary>
    public static event Action<string> OnLoadStart;
    /// <summary>加载进度 0~1</summary>
    public static event Action<float> OnProgress;
    /// <summary>加载完成（已激活新场景）</summary>
    public static event Action<string> OnLoadComplete;
    // ---------------- Inspector ----------------
    [Header("遮罩")]
    [Tooltip("全屏遮罩 Image（建议黑色）")]
    public Image curtain;
    [Tooltip("遮罩的 CanvasGroup，没有就用 Image.color.a 控制")]
    public CanvasGroup curtainGroup;
    [Header("提示")]
    [Tooltip("加载中的文字（可选）")]
    public Text loadingText;
    [Tooltip("加载中的转圈图（可选，会自动旋转）")]
    public Image spinner;
    [Header("参数")]
    [Tooltip("淡出/淡入默认时长")]
    public float defaultFade = 0.3f;
    [Tooltip("遮罩最少停留时间（防止闪一下）")]
    public float minShowTime = 0.35f;
    [Tooltip("加载进度条（可选）")]
    public Image progressBar;
    [Header("外观")]
    public Color curtainColor = Color.black;
    // ---------------- 内部 ----------------
    private Coroutine _routine;
    private float _curtainAlpha;
    // =========================================================
    // 生命周期
    // =========================================================
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        EnsureVisual();
        SetAlpha(0f);
        SetBlocking(false);
    }
    void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsLoading = false;
        }
    }
    void Update()
    {
        if (spinner != null && IsLoading)
            spinner.transform.Rotate(0f, 0f, -180f * Time.unscaledDeltaTime);
    }
    // =========================================================
    // 静态入口
    // =========================================================
    /// <summary>切换到指定场景（推荐用这个）</summary>
    public static void To(string sceneName, float fadeOut = -1f, float fadeIn = -1f)
    {
        var inst = EnsureInstance();
        if (inst == null)
        {
            // 兜底：没有管理器就直接切
            SceneManager.LoadScene(sceneName);
            return;
        }
        inst.LoadScene(sceneName, fadeOut, fadeIn);
    }
    /// <summary>按 build index 切换</summary>
    public static void To(int sceneIndex, float fadeOut = -1f, float fadeIn = -1f)
    {
        var inst = EnsureInstance();
        if (inst == null)
        {
            SceneManager.LoadScene(sceneIndex);
            return;
        }
        inst.LoadSceneByIndex(sceneIndex, fadeOut, fadeIn);
    }
    /// <summary>重新加载当前场景</summary>
    public static void Reload(float fadeOut = -1f, float fadeIn = -1f)
    {
        To(SceneManager.GetActiveScene().name, fadeOut, fadeIn);
    }
    /// <summary>离开游戏（有遮罩）</summary>
    public static void Quit()
    {
        var inst = EnsureInstance();
        if (inst == null)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            return;
        }
        inst.StartCoroutine(inst.QuitRoutine());
    }
    private static SceneTransition EnsureInstance()
    {
        if (Instance != null) return Instance;
        // 场景里没有 → 自动建一个，避免黑屏失败
        var go = new GameObject("[SceneTransition]");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        go.AddComponent<CanvasScaler>();
        go.AddComponent<GraphicRaycaster>();
        var inst = go.AddComponent<SceneTransition>();
        return inst;
    }
    // =========================================================
    // 加载流程
    // =========================================================
    public void LoadScene(string sceneName, float fadeOut = -1f, float fadeIn = -1f)
    {
        if (IsLoading) return;
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogError("[SceneTransition] 场景名为空");
            return;
        }
        _routine = StartCoroutine(LoadRoutine(
            () => SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single),
            sceneName,
            fadeOut < 0 ? defaultFade : fadeOut,
            fadeIn < 0 ? defaultFade : fadeIn));
    }
    public void LoadSceneByIndex(int index, float fadeOut = -1f, float fadeIn = -1f)
    {
        if (IsLoading) return;
        _routine = StartCoroutine(LoadRoutine(
            () => SceneManager.LoadSceneAsync(index, LoadSceneMode.Single),
            "Scene " + index,
            fadeOut < 0 ? defaultFade : fadeOut,
            fadeIn < 0 ? defaultFade : fadeIn));
    }
    private IEnumerator LoadRoutine(Func<AsyncOperation> loader,
                                    string label,
                                    float fadeOut, float fadeIn)
    {
        IsLoading = true;
        SetBlocking(true);
        OnLoadStart?.Invoke(label);
        if (loadingText != null) loadingText.gameObject.SetActive(true);
        if (spinner != null) spinner.gameObject.SetActive(true);
        if (progressBar != null) progressBar.fillAmount = 0f;
        // ① 淡出（遮罩变黑）
        yield return FadeTo(1f, fadeOut);
        // ② 开始异步加载，但不立刻激活
        AsyncOperation op = loader();
        if (op == null)
        {
            Debug.LogError($"[SceneTransition] 场景 '{label}' 加载失败：检查是否已加入 Build Settings");
            yield return FadeTo(0f, fadeIn);
            SetBlocking(false);
            IsLoading = false;
            _routine = null;
            yield break;
        }
        op.allowSceneActivation = false;
        float t0 = Time.unscaledTime;
        float shown = 0f;
        // ③ 等加载到 0.9（Unity 到 0.9 就会卡住等激活）
        while (op.progress < 0.9f)
        {
            shown = Mathf.Clamp01(op.progress / 0.9f);
            OnProgress?.Invoke(shown);
            if (progressBar != null) progressBar.fillAmount = shown;
            yield return null;
        }
        OnProgress?.Invoke(1f);
        if (progressBar != null) progressBar.fillAmount = 1f;
        // ④ 保证遮罩至少停留一会儿
        float elapsed = Time.unscaledTime - t0;
        if (elapsed < minShowTime)
            yield return new WaitForSecondsRealtime(minShowTime - elapsed);
        // ⑤ 激活新场景
        op.allowSceneActivation = true;
        while (!op.isDone)
            yield return null;
        OnLoadComplete?.Invoke(label);
        // ⑥ 淡入
        yield return FadeTo(0f, fadeIn);
        if (loadingText != null) loadingText.gameObject.SetActive(false);
        if (spinner != null) spinner.gameObject.SetActive(false);
        SetBlocking(false);
        IsLoading = false;
        _routine = null;
    }
    private IEnumerator QuitRoutine()
    {
        IsLoading = true;
        SetBlocking(true);
        yield return FadeTo(1f, defaultFade);
        yield return new WaitForSecondsRealtime(0.1f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    // =========================================================
    // 遮罩控制
    // =========================================================
    private IEnumerator FadeTo(float target, float duration)
    {
        if (duration <= 0f)
        {
            SetAlpha(target);
            yield break;
        }
        float start = _curtainAlpha;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / duration;
            SetAlpha(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
        }
        SetAlpha(target);
    }
    private void SetAlpha(float a)
    {
        _curtainAlpha = Mathf.Clamp01(a);
        Color c = curtainColor;
        c.a = _curtainAlpha;
        if (curtain != null) curtain.color = c;
        if (curtainGroup != null) curtainGroup.alpha = _curtainAlpha;
    }
    private void SetBlocking(bool block)
    {
        if (curtainGroup != null)
        {
            curtainGroup.blocksRaycasts = block;
            curtainGroup.interactable = false;
        }
        else if (curtain != null)
        {
            curtain.raycastTarget = block;
        }
    }
    /// <summary>场景里没配遮罩时，自动补一套，保证不会黑屏卡死</summary>
    private void EnsureVisual()
    {
        if (curtain == null)
        {
            var go = new GameObject("Curtain", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = curtainColor;
            img.raycastTarget = true;
            curtain = img;
            curtainGroup = go.AddComponent<CanvasGroup>();
        }
        if (curtainGroup == null && curtain != null)
            curtainGroup = curtain.GetComponent<CanvasGroup>();
    }
}