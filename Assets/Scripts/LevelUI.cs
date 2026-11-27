using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class LevelUI : MonoBehaviour
{
    public Slider slider;//进度条
    public Text Level;
    public Text Value;//百分比
    public float Currdata;
    public float Targetdata;
    void Start()
    {
        SetSlider();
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
        Targetdata = Data;
        Currdata = 0;
        SetSlider();
    }
    void SetSlider()
    {
        Currdata += 1;
        slider.value = Currdata / Targetdata;
        Value.text = (slider.value * 100).ToString() + "%";
    }
}
