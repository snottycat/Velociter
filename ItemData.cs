using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ItemData", menuName = "Scriptable Objects/ItemData")]
public class ItemData : ScriptableObject
{
    public Sprite[] sprite;
    public float size;
    public float value;
    public float despawnTime;
    public enum Rarity {Commun = 0, Rare = 1}
    public Color mainColor;
    public Rarity rarity;
    public bool canBeSolded;
    [TextArea]
    public string describtion;
}
