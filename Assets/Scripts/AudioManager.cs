using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>所有音效的 ID（新增音效只加这里 + SO 里配一条）</summary>
public enum SfxId
{
    ButtonClick,
    SelectCard,
    DeselectCard,
    PlayCard,
    DealCard,
    HitBlock,
    BreakBlock,
    Combo,
    Win,
    Lose,
}

/// <summary>音效表：ID → AudioClip + 音量/音高</summary>
[CreateAssetMenu(fileName = "SoundTable", menuName = "Audio/Sound Table")]
public class SoundTable : ScriptableObject
{
    [System.Serializable]
    public class Entry
    {
        public SfxId id;
        public AudioClip clip;

        [Range(0f, 1f)] public float volume = 1f;
        [Range(0.5f, 2f)] public float pitch = 1f;
        [Tooltip("随机音高幅度，避免连续播放听着像机关枪")]
        [Range(0f, 0.3f)] public float pitchRandom = 0.04f;
    }

    public Entry[] sfx;

    [Header("BGM")]
    public AudioClip bgm;

    private Dictionary<SfxId, Entry> _map;

    public Entry Get(SfxId id)
    {
        if (_map == null)
        {
            _map = new Dictionary<SfxId, Entry>();
            if (sfx != null)
                foreach (var e in sfx)
                    if (e != null && e.clip != null)
                        _map[e.id] = e;
        }
        return _map.TryGetValue(id, out var entry) ? entry : null;
    }

    void OnValidate() => _map = null;   // 编辑器里改完立即失效缓存
}

/// <summary>
/// 音频总控：BGM + SFX 池 + 三档音量 + 静音，跨场景常驻。
/// 场景里放一个空物体挂上它，填好 SoundTable 即可。
/// </summary>
[DisallowMultipleComponent]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("配置")]
    public SoundTable table;

    [Header("音量（0~1）")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float bgmVolume = 0.6f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("SFX 声道数")]
    [Range(1, 24)] public int sfxVoiceCount = 10;

    private AudioSource _bgm;
    private AudioSource[] _sfx;
    private int _sfxIndex;

    private bool _muted;
    private Coroutine _bgmFade;

    // 同一音效在极短时间内重复触发时，做一次限流（防止一帧内触发十几次）
    private readonly Dictionary<SfxId, float> _lastPlayTime = new Dictionary<SfxId, float>();
    private const float SameSfxCooldown = 0.03f;

    // ---------------- 生命周期 ----------------
    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // BGM 声道
        _bgm = gameObject.AddComponent<AudioSource>();
        _bgm.loop = true;
        _bgm.playOnAwake = false;
        _bgm.spatialBlend = 0f;

        // SFX 声道池
        _sfx = new AudioSource[Mathf.Max(1, sfxVoiceCount)];
        for (int i = 0; i < _sfx.Length; i++)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            _sfx[i] = s;
        }

        LoadVolume();
        ApplyVolume();
    }

    void Start()
    {
        if (table != null && table.bgm != null)
            PlayBgm(table.bgm);
    }

    // ---------------- BGM ----------------
    public void PlayBgm(AudioClip clip = null, float fadeTime = 0.6f)
    {
        if (clip == null)
        {
            if (table == null || table.bgm == null) return;
            clip = table.bgm;
        }

        if (_bgm == null) return;
        if (_bgm.clip == clip && _bgm.isPlaying) return;

        if (_bgmFade != null) StopCoroutine(_bgmFade);

        if (_bgm.isPlaying)
            _bgmFade = StartCoroutine(CrossFadeTo(clip, fadeTime));
        else
        {
            _bgm.clip = clip;
            _bgm.volume = TargetBgmVolume;
            _bgm.Play();
        }
    }

    public void StopBgm(float fadeTime = 0.3f)
    {
        if (_bgm == null || !_bgm.isPlaying) return;
        if (_bgmFade != null) StopCoroutine(_bgmFade);
        _bgmFade = StartCoroutine(FadeOutAndStop(fadeTime));
    }

    IEnumerator CrossFadeTo(AudioClip clip, float fadeTime)
    {
        float half = Mathf.Max(0.01f, fadeTime * 0.5f);
        float start = _bgm.volume;

        // 淡出
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            _bgm.volume = Mathf.Lerp(start, 0f, t / half);
            yield return null;
        }
        _bgm.volume = 0f;

        // 换曲
        _bgm.clip = clip;
        _bgm.Play();

        // 淡入
        for (float t = 0f; t < half; t += Time.unscaledDeltaTime)
        {
            _bgm.volume = Mathf.Lerp(0f, TargetBgmVolume, t / half);
            yield return null;
        }
        _bgm.volume = TargetBgmVolume;
        _bgmFade = null;
    }

    IEnumerator FadeOutAndStop(float fadeTime)
    {
        float start = _bgm.volume;
        for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
        {
            _bgm.volume = Mathf.Lerp(start, 0f, t / fadeTime);
            yield return null;
        }
        _bgm.Stop();
        _bgm.volume = TargetBgmVolume;
        _bgmFade = null;
    }

    // ---------------- SFX ----------------
    /// <summary>按 ID 播放（推荐）</summary>
    public void PlaySfx(SfxId id, float volumeScale = 1f, float pitchAdd = 0f)
    {
        if (table == null) return;

        var entry = table.Get(id);
        if (entry == null || entry.clip == null) return;

        // 限流：同一音效 30ms 内只播一次
        float now = Time.unscaledTime;
        if (_lastPlayTime.TryGetValue(id, out float last) && now - last < SameSfxCooldown)
            return;
        _lastPlayTime[id] = now;

        float pitch = entry.pitch + pitchAdd;
        if (entry.pitchRandom > 0f)
            pitch += Random.Range(-entry.pitchRandom, entry.pitchRandom);

        PlayClip(entry.clip, entry.volume * volumeScale, pitch);
    }

    /// <summary>直接播一个 clip（音效表里没有的临时音效）</summary>
    public void PlayClip(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
    {
        if (clip == null || _sfx == null || _sfx.Length == 0) return;
        if (_muted) return;

        var src = _sfx[_sfxIndex];
        _sfxIndex = (_sfxIndex + 1) % _sfx.Length;

        src.pitch = Mathf.Clamp(pitch, 0.3f, 3f);
        src.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * masterVolume * volumeScale));
    }

    /// <summary>连击音高递增：combo 从 0 开始，每级 +2 半音</summary>
    public void PlayComboSfx(int combo)
    {
        float pitchAdd = Mathf.Min(combo, 8) * 0.12f;   // 最多抬 8 级
        PlaySfx(SfxId.Combo, 1f, pitchAdd);
    }

    // ---------------- 音量 ----------------
    private float TargetBgmVolume =>
        _muted ? 0f : Mathf.Clamp01(bgmVolume * masterVolume);

    public void SetBgm(float v) { bgmVolume = Mathf.Clamp01(v); ApplyVolume(); SaveVolume(); }
    public void SetSfx(float v) { sfxVolume = Mathf.Clamp01(v); ApplyVolume(); SaveVolume(); }

    public void SetMute(bool mute)
    {
        _muted = mute;
        ApplyVolume();
        PlayerPrefs.SetInt("audio_mute", mute ? 1 : 0);
    }

    public bool IsMuted => _muted;

    void ApplyVolume()
    {
        if (_bgm != null)
            _bgm.volume = _bgm.isPlaying ? TargetBgmVolume : 0f;

        // SFX 由 PlayOneShot 的 volumeScale 控制，这里只处理静音
        if (_muted && _sfx != null)
            foreach (var s in _sfx) s.volume = 0f;
        else if (_sfx != null)
            foreach (var s in _sfx) s.volume = 1f;
    }

    void SaveVolume()
    {
        PlayerPrefs.SetFloat("audio_master", masterVolume);
        PlayerPrefs.SetFloat("audio_bgm", bgmVolume);
        PlayerPrefs.SetFloat("audio_sfx", sfxVolume);
    }

    void LoadVolume()
    {
        masterVolume = PlayerPrefs.GetFloat("audio_master", 1f);
        bgmVolume = PlayerPrefs.GetFloat("audio_bgm", 0.6f);
        sfxVolume = PlayerPrefs.GetFloat("audio_sfx", 1f);
        _muted = PlayerPrefs.GetInt("audio_mute", 0) == 1;
    }

    // ---------------- 静态快捷入口 ----------------
    public static void Sfx(SfxId id, float volumeScale = 1f)
    {
        if (Instance != null) Instance.PlaySfx(id, volumeScale);
    }

    public static void SfxCombo(int combo)
    {
        if (Instance != null) Instance.PlayComboSfx(combo);
    }
    public void SetMaster(float v)
    {
        masterVolume = Mathf.Clamp01(v);
        AudioListener.volume = _muted ? 0f : masterVolume;   // ★ 一行搞定
        SaveVolume();
    }
}
