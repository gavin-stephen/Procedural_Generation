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

    [SerializeField]
    private int chunkSize = 16; // Size of each chunk (16x16 blocks)
    [SerializeField]
    private float lakeThreshold = 0.55f; // Threshold for lake generation for noise value(0.0 to 1.0, higher values mean fewer lakes)
    [SerializeField]
    private float terrainHeightVariation = 18f; // Amplitude for terrain variation in height map
    [SerializeField]
    private float terrainFrequency = 0.1f; // Frequency for terrain variation in height map
    private Dictionary<Vector2, Chunk> chunks = new Dictionary<Vector2, Chunk>(); // Store generated chunks with their unique keys

    private void Start()
    {
        Random.InitState(worldSeed); // Initialize the random number generator with the seed
        GenerateChunk(chunkSize, 0, 0); // Generate the first chunk at (0, 0)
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
    private int[] GenerateChunkHeightMap( int chunkX, int chunkZ)
    {
        int[] heightMap = new int[16 * 16]; // Create a height map array for the chunk
        for (int x = 0; x < 16; x++)
        {
            for (int z = 0; z < 16; z++)
            {
                int worldX = chunkX * 16 + x;
                int worldZ = chunkZ * 16 + z;

                float noiseValue = Mathf.PerlinNoise(worldX * terrainFrequency, worldZ * terrainFrequency); // Generate a noise value based on the world coordinates
                Debug.Log("chunk noise value: x:" + x + ", z:" + z + " = " + noiseValue);
                int y = Mathf.FloorToInt(noiseValue * terrainHeightVariation); // Scale the noise value to a height value (0-10) possibly change later to be more varied
                // Store the height value in the height map
                heightMap[x * 16 + z] = y;
            }
        }
        return heightMap;
    }
    public void GenerateChunk(int chunkSize, int chunkX, int chunkZ)
    {
        Chunk newChunk = new Chunk(chunkSize, chunkX, chunkZ);
        GameObject chunkGameObject = new GameObject($"Chunk_{chunkX}_{chunkZ}");
        Dictionary<Vector3, BlockEnum> blockData = new Dictionary<Vector3, BlockEnum>();
        newChunk.heightMap = GenerateChunkHeightMap(chunkX, chunkZ); // Generate the height map for the new chunk
        bool canGenerateLake = CanGenerateLake(newChunk); // Check if a lake can be generated in this chunk
        int maxHeight = Mathf.Max(newChunk.heightMap); // Get the maximum height value in the height map


        // Step 1 : Generate terrain blocks based on the height map (grass on top, stone below)
        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                // generate blocks based on the height map
                int y = newChunk.heightMap[x * chunkSize + z]; // Retrieve the height value for this (x, z) coordinate
                for (int i = 0; i <= y; i++)
                {
                    //simple implementation of block gen (grass top layer, stone below)
                    if (i == y)
                    {
                        blockData[new Vector3(x, i, z)] = BlockEnum.Grass; // Store the block
                    }
                    else
                    {
                        blockData[new Vector3(x, i, z)] = BlockEnum.Stone; // Store the block data
                    }
                    
                }
            }
        }

        // Step 2 : Generate water (if applicable)
        if (canGenerateLake)
        {
            GenerateLake(newChunk);
        }
        // Store the block data in the chunk (then can easily reference via coords if end up implementing adding/destroying blocks)
        newChunk.blockData = blockData;



        // Step 3: FINAL GENERATION OF BLOCKS (instantiate the prefabs)
        foreach (var kvp in newChunk.blockData)
        {
            Vector3 position = kvp.Key;
            BlockEnum blockType = kvp.Value;
            GenerateBlock(blockType, chunkGameObject, newChunk, (int)position.x, (int)position.y, (int)position.z);
        }
        chunks[new Vector2(chunkX, chunkZ)] = newChunk; // Store the chunk in the dictionary with its unique key
        Debug.Log($"HeightMap for chunk ({chunkX}, {chunkZ}): " + string.Join(", ", newChunk.heightMap));
    }
    private void GenerateLake(Chunk chunk)
    {
        int size = chunk.chunkSize;
        //TODO: fix lake generation, currently it doesnt generate anything.
        for (int x = 1; x < size - 1; x++)
        {
            for (int z = 1; z < size - 1; z++)
            {
                int height = chunk.heightMap[x * size + z];

                int right = chunk.heightMap[(x + 1) * size + z];
                int left = chunk.heightMap[(x - 1) * size + z];
                int forward = chunk.heightMap[x * size + z + 1];
                int backward = chunk.heightMap[x * size + z - 1];

                int highestNeighbor = Mathf.Max(right, left, forward, backward);
                int lowestNeighbor = Mathf.Min(right, left, forward, backward);

                // Require at least 3 blocks of elevation difference
                if (lowestNeighbor >= height || highestNeighbor - lowestNeighbor < 3)
                {
                    Debug.Log("Skipping lake generation at position (" + x + ", " + z + ")");
                    continue;
                }
                    

                float chance = Mathf.PerlinNoise(
                    (chunk.chunkX * size + x) * terrainFrequency,
                    (chunk.chunkZ * size + z) * terrainFrequency
                );

                if (chance < lakeThreshold)
                {
                    Debug.Log("Skipping lake generation at position (" + x + ", " + z + ")" + " Perlin noise chance: " + chance);
                    continue;
                }


                int waterLevel = lowestNeighbor;

                for (int y = height + 1; y < waterLevel; y++)
                {
                    chunk.blockData[new Vector3(x, y, z)] = BlockEnum.Water;
                }
            }
        }
    }
    //TODO: look into adding 'attributes' to chunks, which determine if lakescan be generated and how varied the terrain is.
    private bool CanGenerateLake(Chunk chunk) 
    {
        int[] heightMap = chunk.heightMap;
        float noiseValue = Mathf.PerlinNoise(chunk.chunkX * terrainFrequency, chunk.chunkZ * terrainFrequency); // Generate a noise value based on the chunk coordinates
        //use noise value to help determine if lake can spawn


        if ( heightMap.Length > 0)
        {
            int minHeight = Mathf.Min(heightMap);
            int maxHeight = Mathf.Max(heightMap);

            // Check if the height variation is within a certain threshold for lake generation
            if (noiseValue >= lakeThreshold && maxHeight - minHeight > 3) // Example threshold, adjust as needed
            {
                return true; // Lake can be generated
            }
        }

        return false;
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
