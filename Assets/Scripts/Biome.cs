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
    public float lakeThreshold; // the threshold for generating lakes (0-1f)
    public float treeDensity; // the density of trees in the biome (0-1f)
    public BlockEnum surfaceBlock; // the block that makes up the surface of the biome
    public BlockEnum subsurfaceBlock; // the block that makes up the subsurface of the biome

    // Possibly use a 'BiomeGraph' 
    //https://static.wikia.nocookie.net/minecraft_gamepedia/images/7/73/BiomesGraph.png/revision/latest/scale-to-width-down/1000?cb=20200409011906
}
