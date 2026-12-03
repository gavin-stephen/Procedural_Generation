using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class TreeSettings
{
    public float density = 0f; // The density of trees in the biome (0-1f)
    public TreeType treeType = TreeType.Oak; // The type of tree to generate (e.g., Oak, jungle, etc)
}

public enum TreeType
{
    Oak,
    Jungle, // add more tree types as needed
}