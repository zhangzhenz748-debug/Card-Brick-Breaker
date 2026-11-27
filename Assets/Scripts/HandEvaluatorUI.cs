using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
public class HandEvaluatorUI : MonoBehaviour
{
    public Text Attack;//单次卡牌伤害
    public Text Data;//总伤害显示
    public GameObject game;
    private int data = 0;
    public static HandEvaluatorUI Instance { get; private set; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);   // 已经有了一份，把自己删掉
            return;
        }
        Instance = this;
    }
    void OnEnable()
    {
        EventHandler.HandEvaluatorAttack += DamagePopup;
        EventHandler.HandEvaluatorClose += Close;
        EventHandler.HandEvaluatorShow += Show;
    }
    void OnDisable()
    {
        EventHandler.HandEvaluatorAttack -= DamagePopup;
        EventHandler.HandEvaluatorClose -= Close;
        EventHandler.HandEvaluatorShow -= Show;
    }
    public void Show()
    {
        data = 0;
        game.SetActive(true);
        Attack.gameObject.SetActive(true);
    }
    public void DamagePopup(GameObject Card, int data)
    {
        Attack.transform.DOKill();                       // ★ 清掉上一次的 tween
        Attack.color=GetColor(Card.GetComponent<Card>().Data.type);
        Attack.transform.localScale = Vector3.zero;
        Attack.transform.position = Card.transform.position;
        Attack.text = data.ToString();
        Attack.transform.DOScale(Vector3.one * 1.2f, 0.3f).SetEase(Ease.OutBack);
        TotalDamage(data);
    }
    public void TotalDamage(int s)
    {
        data += s;
        Data.text = data.ToString();
    }
    public void Close()
    {
        game.SetActive(false);
        Attack.gameObject.SetActive(false);
    }
    public Color GetColor(BlockType type) => type switch
    {
        BlockType.黑桃 => new Color32(45, 45, 48, 255),      // 近黑
        BlockType.红桃 => new Color32(224, 51, 60, 255),     // 红
        BlockType.梅花 => new Color32(47, 168, 79, 255),     // 绿
        BlockType.方块 => new Color32(44, 111, 209, 255),    // 蓝
        _ => Color.white                         // 兜底
    };
}
