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
    private int[] GenerateChunkHeightMap( int chunkX, int chunkZ)
    {
        int[] heightMap = new int[16 * 16]; // Create a height map array for the chunk
        for (int x = 0; x < 16; x++)
        {
            for (int z = 0; z < 16; z++)
            {
                int worldX = chunkX * 16 + x;
                int worldZ = chunkZ * 16 + z;

                float noiseValue = Mathf.PerlinNoise(worldX * 0.1f, worldZ * 0.1f); // Generate a noise value based on the world coordinates
                int y = Mathf.FloorToInt(noiseValue * 10); // Scale the noise value to a height value (0-10) possibly change later to be more varied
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
        Debug.Log($"HeightMap for chunk ({chunkX}, {chunkZ}): " + string.Join(", ", newChunk.heightMap));
    }

    //TODO: look into adding 'attributes' to chunks, which determine if lakescan be generated and how varied the terrain is.
    private bool CanGenerateLake(int x, int z) //maybe take chunk as an argument instead?
    {
        // TODO: implement generation of lake logic, for now just return false
        Chunk chunk = chunks[new Vector2(x / 16, z / 16)];
        if (chunk.heightMap != null)
        {
            // check height of surrounding blocks to see if a lake can  be generated
            int height = chunk.GetHeight(x % 16, z % 16);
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
