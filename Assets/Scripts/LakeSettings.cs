using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class LakeSettings
{
    public bool enabled = false; // Whether lakes can be generated in the biome
    public float chance = 0f; // Chance of generating a lake in the biome (0-1f)
    public BlockEnum liquidBlock = BlockEnum.Water; // The block that makes up the lake (e.g., water, lava)
}