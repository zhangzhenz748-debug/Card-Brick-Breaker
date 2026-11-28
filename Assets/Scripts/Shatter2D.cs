using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 2D 炸碎消失播放器
/// 用法：挂在被打碎的 Image / SpriteRenderer 上，调用 Shatter() 播放
/// 播完自动隐藏（交给对象池回收）
/// </summary>
[RequireComponent(typeof(Image))]
public class Shatter2D : MonoBehaviour
{
    [Header("时长")]
    public float duration = 0.55f;

    [Header("表现")]
    public bool hideOnFinish = true;

    private Material _mat;
    private Image _image;
    private Coroutine _routine;

    void Awake()
    {
        _image = GetComponent<Image>();
        // ★ 实例化材质，避免所有砖块共用一个
        _mat = new Material(_image.material);
        _image.material = _mat;
    }

    /// <summary>炸碎并消失</summary>
    public void Shatter()
    {
        if (_routine != null) StopCoroutine(_routine);
        gameObject.SetActive(true);
        _routine = StartCoroutine(Routine());
    }

    IEnumerator Routine()
    {
        float t = 0f;
        _mat.SetFloat("_Progress", 0f);

        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, duration);
            _mat.SetFloat("_Progress", Mathf.Clamp01(t));
            yield return null;
        }

        _mat.SetFloat("_Progress", 1f);

        if (hideOnFinish)
            gameObject.SetActive(false);
    }

    /// <summary>对象池取出后重置</summary>
    public void ResetFX()
    {
        _mat.SetFloat("_Progress", 0f);
        transform.localScale = Vector3.one;
        transform.localRotation = Quaternion.identity;
    }
}
