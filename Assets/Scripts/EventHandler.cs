using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class EventHandler
{
    public static event Action<Card> AddCard;
    public static void CallAddCard(Card card)
    {
        AddCard?.Invoke(card);
    }
    public static event Action<Card> RemoveCard;
    public static void CallRemoveCard(Card card)
    {
        RemoveCard?.Invoke(card);
    }
    public static event Action<Block> AddBlock;
    public static void CallAddBlock(Block card)
    {
        AddBlock?.Invoke(card);
    }
    public static event Action<Block> RemoveBlock;
    public static void CallRemoveBlock(Block card)
    {
        RemoveBlock?.Invoke(card);
    }
    public static event Action<BlockType, int> Attack;
    public static void CallAttack(BlockType type, int data)
    {
        Attack?.Invoke(type, data);
    }
    public static event Action HandEvaluatorShow;
    public static void CallHandEvaluatorShow()
    {
        HandEvaluatorShow?.Invoke();
    }
    public static event Action HandEvaluatorClose;
    public static void CallHandEvaluatorClose()
    {
        HandEvaluatorClose?.Invoke();
    }
    public static event Action<GameObject, int> HandEvaluatorAttack;
    public static void CallHandEvaluatorAttack(GameObject card, int data)
    {
        HandEvaluatorAttack?.Invoke(card, data);
    }
    public static event Action<string> CardType;
    public static void CallCardType(string name)
    {
        CardType?.Invoke(name);
    }
    public static event Action<float> Level;
    public static void CallLevel(float data)
    {
        Level?.Invoke(data);
    }
    public static event Action Score;
    public static void CallScore()
    {
        Score?.Invoke();
    }
}
