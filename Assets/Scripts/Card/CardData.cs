using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class CardData
{
    public int ID;
    public string Data;//显示的字符串 A,1,2...J,Q,K
    public int value;//实际的数值 1，2，3，4，5，6，7，8，9，10，11，12
    public Sprite sprite;
    public BlockType type;
}
