using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using DG.Tweening;
using System;

public class CardManager : MonoBehaviour
{
    public GameObject CardPrefab;
    public int CardData = 5;          // 手牌数量
    public float Gap = 10f;
    public Card_SO card_SO;

    [Header("动画")]
    public float FlyOutTime = 0.25f;  // 飞出
    public float FlyInTime = 0.30f;  // 飞入
    public float Stagger = 0.06f;  // 每张卡错开
    public float MoveTime = 0.20f;  // 补位

    private ObjectPool<GameObject> CardPool;
    private List<Card> hand = new List<Card>();      // 手牌（顺序 = 槽位）
    private List<Card> selected = new List<Card>();      // 选中
    private List<CardData> deck = new List<CardData>();  // 牌堆

    private Vector3[] CardPos;
    private float Width, Height;
    private float offX;               // 屏幕右侧外
    private bool busy;                // 动画中禁止操作

    // ---------------- 初始化 ----------------
    void Awake()
    {
        CardPool = new ObjectPool<GameObject>(
            GetCard, OnGetCard, RemoveCard, DestroyCard,
            defaultCapacity: Mathf.Max(1, CardData),
            maxSize: Mathf.Max(2, CardData * 2));
        var prefabRt = CardPrefab.GetComponent<RectTransform>();
        Width = prefabRt.rect.width;
        Height = prefabRt.rect.height;
        CardPos = new Vector3[Mathf.Max(1, CardData)];
        BuildDeck();
    }
    void Start()          // ★ 等到布局算完
    {
        Canvas.ForceUpdateCanvases();
        RecalcOffX();
        SoltCard();
        DealToFull(CardData, 0f);
    }
    void OnEnable()
    {
        EventHandler.AddCard += Addcards;
        EventHandler.RemoveCard += Removecards;
    }

    void OnDisable()
    {
        EventHandler.AddCard -= Addcards;
        EventHandler.RemoveCard -= Removecards;
    }
    void RecalcOffX()
    {
        var canvasRt = GetComponentInParent<Canvas>()?.GetComponent<RectTransform>();
        float half = (canvasRt != null) ? canvasRt.rect.width * 0.5f : 600f;
        offX = half + Width * 2f;
    }
    void Addcards(Card c)
    {
        if (!selected.Contains(c))
        {
            selected.Add(c);
            //显示卡牌类型
            HandSolver.FindBest(CollectData(selected));
        }
    }
    void Removecards(Card c)
    {
        selected.Remove(c);
    }

    // ---------------- 槽位 ----------------
    void SoltCard()
    {
        int n = Mathf.Max(1, CardData);
        float available = ((RectTransform)transform).rect.width;

        if (available <= 0f)
        {
            Debug.LogError("容器宽度为 0，布局未完成");
            return;
        }

        // ① 先算"刚好铺满"的步长，再收回理想间距
        float step = (n > 1) ? (available - Width) / (n - 1) : 0f;
        step = Mathf.Min(step, Width + Gap);          // 不超过理想间距
        step = Mathf.Max(step, Width * 0.25f);        // 最少叠 75%

        // ② ★ 最终校验：还是超了就继续压，压到 0.15 为止
        float totalWidth = Width + step * (n - 1);
        if (totalWidth > available && n > 1)
        {
            step = (available - Width) / (n - 1);
            step = Mathf.Max(step, Width * 0.15f);
            totalWidth = Width + step * (n - 1);
        }

        // A. 保持中心锚点，把 startX 改成中心坐标系（只改一行）
        float startX = -totalWidth * 0.5f + Width * 0.5f;  // 距【左边缘】

        for (int i = 0; i < n; i++)
            CardPos[i] = new Vector3(startX + i * step, 0f, 0f);

        Debug.Log($"[Solt] available={available} W={Width} step={step} " +
                  $"total={totalWidth} startX={startX}");
    }

    // ---------------- 牌堆 + 洗牌 ----------------
    void BuildDeck()
    {
        deck.Clear();
        if (card_SO != null && card_SO.cardDatas != null)
            deck.AddRange(card_SO.cardDatas);

        Shuffle(deck);
    }

    public static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    CardData DrawCard()
    {
        if (deck.Count == 0) BuildDeck();
        if (deck.Count == 0) return null;

        int last = deck.Count - 1;
        var d = deck[last];
        deck.RemoveAt(last);
        return d;
    }

    // ---------------- 对象池 ----------------
    GameObject GetCard() => Instantiate(CardPrefab, transform);

    void OnGetCard(GameObject go)
    {
        go.SetActive(true);
        var rt = (RectTransform)go.transform;
        rt.DOKill();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.localScale = Vector3.one;
        go.GetComponent<Card>().Init();
    }

    void RemoveCard(GameObject go)
    {
        ((RectTransform)go.transform).DOKill();
        go.SetActive(false);
    }

    void DestroyCard(GameObject go) => Destroy(go);

    // ---------------- 发牌 / 补位 ----------------
    void DealToFull(int count, float delay)
    {
        for (int i = 0; i < count; i++)
        {
            int slot = hand.Count;
            if (slot >= CardPos.Length) break;

            var go = CardPool.Get();
            var card = go.GetComponent<Card>();
            var rt = (RectTransform)go.transform;

            card.SetData(DrawCard());
            hand.Add(card);
            AudioManager.Sfx(SfxId.DealCard, 0.6f);
            rt.DOKill();
            rt.anchoredPosition = new Vector2(offX, CardPos[slot].y);   // 从右侧外开始
            rt.DOAnchorPos(CardPos[slot], FlyInTime)
              .SetDelay(delay + i * Stagger)
              .SetEase(Ease.OutCubic);
        }
    }
    IEnumerator PlayHandAnimation(IList<Card> cards, HandType type, int totalDmg)
    {
        EventHandler.CallHandEvaluatorShow();          // ① 打开面板，total 归零

        float m = HandFormula.M(type);

        foreach (var c in cards)
        {
            if (c == null || c.Data == null) continue;

            int per = Mathf.CeilToInt(c.Data.value * m * HandFormula.K);
            EventHandler.CallHandEvaluatorAttack(c.gameObject, per);   // ② 逐张飘字
            yield return new WaitForSeconds(0.15f);
        }

        yield return new WaitForSeconds(0.6f);
        EventHandler.CallHandEvaluatorClose();         // ③ 关闭
    }
    void RelayoutHand(float delay)
    {
        for (int i = 0; i < hand.Count; i++)
        {
            var rt = (RectTransform)hand[i].transform;
            rt.DOKill();
            rt.DOAnchorPos(CardPos[i], MoveTime)
              .SetDelay(delay)
              .SetEase(Ease.OutQuad);
        }
    }

    // ---------------- 按钮 ----------------
    public void PlayCard()
    {
        AudioManager.Sfx(SfxId.ButtonClick);
        if (busy) return;
        if (selected.Count == 0) { Debug.LogWarning("没选牌"); return; }
        StartCoroutine(PlayRoutine(true));
    }

    public void SwapCard()
    {
        AudioManager.Sfx(SfxId.ButtonClick);
        if (busy) return;
        if (selected.Count == 0) { Debug.LogWarning("没选牌"); return; }
        StartCoroutine(PlayRoutine(false));
    }

    public void ReshuffleHand()
    {
        if (busy) return;
        StartCoroutine(ReshuffleRoutine());
    }

    // ================== ① 取数据（回收前） ==================
    List<CardData> CollectData(List<Card> list)
    {
        var result = new List<CardData>(list.Count);
        foreach (var c in list)
            if (c != null && c.Data != null) result.Add(c.Data);
        return result;
    }

    // ================== ② 主流程 ==================
    IEnumerator PlayRoutine(bool attack)
    {
        busy = true;

        var datas = CollectData(selected);
        HandResult best = default;
        List<Card> usedCards;

        if (attack)
        {
            // ---------- 出牌：挑最优子集 ----------
            best = HandSolver.FindBest(datas);
            if (best.cards == null || best.cards.Count == 0)
            {
                Debug.LogWarning("[出牌] 没有可打出的组合");
                busy = false;
                yield break;
            }

            usedCards = new List<Card>();
            foreach (var c in selected)
                if (c.Data != null && best.cards.Contains(c.Data))
                    usedCards.Add(c);

            Debug.Log($"[出牌] {best.type}  用 {usedCards.Count} 张  伤害 {best.total}");
        }
        else
        {
            // ---------- 换牌：全部换掉，不挑最优 ----------
            usedCards = new List<Card>(selected);
        }

        // ① 没被用到的牌：取消选中（位置等 RelayoutHand 收）
        foreach (var c in selected)
            if (!usedCards.Contains(c)) c.SetSelected(false);

        // ② 结算动画（只对参与计算的牌飘字）
        if (attack)
        {
            yield return PlayHandAnimation(usedCards, best.type, best.total);
            AudioManager.Sfx(SfxId.PlayCard);
        }

        // ③ 只有 usedCards 飞出
        for (int i = 0; i < selected.Count; i++)
        {
            var rt = (RectTransform)selected[i].transform;
            rt.DOKill();
            rt.DOAnchorPosX(offX, FlyOutTime)
              .SetDelay(i * Stagger)
              .SetEase(Ease.InCubic);
        }
        yield return new WaitForSeconds(FlyOutTime + usedCards.Count * Stagger);

        // ④ 只回收 usedCards
        foreach (var c in selected)
        {
            hand.Remove(c);
            CardPool.Release(c.gameObject);
        }


        // ⑤ 攻击
        if (attack && best.damage != null && best.damage.Count > 0)
            yield return AttackRoutine(best.damage);

        // ⑥ 剩余手牌补位 + 补牌
        RelayoutHand(0.05f);
        DealToFull(selected.Count, 0.1f);

        yield return new WaitForSeconds(FlyInTime + usedCards.Count * Stagger + 0.1f);
        busy = false;
        selected.Clear();
        EventHandler.CallCardType(String.Empty);
    }

    // ================== ③ 逐张飘字 ==================
    IEnumerator PlayHandAnimation(List<Card> cards, HandType type, int totalDmg)
    {
        EventHandler.CallHandEvaluatorShow();

        float m = HandFormula.M(type);

        for (int i = 0; i < cards.Count; i++)
        {
            var c = cards[i];
            if (c == null || c.Data == null) continue;

            int per = Mathf.CeilToInt(c.Data.value * m * HandFormula.K);
            EventHandler.CallHandEvaluatorAttack(c.gameObject, per);

            yield return new WaitForSeconds(0.5f);
        }

        yield return new WaitForSeconds(0.6f);
        EventHandler.CallHandEvaluatorClose();
    }

    // ================== ④ 按花色逐次攻击 ==================
    IEnumerator AttackRoutine(Dictionary<BlockType, int> damage)
    {
        int combo = 0;
        foreach (var kv in damage)
        {
            if (kv.Value <= 0) continue;

            for (int i = 0; i < kv.Value; i++)
            {
                EventHandler.CallAttack(kv.Key, 1);
                combo++;                                  // ★ 连击 +1
                if (combo % 3 == 0)                       // ★ 每 3 连击播一次
                    AudioManager.SfxCombo(combo);
                yield return new WaitForSeconds(0.1f);
            }

            Debug.Log($"[攻击] 花色={kv.Key}  次数={kv.Value}");
        }
    }
    IEnumerator ReshuffleRoutine()
    {
        busy = true;

        for (int i = 0; i < hand.Count; i++)
        {
            var rt = (RectTransform)hand[i].transform;
            rt.DOKill();
            rt.DOAnchorPosX(offX, FlyOutTime)
              .SetDelay(i * 0.03f)
              .SetEase(Ease.InCubic);
        }
        yield return new WaitForSeconds(FlyOutTime + hand.Count * 0.03f);

        foreach (var c in hand) CardPool.Release(c.gameObject);
        hand.Clear();
        selected.Clear();

        BuildDeck();                      // 重新洗牌
        DealToFull(CardData, 0.05f);      // 重新发满
        busy = false;
    }
}