using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class CarTypeUI : MonoBehaviour
{
    public Text text;
    void OnEnable()
    {
        EventHandler.CardType += SetTetx;
    }
    void OnDisable()
    {
        EventHandler.CardType -= SetTetx;
    }
    void SetTetx(string name)
    {
        text.text = name;
    }
}
