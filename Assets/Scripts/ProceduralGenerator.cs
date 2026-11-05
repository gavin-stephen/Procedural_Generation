using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProceduralGenerator : MonoBehaviour
{
    [SerializeField]
    private GameObject[] blockPrefab; // Prefab for the block GameObject (0 = Air, 1 = Grass, 2 = Stone etc)
    [SerializeField]
    private int worldSeed = 1529059; //random seed for world generation
    
    private Dictionary<Vector2, Chunk> chunks = new Dictionary<Vector2, Chunk>(); // Store generated chunks with their unique keys

    private void Start()
    {
        Random.InitState(worldSeed); // Initialize the random number generator with the seed
        GenerateChunk(16, 0, 0); // Generate the first chunk at (0, 0)
    }

    public void GenerateChunk(int chunkSize, int chunkX, int chunkZ)
    {
        Chunk newChunk = new Chunk(chunkSize, chunkX, chunkZ);
        GameObject chunkGameObject = new GameObject($"Chunk_{chunkX}_{chunkZ}");
        
        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                int worldX = chunkX * chunkSize + x;
                int worldZ = chunkZ * chunkSize + z;

                float noiseValue = Mathf.PerlinNoise(worldX, worldZ); 
                // Randomly assign block types for demonstration purposes
                newChunk.blockTypes[x, z] = (BlockEnum)Random.Range(0, System.Enum.GetValues(typeof(BlockEnum)).Length);
                
                // Generate blocks for the chunk
                GenerateBlock(chunkGameObject, newChunk, x, 0, z); // Assuming y=0 for simplicity
            }
        }

    }
    private void GenerateBlock(GameObject chunkParent, Chunk chunk, int x, int y, int z)
    {
        BlockEnum blockType = chunk.blockTypes[x, z]; // Assuming y is not used for block type in this example
        GameObject blockPrefabToInstantiate = blockPrefab[(int)blockType];

        if (blockPrefabToInstantiate != null)
        {
            //Chunk position is world position divided by chunk size, so we multiply it back to get the world position of the block
            Vector3 position = new Vector3(chunk.chunkX * chunk.chunkSize + x, y, chunk.chunkZ * chunk.chunkSize + z);
            
            Instantiate(blockPrefabToInstantiate, position, Quaternion.identity, chunkParent.transform);
        }
    }
}
