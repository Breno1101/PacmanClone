using System.Collections.Generic;
using UnityEngine;

public static class MazeNavigation
{
    private static bool[,] isWall;
    private static Vector2 origin;
    private static float cellSize;
    private static int gridWidth;
    private static int gridHeight;

    private static readonly Vector2Int[] CardinalDirs =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    public static bool IsReady => isWall != null;

    public static float CellSize => cellSize;

    public static void Configure(MazeGenerator.MazeData maze, Vector2 mazeOrigin, float mazeCellSize)
    {
        isWall = maze.IsWall;
        gridWidth = maze.GridWidth;
        gridHeight = maze.GridHeight;
        origin = mazeOrigin;
        cellSize = mazeCellSize;
    }

    public static void Clear()
    {
        isWall = null;
        gridWidth = 0;
        gridHeight = 0;
        cellSize = 0f;
        origin = Vector2.zero;
    }

    public static Vector2Int WorldToGrid(Vector2 world)
    {
        int x = Mathf.RoundToInt((world.x - origin.x) / cellSize);
        int y = Mathf.RoundToInt((world.y - origin.y) / cellSize);
        return new Vector2Int(
            Mathf.Clamp(x, 0, gridWidth - 1),
            Mathf.Clamp(y, 0, gridHeight - 1));
    }

    public static Vector2 GridToWorld(Vector2Int grid)
    {
        return origin + new Vector2(grid.x * cellSize, grid.y * cellSize);
    }

    public static Vector2Int ClampToGrid(Vector2Int cell)
    {
        if (!IsReady)
            return cell;

        return new Vector2Int(
            Mathf.Clamp(cell.x, 0, gridWidth - 1),
            Mathf.Clamp(cell.y, 0, gridHeight - 1));
    }

    public static bool IsWalkable(Vector2Int cell)
    {
        if (!IsReady)
            return false;

        if (cell.x < 0 || cell.y < 0 || cell.x >= gridWidth || cell.y >= gridHeight)
            return false;

        return !isWall[cell.x, cell.y];
    }

    public static Vector2Int GetNearestWalkable(Vector2Int cell)
    {
        if (IsWalkable(cell))
            return cell;

        if (!IsReady)
            return cell;

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        queue.Enqueue(cell);
        visited.Add(cell);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            foreach (Vector2Int dir in CardinalDirs)
            {
                Vector2Int next = current + dir;
                if (visited.Contains(next))
                    continue;

                visited.Add(next);

                if (IsWalkable(next))
                    return next;

                queue.Enqueue(next);
            }
        }

        return cell;
    }

    public static List<Vector2Int> FindPath(Vector2Int start, Vector2Int goal)
    {
        List<Vector2Int> empty = new List<Vector2Int>();

        if (!IsReady)
            return empty;

        start = GetNearestWalkable(start);
        goal = GetNearestWalkable(goal);

        if (start == goal)
            return empty;

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

        queue.Enqueue(start);
        visited.Add(start);
        cameFrom[start] = start;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();

            if (current == goal)
                return ReconstructPath(cameFrom, start, goal);

            foreach (Vector2Int dir in CardinalDirs)
            {
                Vector2Int next = current + dir;
                if (visited.Contains(next) || !IsWalkable(next))
                    continue;

                visited.Add(next);
                cameFrom[next] = current;
                queue.Enqueue(next);
            }
        }

        return empty;
    }

    static List<Vector2Int> ReconstructPath(
        Dictionary<Vector2Int, Vector2Int> cameFrom,
        Vector2Int start,
        Vector2Int goal)
    {
        List<Vector2Int> path = new List<Vector2Int>();
        Vector2Int current = goal;

        while (true)
        {
            path.Add(current);
            if (current == start)
                break;

            current = cameFrom[current];
        }

        path.Reverse();
        return path;
    }

    public static bool CanStepFromWorld(Vector2 world, Vector2 cardinalDir)
    {
        if (!IsReady || cardinalDir.sqrMagnitude < 0.01f)
            return false;

        Vector2Int cell = GetNearestWalkable(WorldToGrid(world));
        Vector2Int step = new Vector2Int(
            Mathf.RoundToInt(cardinalDir.x),
            Mathf.RoundToInt(cardinalDir.y));

        if (step == Vector2Int.zero)
            return false;

        return IsWalkable(cell + step);
    }

    public static Vector2 GetGridFallbackDirection(Vector2Int from, Vector2Int goal)
    {
        Vector2Int best = from;
        int bestDist = int.MaxValue;

        foreach (Vector2Int dir in CardinalDirs)
        {
            Vector2Int next = from + dir;
            if (!IsWalkable(next))
                continue;

            int dist = Mathf.Abs(next.x - goal.x) + Mathf.Abs(next.y - goal.y);
            if (dist >= bestDist)
                continue;

            bestDist = dist;
            best = next;
        }

        Vector2Int delta = best - from;
        if (delta == Vector2Int.zero)
            return Vector2.zero;

        return new Vector2(delta.x, delta.y);
    }
}
