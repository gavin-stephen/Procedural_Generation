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
    [SerializeField]
    private int worldHeight = 64; // Height of the world (y-axis)
    [Tooltip("Minimum height for terrain generation (avoids generating terrain below y=0, which is configurable bedrock layer)")]
    [SerializeField]
    private int baseHeight = 1; // Min height for terrain generation (avoids generating terrain below y=0, which is configurable bedrock layer)
    [SerializeField]
    private int generationDistance = 2; // Number of chunks to generate around the player (in each direction)
    [SerializeField]
    private int renderDistance = 5; // Number of chunks to render around the player (in each direction)
    
    // cached values for biome generation
    private float biomeOffsetX;
    private float biomeOffsetZ;
    private Dictionary<Vector2, Chunk> chunks = new Dictionary<Vector2, Chunk>(); // Store generated chunks with their unique keys
    private Dictionary<Vector2, GameObject> chunkGameObjects = new Dictionary<Vector2, GameObject>(); // Store generated chunk GameObjects with their unique keys
    private Vector2Int lastPlayerChunk; // Stores last chunk coordinate of player (x,z)
    private bool hasLastPlayerChunk; // Flag to check if lastPlayerChunk has been initialized
    
    private readonly Queue<Vector2> pendingChunks = new Queue<Vector2>();
    private readonly HashSet<Vector2> queuedChunks = new HashSet<Vector2>();
    private bool processingChunkQueue;
    /// <summary>
    /// Initialize the procedural generator by setting the random seed and generating random offsets for biome generation.
    /// </summary>
    private void Start()
    {
        
        Random.InitState(worldSeed); // Initialize the random number generator with the world seed
        biomeOffsetX = Random.Range(0f, 1000f); // Random offsetX for biome generation based on seed
        biomeOffsetZ = Random.Range(0f, 1000f); // Random offsetZ for biome generation based on seed

        playerTransform.position += new Vector3(0, 16, 0); // Move player up to avoid spawning inside terrain
        
        //Minecraft biomes use seed to generate temperature / humidity etc, but a bit too complex for now, so just use seed alone to generate terrain+biomes.
    }
    /// <summary>
    /// Update is called once per frame. 
    /// Checks player position and generates new chunks if the player has moved into a new chunk.
    /// </summary>
    private void Update()
    {
        //Generate new chunks based on player position (if player moves into a new chunk)
        //adjust the player x / z value to be in chunk space
        int clampX = Mathf.FloorToInt(playerTransform.position.x / 16f);
        int clampZ = Mathf.FloorToInt(playerTransform.position.z / 16f);
        Vector2Int currentChunk = new Vector2Int(clampX, clampZ);
        if (hasLastPlayerChunk && currentChunk == lastPlayerChunk)
            return;

        lastPlayerChunk = currentChunk;
        hasLastPlayerChunk = true;
        // generate and despawn chunks based on player position
        GenerateChunksAroundPlayer(currentChunk.x, currentChunk.y, generationDistance);
        DestroyFarChunks(currentChunk.x, currentChunk.y, renderDistance);
    }
    /// <summary>
    /// Called when blocks are modified in the inspector. Regenerates the BlockEnum.cs file to reflect any changes in the blockPrefab array.
    /// </summary>
    private void OnValidate()
    {
        #if UNITY_EDITOR
        blockPrefab = BlockEnumGenerator.EnsureDefaultBlocks(blockPrefab); // Ensure that the default blocks are always present in the blockPrefab array
        BlockEnumGenerator.Generate(blockPrefab); // Regenerate the BlockEnum.cs file whenever the blockPrefab array is modified in the inspector
        #endif
    }
    /// <summary>
    /// Generate chunks around the player within defined radius, skipping already queued and generated chunks.
    /// Adds new chunks to the pending queue for generation.
    /// </summary>
    /// <param name="playerChunkX"></param>
    /// <param name="playerChunkZ"></param>
    /// <param name="radius"></param>
    private void GenerateChunksAroundPlayer(int playerChunkX, int playerChunkZ, int radius)
    {
        for (int x = -radius; x <= radius; x++)
        {
            for (int z = -radius; z <= radius; z++)
            {
                int chunkX = playerChunkX + x;
                int chunkZ = playerChunkZ + z;
                Vector2 key = new Vector2(chunkX, chunkZ);

                if (chunks.ContainsKey(key) || !queuedChunks.Add(key))
                    continue;

                pendingChunks.Enqueue(key);
            }
        }
        if (!processingChunkQueue && pendingChunks.Count > 0)
            StartCoroutine(ProcessChunkQueue());
    }
    /// <summary>
    /// Destroys chunks that are outside the defined renderDistance
    /// Improves performance slightly by removing chunks that are far away from the player and no longer needed.
    /// </summary>
    /// <param name="playerChunkX"></param>
    /// <param name="playerChunkZ"></param>
    /// <param name="radius"></param>
    private void DestroyFarChunks(int playerChunkX, int playerChunkZ, int radius)
    {
        List<Vector2> chunksToRemove = new List<Vector2>();

        foreach (var kvp in chunks)
        {
            Vector2 chunkKey = kvp.Key;
            int chunkX = (int)chunkKey.x;
            int chunkZ = (int)chunkKey.y;

            if (Mathf.Abs(chunkX - playerChunkX) > radius || Mathf.Abs(chunkZ - playerChunkZ) > radius)
            {
                chunksToRemove.Add(chunkKey);
            }
        }

        foreach (var chunkKey in chunksToRemove)
        {
            chunks.Remove(chunkKey);
            if (chunkGameObjects.TryGetValue(chunkKey, out GameObject chunkGO))
            {
                Destroy(chunkGO);
                chunkGameObjects.Remove(chunkKey);
            }
            
        }
    }
    /// <summary>
    /// Generate a height map for the specified chunk using Perlin noise.
    /// </summary>
    /// <param name="chunkX"></param>
    /// <param name="chunkZ"></param>
    /// <param name="frequency"></param>
    /// <param name="amplitude"></param>
    /// <returns> chunkX by chunkZ int array of heights</returns>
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
                int y = Mathf.Min(baseHeight + Mathf.FloorToInt(noiseValue * amplitude), worldHeight); // Scale the noise value to a height value (1-amplitude) possibly change later to be more varied
                // Store the height value in the height map
                heightMap[x * 16 + z] = y;
            }
        }
        return heightMap;
    }
    /// <summary>
    /// Calculate the biome for the specified chunk, sets it in the chunk object and returns the biome object.
    /// </summary>
    /// <param name="chunk"></param>
    /// <returns></returns>
    private Biome CalculateBiome(Chunk chunk)
    {

        float scale = 0.1f; // Scale for the Perlin noise, adjust for more or less variation
        // Calculate the biome based on the chunk's position and the seed
        float noiseValue = Mathf.PerlinNoise(chunk.chunkX * scale +  biomeOffsetX, chunk.chunkZ * scale + biomeOffsetZ); 
        // Map the noise value to a biome index
        int biomeIndex = Mathf.FloorToInt(noiseValue * biomes.Length); 
        biomeIndex = Mathf.Clamp(biomeIndex, 0, biomes.Length - 1); 
        chunk.biome = biomes[biomeIndex]; // Assign the selected biome to the chunk
        return biomes[biomeIndex]; // Return the selected biome

    }
    /// <summary>
    /// Process the queue of pending chunks to generate. This coroutine generates each chunk in the queue one at a time,
    ///  yielding control back to the main thread after each chunk is generated to avoid freezing the game.
    /// </summary>
    /// <returns></returns>
    private IEnumerator ProcessChunkQueue()
    {
        processingChunkQueue = true;

        while (pendingChunks.Count > 0)
        {
            Vector2 key = pendingChunks.Dequeue();

            yield return StartCoroutine(
                GenerateChunkRoutine(chunkSize, (int)key.x, (int)key.y));

            queuedChunks.Remove(key);
        }

        processingChunkQueue = false;
    }
    /// <summary>
    /// Generate a chunk at the specified chunk coordinates. This method generates the height map, terrain blocks, lakes, and trees for the chunk.
    /// </summary>
    /// <param name="size"></param>
    /// <param name="chunkX"></param>
    /// <param name="chunkZ"></param>
    /// <returns></returns>
    private IEnumerator GenerateChunkRoutine(int size, int chunkX, int chunkZ)
    {
        // Keep the existing chunk setup, height-map, terrain, and lake code here.
        Chunk newChunk = new Chunk(size, chunkX, chunkZ);
        GameObject chunkGameObject = new GameObject($"Chunk_{chunkX}_{chunkZ}");
        Dictionary<Vector3, BlockEnum> blockData = new Dictionary<Vector3, BlockEnum>();

        Biome biome = CalculateBiome(newChunk); // calculate biome based on chunk pos and seed (biomeOffsetX/Z from start())

        float chunkFrequency = biome.terrainFrequency;
        float chunkAmplitude = biome.terrainAmplitude;
        newChunk.heightMap = GenerateChunkHeightMap(chunkX, chunkZ, chunkFrequency, chunkAmplitude); // Generate the height map for the new chunk

        newChunk.blockData = blockData;
        // Step 1 : Generate terrain blocks based on the height map (grass on top, stone below)
        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                // Generate blocks based on the height map
                int y = newChunk.heightMap[x * chunkSize + z]; // Retrieve the height value for this (x, z) coordinate
                y = Mathf.Max(0, y); // Ensure the height is not negative
                y = Mathf.Min(worldHeight - 1, y); // Ensure the height is not above the world height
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
        if (CanGenerateLake(newChunk))
        {
            GenerateLake(newChunk);
        }
    
        // Step 3 : Generate trees (if applicable)
        if (CanGenerateTrees(newChunk))
        {
            GenerateTrees(newChunk);
        }

        // TODO: Future add Cave generation here, 'https://mcsrc.dev/2/1.14.4/net/minecraft/world/level/levelgen/carver/CanyonWorldCarver'
        int blocksSinceYield = 0;


        // Final Step: Instantiate the block prefabs for the chunk based on the generated block data
        foreach (var kvp in newChunk.blockData)
        {
            Vector3 position = kvp.Key;

            GenerateBlock(
                kvp.Value,
                chunkGameObject,
                newChunk,
                (int)position.x,
                (int)position.y,
                (int)position.z);

            if (++blocksSinceYield >= 512) // how many blocks to generate before yielding control back to the main thread (to avoid freezing)
            {
                blocksSinceYield = 0;
                yield return null; // Resume next frame.
            }
        }
        chunkGameObjects[new Vector2(chunkX, chunkZ)] = chunkGameObject; // Store the generated chunk GameObject with its unique key
        chunks[new Vector2(chunkX, chunkZ)] = newChunk;
    }
    /// <summary>
    /// Generate a lake in the specified chunk based on the biome's lake settings. The lake is generated as a series of ellipsoids,
    /// with the lower half filled with the biome's liquid block and the upper half carved to air. 
    /// The method ensures that the lake does not open into existing water or lava and does not carve into existing air.
    /// </summary>
    /// <param name="chunk"></param>
    private void GenerateLake(Chunk chunk)
    {
        //based on Minecraft 1.8 Lake generation 
        ////https://github.com/Marcelektro/MCP-919/blob/main/src/minecraft/net/minecraft/world/gen/feature/WorldGenLakes.java
        const int width = 16;
        const int height = 8;

        // Use a per-chunk seed so lake results don't depend on generation order.
        // Minecraft World Gen Seed reference https://github.com/Marcelektro/MCP-919/blob/main/src/minecraft/net/minecraft/world/gen/MapGenBase.java#L33
        // uses roughly chunkX ^ chunkZ ^ worldSeed to generate a unique seed for each chunk, which is then used to generate the terrain for that chunk.
        // used mainly for structures as far as i can tell. 
        // Will treat lakes similarly in this implementation, as they are a structure in the world.
        int seed = chunk.chunkX ^ chunk.chunkZ ^ worldSeed; 
        System.Random random = new System.Random(seed);

        double lakeChance = random.NextDouble();
        Debug.Log($"Lake generation check for biome ({chunk.biome.name}) ({chunk.chunkX}, {chunk.chunkZ}): random value = {lakeChance}, threshold = {chunk.biome.lakeSettings.chance}");
        if (lakeChance >= chunk.biome.lakeSettings.chance)
            return;

        int surfaceY = chunk.GetHeight(width / 2, width / 2);
        if (surfaceY <= 4)
            return;

        int originY = surfaceY - 4;
        if (originY + height > worldHeight)
            return;

        bool[,,] lakeMask = new bool[width, height, width];

        //Generate 4-7 ellipsoids to form the lake shape, with random sizes and positions within the chunk.
        int ellipsoidCount = random.Next(4) + 4;
        for (int n = 0; n < ellipsoidCount; n++)
        {
            double sizeX = random.NextDouble() * 6.0 + 3.0; // Random size between 3.0 and 9.0
            double sizeY = random.NextDouble() * 4.0 + 2.0; // Random size between 2.0 and 6.0
            double sizeZ = random.NextDouble() * 6.0 + 3.0; // Random size between 3.0 and 9.0

            double centerX = random.NextDouble() * (width - sizeX - 2.0) + 1.0 + sizeX / 2.0;
            double centerY = random.NextDouble() * (height - sizeY - 4.0) + 2.0 + sizeY / 2.0;
            double centerZ = random.NextDouble() * (width - sizeZ - 2.0) + 1.0 + sizeZ / 2.0;

            // Mark the blocks within the ellipsoid as part of the lake
            for (int x = 1; x < width - 1; x++)
                for (int z = 1; z < width - 1; z++)
                    for (int y = 1; y < height - 1; y++)
                    {
                        double dx = (x - centerX) / (sizeX / 2.0);
                        double dy = (y - centerY) / (sizeY / 2.0);
                        double dz = (z - centerZ) / (sizeZ / 2.0);

                        if (dx * dx + dy * dy + dz * dz < 1.0)
                            lakeMask[x, y, z] = true; // Mark the block as part of the lake
                    }
        }

        // Validate the cells just outside the proposed cavity before changing any blocks.
        for (int x = 0; x < width; x++) 
            for (int z = 0; z < width; z++)
                for (int y = 0; y < height; y++)
                {
                    if (lakeMask[x, y, z] || !TouchesLake(lakeMask, x, y, z))
                        continue;

                    BlockEnum existing = GetChunkBlock(chunk, x, originY + y, z);

                    // Don't open the upper lake into existing water.
                    if (y >= 4 && IsLiquidBlock(existing))
                        return;

                    // Don't carve the lower lake into air; existing water is allowed.
                    if (y < 4 && existing == BlockEnum.Air)
                        return;
                }

        // The lower half is water; the upper half is carved to air.
        for (int x = 0; x < width; x++)
            for (int z = 0; z < width; z++)
                for (int y = 0; y < height; y++)
                {
                    if (!lakeMask[x, y, z])
                        continue;

                    Vector3 position = new Vector3(x, originY + y, z);

                    if (y < 4)
                        chunk.blockData[position] = chunk.biome.lakeSettings.liquidBlock;
                    else
                        chunk.blockData.Remove(position);
                }
    }
    /// <summary>
    /// Check if the given block type is a liquid block (water or lava).
    /// </summary>
    /// <param name="blockType"></param>
    /// <returns></returns>
    private bool IsLiquidBlock(BlockEnum blockType)
    {
        return blockType == BlockEnum.Water || blockType == BlockEnum.Lava; // Add more liquid block types if needed
    }
    /// <summary>
    /// Generate trees in the specified chunk.
    /// </summary>
    /// <param name="chunk"></param>
    private void GenerateTrees(Chunk chunk)
    {
        int seed = chunk.chunkX ^ chunk.chunkZ ^ worldSeed; // Use the same seed generation method as for lakes
        System.Random random = new System.Random(seed);
        double treeChance = random.NextDouble();
        // tree 
        
        while (treeChance <= chunk.biome.treeSettings.chance)
        {
            int x = random.Next(0, chunk.chunkSize);
            int z = random.Next(0, chunk.chunkSize);
            int y = chunk.GetHeight(x, z);

            // Check if the block at (x, y, z) is suitable for tree generation (just grass now but can be expanded)
            Vector3 position = new Vector3(x, y, z);
            if (chunk.blockData.TryGetValue(position, out BlockEnum blockType) && 
                (blockType == BlockEnum.Grass ))
            {
                // Generate a simple tree structure
                GenerateTree(chunk, x, y + 1, z); // Generate tree starting from one block above the ground
            }
            treeChance = random.NextDouble(); // Generate a new random value for the next tree check
        }
    }
    /// <summary>
    /// Generate a tree at specified x,y,z coordinate based on the given chunk's biome tree settings.
    /// Currently only supports Oak trees, more can be added as desired.
    /// </summary>
    /// <param name="chunk"></param>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="z"></param>
    private void GenerateTree(Chunk chunk, int x, int y, int z)
    {
        
        if (chunk.biome.treeSettings.treeType == TreeType.Oak)
        {
            GenerateOakTree(chunk, x, y, z);
        }
        else if (chunk.biome.treeSettings.treeType == TreeType.Jungle)
        {
            // implement logic for jungle tree generation
        } //expand as desired
    }
    /// <summary>
    /// Generates a simple oak tree structure at the specified coordinates within the given chunk.
    /// The tree consists of a trunk made of log blocks and leaves arranged in a cross shape.
    /// </summary>
    /// <param name="chunk"></param>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="z"></param>
    private void GenerateOakTree(Chunk chunk, int x, int y, int z)
    {
        // Generate a simple oak tree structure
        int trunkHeight = 4; // trunk height
        for (int i = 0 ; i < trunkHeight; i++) 
        {
            Vector3 trunkPosition = new Vector3(x, y + i, z);
            chunk.blockData[trunkPosition] = BlockEnum.Log; // Set the block type to Log for the trunk
        }
        
        // Tree Structure Leaves =  
        // [0 , x , 0]
        // [x , x , x]
        // [0 , x , 0]
        for (int i = trunkHeight - 1; i < trunkHeight+3 ; i++) //leaves start one block below the top of the trunk and go up 3 blocks
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dz) <= 1 ) // Only place leaves in a cross shape, and not at the very top of the tree
                    {
                        if (i == trunkHeight - 1 && dx == 0 && dz == 0) // Skip the trunk block position for the first layer of leaves
                            continue;
                        Vector3 leafPosition = new Vector3(x + dx, y + i, z + dz);
                        chunk.blockData[leafPosition] = BlockEnum.Leaves;
                    }
                }
            }
        }
    }
    /// <summary>
    /// Check if a lake can be generated in the specified chunk based on the biome's lake settings.
    /// </summary>
    /// <param name="chunk"></param>
    /// <returns>True if a lake can be generated, false otherwise.</returns>
    private bool CanGenerateLake(Chunk chunk) 
    {
        if (!chunk.biome.lakeSettings.enabled) 
        {
            return false; // If the biome does not allow water generation, return false
        }
        return true;

    }
    /// <summary>
    /// Check if trees can be generated in the specified chunk based on the biome's tree settings.
    /// </summary>
    /// <param name="chunk"></param>
    /// <returns>True if trees can be generated, false otherwise.</returns>
    private bool CanGenerateTrees(Chunk chunk)
    {
        // Possibly add more complex logic here in the future, but for now just check if the biome allows tree generation
        if (chunk.biome.treeSettings.chance <= 0) 
        {
            return false; // If the biome does not allow tree generation, return false
        }
        return true;
    }
    
    /// <summary>
    /// Generate a block of the specified type at the given coordinates within the chunk. 
    /// This method instantiates the corresponding block prefab at the calculated world position based on the chunk's position and the local coordinates (x, y, z).
    /// </summary>
    /// <param name="blockType"></param>
    /// <param name="chunkParent"></param>
    /// <param name="chunk"></param>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="z"></param>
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
    /// <summary>
    /// Check if the specified coordinates (x, y, z) in the mask are adjacent to any lake blocks.
    /// </summary>
    /// <param name="mask"></param>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="z"></param>
    /// <returns>True if the coordinates are adjacent to a lake block, false otherwise.</returns>
    private static bool TouchesLake(bool[,,] mask, int x, int y, int z)
    {
        return (x > 0 && mask[x - 1, y, z]) ||
            (x < 15 && mask[x + 1, y, z]) ||
            (z > 0 && mask[x, y, z - 1]) ||
            (z < 15 && mask[x, y, z + 1]) ||
            (y > 0 && mask[x, y - 1, z]) ||
            (y < 7 && mask[x, y + 1, z]);
    }
    /// <summary>
    /// Get the block type at the specified coordinates (x, y, z) within the given chunk. 
    /// If the coordinates are out of bounds or if there is no block data for that position, it returns BlockEnum.Air.
    /// </summary>
    /// <param name="chunk"></param>
    /// <param name="x"></param>
    /// <param name="y"></param>
    /// <param name="z"></param>
    /// <returns>The block type at the specified coordinates, or BlockEnum.Air if the coordinates are out of bounds or there is no block data.</returns>
    private BlockEnum GetChunkBlock(Chunk chunk, int x, int y, int z)
    {
        if (x < 0 || x >= chunk.chunkSize ||
            z < 0 || z >= chunk.chunkSize ||
            y < 0 || y >= worldHeight)
            return BlockEnum.Air;

        return chunk.blockData.TryGetValue(new Vector3(x, y, z), out BlockEnum block)
            ? block
            : BlockEnum.Air;
    }

}
