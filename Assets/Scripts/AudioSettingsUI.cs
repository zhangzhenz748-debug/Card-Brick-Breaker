using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsUI : MonoBehaviour
{
    [Header("引用")]
    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider sfxSlider;

    [Header("试听")]
    public bool previewSfx = true;

    void Start()
    {
        var am = AudioManager.Instance;
        if (am == null)
        {
            Debug.LogError("[AudioSettingsUI] 场景里没有 AudioManager");
            return;
        }

        // ★ 用 SetValueWithoutNotify，避免赋值时触发 onValueChanged 反向覆盖
        masterSlider.SetValueWithoutNotify(am.masterVolume);
        bgmSlider.SetValueWithoutNotify(am.bgmVolume);
        sfxSlider.SetValueWithoutNotify(am.sfxVolume);

        // 订阅
        masterSlider.onValueChanged.AddListener(am.SetMaster);
        bgmSlider.onValueChanged.AddListener(am.SetBgm);

        sfxSlider.onValueChanged.AddListener(v =>
        {
            am.SetSfx(v);
            if (previewSfx) AudioManager.Sfx(SfxId.ButtonClick);   // 拖的时候能听到
        });
    }
}