using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Chunk
{
    public int chunkSize = 16; //arbitrary chunk size
    public int chunkX = 0; //chunk X position ( world space / 16)
    public int chunkZ = 0; //chunk Z position ( world space / 16)
    public BlockEnum[,] blockTypes; //types of each block in the chunk

    public int[][][] xyz; //coordinates of each gameobject
    
    
    public Chunk(int chunkSize, int chunkX, int chunkZ)
    {
        this.chunkSize = chunkSize;
        this.chunkX = chunkX;
        this.chunkZ = chunkZ;
        this.blockTypes = new BlockEnum[chunkSize, chunkSize];
        
    }
}
