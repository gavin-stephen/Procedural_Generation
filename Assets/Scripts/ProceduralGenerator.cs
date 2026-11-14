using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProceduralGenerator : MonoBehaviour
{
    [SerializeField]
    private GameObject[] blockPrefab; // Prefab for the block GameObject (0 = Air, 1 = Grass, 2 = Stone etc)
    [SerializeField]
    private int worldSeed = 1529059; //random seed for world generation
    [SerializeField]
    Transform playerTransform; // Clunky implementation but just for getting x/z for generating new chunks 
    private Dictionary<Vector2, Chunk> chunks = new Dictionary<Vector2, Chunk>(); // Store generated chunks with their unique keys

    private void Start()
    {
        Random.InitState(worldSeed); // Initialize the random number generator with the seed
        GenerateChunk(16, 0, 0); // Generate the first chunk at (0, 0)
    }
    private void Update()
    {
        //Generate new chunks based on player position (if player moves into a new chunk)
        //adjust the player x / z value to be in chunk space
        int clampX = Mathf.FloorToInt(playerTransform.position.x / 16f);
        int clampZ = Mathf.FloorToInt(playerTransform.position.z / 16f);
        Debug.Log("chunks count: " + chunks.Count);
        Debug.Log("chunks keys: " + string.Join(", ", chunks.Keys));
        //check if chunk already exists, if not generate it
        if (!chunks.ContainsKey(new Vector2(clampX, clampZ)))
        {
            Debug.Log($"Generating new chunk at ({clampX}, {clampZ})");
            GenerateChunk(16, clampX, clampZ);
        } else
        {
            Debug.Log($"Chunk already exists at ({clampX}, {clampZ})");
        }
    }
    private int getHeight(int x, int z)
    {
        // Use Perlin noise to generate a height value based on x and z coordinates
        float noiseValue = Mathf.PerlinNoise(x * 0.1f, z * 0.1f); // Adjust the scale for desired terrain features
        int height = Mathf.FloorToInt(noiseValue * 10); // Scale the noise value to a height range (e.g., 0-10)
        return height;
    }
    public void GenerateChunk(int chunkSize, int chunkX, int chunkZ)
    {
        Chunk newChunk = new Chunk(chunkSize, chunkX, chunkZ);
        GameObject chunkGameObject = new GameObject($"Chunk_{chunkX}_{chunkZ}");
        Dictionary<Vector3, BlockEnum> blockData = new Dictionary<Vector3, BlockEnum>();

        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                int worldX = chunkX * chunkSize + x;
                int worldZ = chunkZ * chunkSize + z;

                float noiseValue = Mathf.PerlinNoise(worldX, worldZ); 
                
                int y = getHeight(worldX, worldZ);
                for (int i = 0; i <= y; i++)
                {
                    //simple implementation of block gen (grass top layer, stone below)
                    if (i == y)
                    {
                        blockData[new Vector3(x, i, z)] = BlockEnum.Grass; // Store the block
                        GenerateBlock(BlockEnum.Grass, chunkGameObject, newChunk, x, i, z); 
                    }
                    else
                    {
                        blockData[new Vector3(x, i, z)] = BlockEnum.Stone; // Store the block data
                        GenerateBlock(BlockEnum.Stone, chunkGameObject, newChunk, x, i, z); 
                    }
                }
            }
        }
        // Store the block data in the chunk (then can easily reference via coords if end up implementing adding/destroying blocks)
        newChunk.blockData = blockData;
        chunks[new Vector2(chunkX, chunkZ)] = newChunk; // Store the chunk in the dictionary with its unique key
    }
    private void GenerateBlock(BlockEnum blockType, GameObject chunkParent, Chunk chunk, int x, int y, int z)
    {
        //BlockEnum blockType = chunk.blockTypes[x, z]; // Assuming y is not used for block type in this example
        GameObject blockPrefabToInstantiate = blockPrefab[(int)blockType];

        if (blockPrefabToInstantiate != null)
        {
            //Chunk position is world position divided by chunk size, so we multiply it back to get the world position of the block
            Vector3 position = new Vector3(chunk.chunkX * chunk.chunkSize + x, y, chunk.chunkZ * chunk.chunkSize + z);
            
            Instantiate(blockPrefabToInstantiate, position, Quaternion.identity, chunkParent.transform);
        }
    }
}
