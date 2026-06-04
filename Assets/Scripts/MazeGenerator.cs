using System.Collections.Generic;
using UnityEngine;

public static class MazeGenerator
{
    public struct MazeData
    {
        public bool[,] IsWall;
        public int GridWidth;
        public int GridHeight;
        public int CellsX;
        public int CellsY;
    }

    public static MazeData Generate(int cellsX, int cellsY, int seed, int extraLoops = 3)
    {
        if (cellsX < 2) cellsX = 2;
        if (cellsY < 2) cellsY = 2;

        int gridWidth = cellsX * 2 + 1;
        int gridHeight = cellsY * 2 + 1;
        bool[,] isWall = new bool[gridWidth, gridHeight];

        for (int x = 0; x < gridWidth; x++)
        {
            for (int y = 0; y < gridHeight; y++)
                isWall[x, y] = true;
        }

        System.Random rng = seed == 0 ? new System.Random() : new System.Random(seed);
        Carve(1, 1, isWall, gridWidth, gridHeight, rng);

        for (int i = 0; i < extraLoops; i++)
            TryAddLoop(isWall, gridWidth, gridHeight, rng);

        return new MazeData
        {
            IsWall = isWall,
            GridWidth = gridWidth,
            GridHeight = gridHeight,
            CellsX = cellsX,
            CellsY = cellsY
        };
    }

    static void Carve(int x, int y, bool[,] isWall, int width, int height, System.Random rng)
    {
        isWall[x, y] = false;

        List<Vector2Int> directions = new List<Vector2Int>
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right
        };

        Shuffle(directions, rng);

        foreach (Vector2Int dir in directions)
        {
            int nx = x + dir.x * 2;
            int ny = y + dir.y * 2;

            if (nx <= 0 || ny <= 0 || nx >= width - 1 || ny >= height - 1)
                continue;

            if (!isWall[nx, ny])
                continue;

            isWall[x + dir.x, y + dir.y] = false;
            Carve(nx, ny, isWall, width, height, rng);
        }
    }

    static void TryAddLoop(bool[,] isWall, int width, int height, System.Random rng)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            int x = rng.Next(1, width - 1);
            int y = rng.Next(1, height - 1);

            if (!isWall[x, y])
                continue;

            int pathNeighbors = CountPathNeighbors(isWall, x, y, width, height);
            if (pathNeighbors != 2)
                continue;

            isWall[x, y] = false;
            return;
        }
    }

    static int CountPathNeighbors(bool[,] isWall, int x, int y, int width, int height)
    {
        int count = 0;
        if (x > 0 && !isWall[x - 1, y]) count++;
        if (x < width - 1 && !isWall[x + 1, y]) count++;
        if (y > 0 && !isWall[x, y - 1]) count++;
        if (y < height - 1 && !isWall[x, y + 1]) count++;
        return count;
    }

    static void Shuffle(List<Vector2Int> list, System.Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            Vector2Int temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }
}
