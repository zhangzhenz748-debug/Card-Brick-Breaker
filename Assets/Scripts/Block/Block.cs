using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class Block : MonoBehaviour
{
    //
    public Text text;
    public BlockData Data;
    private int data;
    private int Score;
    public Image my;
    private Animator animator;
    public void Awake()
    {
        my = GetComponent<Image>();
        animator = GetComponent<Animator>();
    }
    public void Init(int data, BlockData blockData)
    {
        this.data = data;
        Score = data;
        my.sprite = blockData.sprite;
        Data = blockData;
        text.text = data.ToString();
        my.color = Color.white;
        animator.runtimeAnimatorController = blockData.controller;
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
        animator.Play(Data.Play(Data.type));
        AudioManager.Sfx(SfxId.HitBlock);
        yield return new WaitForSeconds(0.5f);
        my.color = Color.white;
        //掉落经验，播放动画
        animator.Play("BaseBlock");

    }
    IEnumerator IDeath()
    {
        animator.Play(Data.Play(Data.type));
        AudioManager.Sfx(SfxId.BreakBlock);
        yield return new WaitForSeconds(0.5f);
        animator.Play("BaseBlock");
        if (data <= 0)
        {
            EventHandler.CallRemoveBlock(this);
        }
    }
}
