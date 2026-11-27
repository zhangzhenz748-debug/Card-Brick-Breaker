using System.Collections.Generic;
using UnityEngine;

/// <summary>牌型（强度从低到高）</summary>
public enum HandType
{
    HighCard = 0,     // 散牌
    OnePair,          // 一对
    TwoPair,          // 两对
    ThreeKind,        // 三条
    Straight,         // 顺子
    Flush,            // 同花
    FullHouse,        // 葫芦（3+2）
    FourKind,         // 四条
    StraightFlush     // 同花顺
}

/// <summary>牌型判定</summary>
public static class HandEvaluator
{
    /// <param name="cards">本次打出的牌（1~5 张）</param>
    /// <param name="total">点数总和</param>
    /// <param name="mainSuit">张数最多的花色</param>
    public static HandType Evaluate(IList<CardData> cards,
                                    out int total,
                                    out BlockType mainSuit)
    {
        total = 0;
        mainSuit = default;

        if (cards == null || cards.Count == 0) return HandType.HighCard;

        var suitCount = new Dictionary<BlockType, int>();
        var rankCount = new Dictionary<int, int>();
        var ranks = new List<int>();

        foreach (var c in cards)
        {
            if (c == null) continue;

            total += c.value;                        // ← 字段名按你的 CardData 改
            ranks.Add(c.value);

            suitCount.TryGetValue(c.type, out int s); // ← 字段名按你的 CardData 改
            suitCount[c.type] = s + 1;

            rankCount.TryGetValue(c.value, out int r);
            rankCount[c.value] = r + 1;
        }

        if (ranks.Count == 0) return HandType.HighCard;

        // ---- 主花色 ----
        int maxSuitCount = 0;
        foreach (var kv in suitCount)
            if (kv.Value > maxSuitCount) { maxSuitCount = kv.Value; mainSuit = kv.Key; }

        // ---- 同花：全部同色（5 张）----
        bool isFlush = (maxSuitCount == 5 && cards.Count == 5);

        // ---- 顺子：去重后连续 ----
        ranks.Sort();
        var distinct = new List<int>();
        foreach (var r in ranks)
            if (distinct.Count == 0 || distinct[distinct.Count - 1] != r)
                distinct.Add(r);

        bool isStraight = (distinct.Count == 5);
        if (isStraight)
        {
            for (int i = 1; i < distinct.Count; i++)
                if (distinct[i] - distinct[i - 1] != 1) { isStraight = false; break; }
        }

        // ---- 先判大牌型 ----
        if (isFlush && isStraight) return HandType.StraightFlush;
        if (isFlush) return HandType.Flush;
        if (isStraight) return HandType.Straight;

        // ---- 再判点数分布 ----
        int four = 0, three = 0, pair = 0;
        foreach (var kv in rankCount)
        {
            if (kv.Value == 4) four++;
            else if (kv.Value == 3) three++;
            else if (kv.Value == 2) pair++;
        }

        if (four == 1) return HandType.FourKind;
        if (three == 1 && pair == 1) return HandType.FullHouse;
        if (three == 1) return HandType.ThreeKind;
        if (pair == 2) return HandType.TwoPair;
        if (pair == 1) return HandType.OnePair;
        return HandType.HighCard;
    }
    public static List<(Card card, int dmg)> ComputePerCard(
        IList<Card> cards, HandType type, out int total)
    {
        total = 0;
        var list = new List<(Card, int)>();
        float m = HandFormula.M(type);

        foreach (var c in cards)
        {
            if (c == null || c.Data == null) continue;

            int d = Mathf.CeilToInt(c.Data.value * m * HandFormula.K);
            list.Add((c, d));
            total += d;
        }
        return list;
    }
}

/// <summary>伤害公式：D = ceil(k × M × Σv)</summary>
public static class HandFormula
{
    public const float K = 1f;      // ★ 平衡系数

    public static float M(HandType t) => t switch
    {
        HandType.HighCard => 1.0f,
        HandType.OnePair => 1.5f,
        HandType.TwoPair => 2.0f,
        HandType.ThreeKind => 2.5f,
        HandType.Straight => 2.5f,
        HandType.Flush => 3.0f,
        HandType.FullHouse => 3.5f,
        HandType.FourKind => 4.5f,
        HandType.StraightFlush => 6.0f,
        _ => 1.0f
    };

    public static Dictionary<BlockType, int> Compute(
        IList<CardData> cards, HandType type, out int total)
    {
        total = 0;
        var result = new Dictionary<BlockType, int>();
        if (cards == null || cards.Count == 0) return result;

        var sums = new Dictionary<BlockType, int>();
        foreach (var c in cards)
        {
            if (c == null) continue;
            sums.TryGetValue(c.type, out int v);
            sums[c.type] = v + c.value;
        }

        float m = M(type);
        foreach (var kv in sums)
        {
            int d = Mathf.CeilToInt(kv.Value * m * K);
            if (d <= 0) continue;

            result[kv.Key] = d;
            total += d;
        }
        return result;
    }
}
public struct HandResult
{
    public HandType type;
    public List<CardData> cards;                 // 实际参与计算的牌
    public Dictionary<BlockType, int> damage;    // 各花色伤害
    public int total;                            // 总伤害
}

public static class HandSolver
{
    private static readonly string[] Names =
    {
        "散牌", "一对", "两对", "三条", "顺子",
        "同花", "葫芦", "四条", "同花顺"
    };
    public static int CoreSize(HandType t) => t switch
    {
        HandType.HighCard => 1,   // 散牌只算 1 张
        HandType.OnePair => 2,
        HandType.ThreeKind => 3,
        HandType.TwoPair => 4,
        HandType.FourKind => 4,
        HandType.Straight => 5,
        HandType.Flush => 5,
        HandType.FullHouse => 5,
        HandType.StraightFlush => 5,
        _ => 0
    };
    /// <summary>从选中的牌里挑出【伤害最高】的一个子集</summary>
    public static HandResult FindBest(IList<CardData> cards)
    {
        var best = new HandResult { total = -1, cards = null, damage = null };
        if (cards == null || cards.Count == 0) return best;
        if (cards.Count > 5) return best;

        int n = cards.Count;
        int bestRank = -1;
        HandType type = HandType.Flush;
        for (int mask = 1; mask < (1 << n); mask++)
        {
            var subset = new List<CardData>(n);
            for (int i = 0; i < n; i++)
                if ((mask & (1 << i)) != 0) subset.Add(cards[i]);

            type = HandEvaluator.Evaluate(subset, out _, out _);

            // ★ 关键：张数必须等于牌型的核心张数
            if (subset.Count != HandTypeUtil.CoreSize(type)) continue;

            var dmg = HandFormula.Compute(subset, type, out int total);

            if (total > best.total || (total == best.total && (int)type > bestRank))
            {
                best.total = total;
                best.type = type;
                best.cards = subset;
                best.damage = dmg;
                bestRank = (int)type;
            }
        }
        string name;
        int j = (int)type;
        name = (j >= 0 && j < Names.Length) ? Names[j] : "未知";
        EventHandler.CallCardType(name);
        return best;
    }
}
/// <summary>牌型的显示名 / 核心张数</summary>
public static class HandTypeUtil
{
    private static readonly string[] Names =
    {
        "散牌", "一对", "两对", "三条", "顺子",
        "同花", "葫芦", "四条", "同花顺"
    };

    /// <summary>中文名（UI 显示用）</summary>
    public static string GetName(HandType t)
    {
        int i = (int)t;
        return (i >= 0 && i < Names.Length) ? Names[i] : "未知";
    }

    /// <summary>
    /// 这种牌型“应该用几张牌”。
    /// 用于过滤“5 张里混了个对子”这种脏子集。
    /// </summary>
    public static int CoreSize(HandType t) => t switch
    {
        HandType.HighCard => 1,   // 散牌只算 1 张
        HandType.OnePair => 2,
        HandType.ThreeKind => 3,
        HandType.TwoPair => 4,
        HandType.FourKind => 4,
        HandType.Straight => 5,
        HandType.Flush => 5,
        HandType.FullHouse => 5,
        HandType.StraightFlush => 5,
        _ => 0
    };
}