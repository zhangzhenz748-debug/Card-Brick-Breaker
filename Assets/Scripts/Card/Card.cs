using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using DG.Tweening;

public class Card : MonoBehaviour, IPointerClickHandler
{
    //public Text text;
    public Image image;
    public Text Damage;//伤害数值显示

    private bool isSelected;
    public CardData Data { get; private set; }
    public void SetData(CardData data)
    {
        Damage.gameObject.SetActive(false);
        Data = data;
        if (data != null)
        {
            if (image != null) image.sprite = data.sprite;
            if (Damage != null)
            {
                Damage.text = data.Data;
            }
        }
        isSelected = false;
    }

    public void Init()
    {
        isSelected = false;
        transform.localScale = Vector3.one;
        image.color = Color.white;
    }
    public void DamageScale()
    {
        StartCoroutine(IDamageScale());
    }
    IEnumerator IDamageScale()
    {
        Damage.gameObject.SetActive(true);
        Damage.transform.DOScale(5f, 0.3f);
        yield return new WaitForSeconds(0.4f);
        Damage.gameObject.SetActive(false);
        yield return null;
    }
    public void SetSelected(bool value)
    {
        //变灰
        isSelected = false;
        image.color = new Color(0.748f,0.748f,0.748f);
        var rt = (RectTransform)transform;
        rt.DOAnchorPosY(rt.anchoredPosition.y + (isSelected ? 10f : -10f), 0.15f)
          .SetEase(Ease.OutQuad);
        // 位置由 CardManager 的 RelayoutHand 统一收回，这里不改坐标
    }
    public void OnPointerClick(PointerEventData eventData)
    {
        isSelected = !isSelected;

        var rt = (RectTransform)transform;
        rt.DOKill();
        rt.DOAnchorPosY(rt.anchoredPosition.y + (isSelected ? 50f : -50f), 0.15f)
          .SetEase(Ease.OutQuad);

        if (isSelected)
        {
            AudioManager.Sfx(SfxId.SelectCard);      // ★
            EventHandler.CallAddCard(this);
        }
        else
        {
            AudioManager.Sfx(SfxId.DeselectCard);    // ★
            EventHandler.CallRemoveCard(this);
        }
    }
}
