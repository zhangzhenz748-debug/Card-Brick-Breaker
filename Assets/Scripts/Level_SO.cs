using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[CreateAssetMenu(fileName="Level_SO",menuName = "Level_SO")]
public class Level_SO : ScriptableObject
{
    public int data;//第几关
    public List<Level> levels;
}
