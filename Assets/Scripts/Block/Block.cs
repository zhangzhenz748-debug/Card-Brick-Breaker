using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class Block : MonoBehaviour
{
    //
    public Text text;
    public Image image;
    public BlockData Data;
    private int data;
    private int Score;
    public void Init(int data, BlockData blockData)
    {
        this.data = data;
        Score = data;
        image.sprite = blockData.sprite;
        Data = blockData;
        text.text = data.ToString();
        image.color = Color.white;
        text.color = HandEvaluatorUI.Instance.GetColor(blockData.type);
    }
    public void Damage()
    {
        data -= 1;
        if (data != 0)
        {
            //弹出伤害数字或者是爆炸动画
            text.text = data.ToString();
            StartCoroutine(IDamage());
        }
        else if (data <= 0)
        {
            //清除
            StartCoroutine(IDeath());
        }
        EventHandler.CallScore();
    }
    IEnumerator IDamage()
    {
        image.color = Color.red;
        AudioManager.Sfx(SfxId.HitBlock);
        yield return new WaitForSeconds(0.5f);
        image.color = Color.white;
        //掉落经验，播放动画

    }
    IEnumerator IDeath()
    {
        image.color = Color.red;
        AudioManager.Sfx(SfxId.BreakBlock);
        yield return new WaitForSeconds(0.5f);
        image.color = Color.white;
        if (data <= 0)
        {
            EventHandler.CallRemoveBlock(this);
        }
    }
}
