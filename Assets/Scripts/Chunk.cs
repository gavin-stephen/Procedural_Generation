using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Chunk
{
    public int chunkSize = 16; //arbitrary chunk size
    public int chunkX = 0; //chunk X position ( world space / 16)
    public int chunkZ = 0; //chunk Z position ( world space / 16)
    public int[] heightMap; // Store the height values for each (x, z) coordinate in the chunk
    public Dictionary<Vector3, BlockEnum> blockData; // Store block data as a set of Vector3 positions and their corresponding BlockEnum types
    public Biome biome; // Store the biome associated with this chunk
    public Chunk(int chunkSize, int chunkX, int chunkZ)
    {
        this.chunkSize = chunkSize;
        this.chunkX = chunkX;
        this.chunkZ = chunkZ;
        this.blockData = new Dictionary<Vector3, BlockEnum>();
        this.heightMap = new int[chunkSize * chunkSize];
    }
    /// <summary>
    /// Get the height value for a specific (x, z) coordinate within the chunk.
    /// </summary>
    /// <param name="x"></param>
    /// <param name="z"></param>
    /// <returns>int heightmap value</returns>
    public int GetHeight(int x, int z)
    {
        return heightMap[x * chunkSize + z]; // Retrieve the height value for the given (x, z) coordinate
    }
}
