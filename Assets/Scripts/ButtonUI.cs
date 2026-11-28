using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ButtonUI : MonoBehaviour
{
    public GameObject game;
    public string _name;
    public float time;
    public void Open()
    {
        game.SetActive(true);
    }
    public void Close()
    {
        game.SetActive(false);
    }
    public void To()
    {
        SceneTransition.To(_name);
    }
    public void Quit()
    {
        SceneTransition.Quit();
    }
    public void Reload()
    {
        SceneTransition.Reload();
    }
}
