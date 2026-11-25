using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class Biome 
{
    public string name;
    public bool generateWater; 
    public float terrainFrequency; // how frequently the terrain changes in height (0-1f)
    public float terrainAmplitude; // how much the terrain varies in height (0-n blocks)
}
