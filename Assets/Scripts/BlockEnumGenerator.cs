
using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

public class BlockEnumGenerator 
{
    private const string outputPath = "Assets/Scripts/BlockEnum.cs";
    private static readonly string[] defaultBlockNames =
    {
        "Air", "Grass", "Stone", "Water", "Sand", "Bedrock", "Log", "Leaves", "Lava"
    };

    /// <summary>
    /// Makes sure the prefab list contains the default blocks at their enum indices.
    /// Any entries after the defaults are left unchanged.
    /// </summary>
    public static GameObject[] EnsureDefaultBlocks(GameObject[] blocks)
    {
        if (blocks == null)
            blocks = new GameObject[defaultBlockNames.Length];

        if (blocks.Length < defaultBlockNames.Length)
            Array.Resize(ref blocks, defaultBlockNames.Length);

        
        blocks[0] = null; // Air = 0, prefab null
        
        //Load the default block prefabs from the Assets/Blocks folder if they are not already assigned in the array
        for (int i = 1; i < defaultBlockNames.Length; i++)
        {
            if (blocks[i] != null)
                continue;
            // Load the prefab from the Assets/Blocks folder based on the default block name
            string prefabPath = $"Assets/Blocks/{defaultBlockNames[i]}.prefab";
            blocks[i] = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath); 
            if (blocks[i] == null)
                Debug.LogError($"Could not find default block prefab at '{prefabPath}'.");
        }

        return blocks;
    }

    /// <summary>
    /// Generates the BlockEnum.cs file based on the block prefabs in the ProceduralGenerator prefab array. 
    /// This method is called whenever the blockPrefab array is modified in the inspector.
    /// </summary>
    /// <param name="blocks"></param>
    public static void Generate(GameObject[] blocks)
    {
        if (blocks == null)
            blocks = new GameObject[0];

        StringBuilder code = new StringBuilder();

        code.AppendLine("public enum BlockEnum");
        code.AppendLine("{");

        AppendDefaultBlockEnums(code);

        // Append any additional blocks beyond the default ones
        HashSet<string> usedBlockNames = new HashSet<string>(defaultBlockNames);
        for (int i = defaultBlockNames.Length; i < blocks.Length; i++)
        {
            if (blocks[i] == null)
            {
                Debug.LogWarning($"Block prefab at index {i} is null. Skipping.");
                continue;
            }

            string enumName = blocks[i].name;
            // Ensure the enum name is unique by appending an index if necessary
            // Stops the compiler from throwing errors if two prefabs have the same name.
            if (!usedBlockNames.Contains(enumName))
                usedBlockNames.Add(enumName);
            else
            {
                // If the name is already used, append a suffix to make it unique ["Block_1", "Block_2" etc.]
                int suffix = 1;
                while (usedBlockNames.Contains($"{enumName}_{suffix}"))
                    suffix++;
                enumName = $"{enumName}_{suffix}";
                usedBlockNames.Add(enumName);
            }
            

            code.AppendLine($"    {enumName} = {i},");
        }

        code.AppendLine("}");
        Debug.Log("Generating BlockEnum:\n" + code.ToString());

        File.WriteAllText(outputPath, code.ToString());
        AssetDatabase.Refresh();
    }
    /// <summary>
    /// Populates BlockEnum.cs with the default block names and their corresponding enum values. 
    /// This ensures that the default blocks are always present in the enum, even if they are not included in the blockPrefab array.
    /// </summary>
    /// <param name="code"></param>
    private static void AppendDefaultBlockEnums(StringBuilder code)
    {
        for (int i = 0; i < defaultBlockNames.Length; i++)
        {
            code.AppendLine($"    {defaultBlockNames[i]} = {i},");
        }
    }
}


