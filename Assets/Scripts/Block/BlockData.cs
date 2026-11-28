using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[System.Serializable]
public class BlockData
{
    public int ID;
    public Sprite sprite;
    public BlockType type;
    //动画效果
    public AnimatorOverrideController controller;
    private string[] m={ "红桃","梅花","方块","黑桃"};
    public string Play(BlockType type)
    {
        return m[(int)type];
    }
}
public enum BlockType
{
    红桃=0,梅花,方块,黑桃
}
