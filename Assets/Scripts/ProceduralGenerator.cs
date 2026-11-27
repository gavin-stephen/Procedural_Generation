using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ProceduralGenerator : MonoBehaviour
{
    [SerializeField]
    private GameObject[] blockPrefab; // Prefab for the block GameObject (0 = Air, 1 = Grass, 2 = Stone etc)
    [SerializeField]
    private Biome[] biomes; // List of biomes to choose from for terrain generation
    [SerializeField]
    private int worldSeed = 1529059; //random seed for world generation
    [SerializeField]
    Transform playerTransform; // Clunky implementation but just for getting x/z for generating new chunks 
    [SerializeField]
    private int chunkSize = 16; // Size of each chunk (16x16 blocks)
    [Tooltip("Minimum height for terrain generation (avoids generating terrain below y=0, which is configurable bedrock layer)")]
    [SerializeField]
    private int baseHeight = 1; // Min height for terrain generation (avoids generating terrain below y=0, which is configurable bedrock layer)
    
    // cached values for biome generation
    private float biomeOffsetX;
    private float biomeOffsetZ;
    private Dictionary<Vector2, Chunk> chunks = new Dictionary<Vector2, Chunk>(); // Store generated chunks with their unique keys
    private Vector3 cachedPlayerPos;

    private void Start()
    {
        Random.InitState(worldSeed); // Initialize the random number generator with the seed
        biomeOffsetX = Random.Range(0f, 1000f);
        biomeOffsetZ = Random.Range(0f, 1000f);
        //Minecraft biomes use seed to generate temperature / humidity etc, but a bit too complex for now, so just use seed alone to generate terrain+biomes.
    }
    private void Update()
    {
        //Generate new chunks based on player position (if player moves into a new chunk)
        //adjust the player x / z value to be in chunk space
        int clampX = Mathf.FloorToInt(playerTransform.position.x / 16f);
        int clampZ = Mathf.FloorToInt(playerTransform.position.z / 16f);
        //generate x number of chunks around the player
        int x = 3;
        //pretty laggy, should probably move it off the main thread or something lol
        if (clampX > cachedPlayerPos.x || clampX < cachedPlayerPos.x || clampZ > cachedPlayerPos.z || clampZ < cachedPlayerPos.z)
        {
            GenerateChunksAroundPlayer(clampX, clampZ, x);
            cachedPlayerPos = new Vector3(clampX, 0, clampZ);
        }
    }
    private void GenerateChunksAroundPlayer(int playerChunkX, int playerChunkZ, int radius)
    {
        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                int chunkX = playerChunkX + x;
                int chunkZ = playerChunkZ + z;
                if (!chunks.ContainsKey(new Vector2(chunkX, chunkZ)))
                {
                    GenerateChunk(chunkSize, chunkX, chunkZ);
                }
            }
        }
    }
    private int[] GenerateChunkHeightMap( int chunkX, int chunkZ, float frequency, float amplitude)
    {
        int[] heightMap = new int[16 * 16]; // Create a height map array for the chunk
        
        for (int x = 0; x < 16; x++)
        {
            for (int z = 0; z < 16; z++)
            {
                int worldX = chunkX * 16 + x;
                int worldZ = chunkZ * 16 + z;

                
                float noiseValue = Mathf.PerlinNoise(worldX * frequency, worldZ * frequency); // Generate a noise value based on the world coordinates
                Debug.Log("chunk noise value: x:" + x + ", z:" + z + " = " + noiseValue);
                int y = baseHeight + Mathf.FloorToInt(noiseValue * amplitude); // Scale the noise value to a height value (1-amplitude) possibly change later to be more varied
                // Store the height value in the height map
                heightMap[x * 16 + z] = y;
            }
        }
        return heightMap;
    }
    /*
    // Calculate the biome, sets it in the chunk object and returns the biome object.
    */
    private Biome CalculateBiome(Chunk chunk)
    {
        float scale = 0.1f; // Scale for the Perlin noise, adjust for more or less variation
        // Calculate the biome based on the chunk's position and the seed
        float noiseValue = Mathf.PerlinNoise(chunk.chunkX * scale +  biomeOffsetX, chunk.chunkZ * scale + biomeOffsetZ); //
        int biomeIndex = Mathf.FloorToInt(noiseValue * biomes.Length); // Scale the noise value to the number of biomes
        biomeIndex = Mathf.Clamp(biomeIndex, 0, biomes.Length - 1); // Ensure the index is within bounds
        chunk.biome = biomes[biomeIndex]; // Assign the selected biome to the chunk
        return biomes[biomeIndex]; // Return the selected biome
    }
    public void GenerateChunk(int chunkSize, int chunkX, int chunkZ)
    {
        Chunk newChunk = new Chunk(chunkSize, chunkX, chunkZ);
        GameObject chunkGameObject = new GameObject($"Chunk_{chunkX}_{chunkZ}");
        Dictionary<Vector3, BlockEnum> blockData = new Dictionary<Vector3, BlockEnum>();

        Biome biome = CalculateBiome(newChunk); // calculate biome based on chunk pos and seed (biomeOffsetX/Z from start())

        float chunkFrequency = biome.terrainFrequency;
        float chunkAmplitude = biome.terrainAmplitude;
        newChunk.heightMap = GenerateChunkHeightMap(chunkX, chunkZ, chunkFrequency, chunkAmplitude); // Generate the height map for the new chunk
        bool canGenerateLake = CanGenerateLake(newChunk); // Check if a lake can be generated in this chunk

        newChunk.blockData = blockData;
        // Step 1 : Generate terrain blocks based on the height map (grass on top, stone below)
        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                // generate blocks based on the height map
                int y = newChunk.heightMap[x * chunkSize + z]; // Retrieve the height value for this (x, z) coordinate
                for (int i = 0; i <= y; i++)
                {
                    if (i == 0) //Bedrock layer always y=0
                    {
                        blockData[new Vector3(x, i, z)] = BlockEnum.Bedrock; // Store the block
                        continue;
                    }
                    // Determine block type based on preset biome surface/subsurface block.
                    if (i == y)
                    {
                        blockData[new Vector3(x, i, z)] = biome.surfaceBlock; // Store the block
                    }
                    else
                    {
                        blockData[new Vector3(x, i, z)] = biome.subsurfaceBlock; // Store the block
                    }
                    
                }
            }
        }
        
        // Step 2 : Generate water (if applicable)
        if (canGenerateLake)
        {
            GenerateLake(newChunk);
        }
        // Maybe add caves/caverns, depends how tilted i get with trying to generate water? 'https://mcsrc.dev/2/1.14.4/net/minecraft/world/level/levelgen/carver/CanyonWorldCarver'



        // Step 3: FINAL GENERATION OF BLOCKS (instantiate the prefabs)
        foreach (var kvp in newChunk.blockData)
        {
            Debug.Log($"Generating block at position {kvp.Key} with type {kvp.Value}");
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
    
                // Get the height of the neighboring blocks
                int right = chunk.heightMap[(x + 1) * size + z];
                int left = chunk.heightMap[(x - 1) * size + z];
                int forward = chunk.heightMap[x * size + (z + 1)];
                int backward = chunk.heightMap[x * size + (z - 1)];

                int highestNeighbor = Mathf.Max(right, left, forward, backward);
                int lowestNeighbor = Mathf.Min(right, left, forward, backward);

                // Require at least 2 blocks of elevation difference
                if (lowestNeighbor - height <= 1)
                {
                    Debug.Log("Skipping lake generation at position (" + x + ", " + z + ")" + " because the height difference is less than 2. Height: " + height + ", Lowest Neighbor: " + lowestNeighbor);
                    continue;
                }
                    

                float chance = Mathf.PerlinNoise(
                    (chunk.chunkX * size + x) * chunk.biome.terrainFrequency,
                    (chunk.chunkZ * size + z) * chunk.biome.terrainFrequency
                );

                if (chance < chunk.biome.lakeThreshold)
                {
                    Debug.Log("Skipping lake generation at position (" + x + ", " + z + ")" + " Perlin noise chance: " + chance);
                    continue;
                }


                int waterLevel = lowestNeighbor;
                Debug.Log("Generating lake at position (" + x + ", " + z + ") with water level: " + waterLevel + " and height: " + height);
                for (int y = height + 1 ; y < waterLevel; y++)
                {
                    Debug.Log("Generating water block at position (" + x + ", " + y + ", " + z + ")");
                    chunk.blockData[new Vector3(x, y, z)] = BlockEnum.Water;
                }
            }
        }

    }
    //TODO: look into adding 'attributes' to chunks, which determine if lakescan be generated and how varied the terrain is.
    private bool CanGenerateLake(Chunk chunk) 
    {
        // probably just check biome and ignore noise generation
        if (!chunk.biome.generateWater) 
        {
            return false; // If the biome does not allow water generation, return false
        }
        return true;
        // // Possibly add back, but for now just check biome
        // int[] heightMap = chunk.heightMap;
        // float noiseValue = Mathf.PerlinNoise(chunk.chunkX * terrainFrequency, chunk.chunkZ * terrainFrequency); // Generate a noise value based on the chunk coordinates
        // //use noise value to help determine if lake can spawn


        // if ( heightMap.Length > 0)
        // {
        //     int minHeight = Mathf.Min(heightMap);
        //     int maxHeight = Mathf.Max(heightMap);

        //     // Check if the height variation is within a certain threshold for lake generation
        //     if (noiseValue >= lakeThreshold ) 
        //     {
        //         return true; // Lake can be generated
        //     }
        // }

        // return false;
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
