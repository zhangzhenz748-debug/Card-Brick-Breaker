using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class LevelUI : MonoBehaviour
{
    public Level_SO level_SO;
    public Slider slider;//进度条
    public Text Level;
    public Text Value;//百分比
    public Text DataValue;//显示目标分数
    public float Currdata;
    public float Targetdata;
    public GameObject game;
    void Start()
    {
        SetSlider();
        int lv = LevelProgress.CurrentLevel(level_SO);
        float target = LevelProgress.GetTarget(level_SO, lv);
        Init(target);
        Debug.Log("目标管卡"+lv);
    }
    void OnEnable()
    {
        EventHandler.Level += Init;
        EventHandler.Score += SetSlider;
    }
    void OnDisable()
    {
        EventHandler.Level -= Init;
        EventHandler.Score -= SetSlider;
    }
    void Init(float Data)
    {
        DataValue.text = Data.ToString();
        Targetdata = Data;
        Currdata = 0;
        SetSlider();
    }
    void SetSlider()
    {
        Currdata += 1;
        slider.value = Currdata / Targetdata;
        Value.text = (slider.value * 100).ToString() + "%";
        if (Currdata == Targetdata)
        {
            //通关
            Init(Targetdata + Targetdata * 0.2f);
            //开启胜利面板
            game.SetActive(true);
        }
    }
}
