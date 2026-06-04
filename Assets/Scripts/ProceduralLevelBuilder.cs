using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class ProceduralLevelBuilder : MonoBehaviour
{
    public static ProceduralLevelBuilder Instance { get; private set; }

    [Header("Maze size (cell count)")]
    [SerializeField] private int cellsX = 13;
    [SerializeField] private int cellsY = 9;

    [Header("Generation")]
    [SerializeField] private float cellSize = 1.1f;
    [SerializeField] private int seed;
    [SerializeField] private int extraLoops = 3;
    [SerializeField] [Range(0.5f, 1f)] private float pelletDensity = 0.85f;

    [Header("Actor scale in procedural maze")]
    [Tooltip("Tamanho visual do sprite em relação à largura do corredor (Player e Enemy ficam iguais).")]
    [SerializeField] [Range(0.55f, 0.95f)] private float actorVisualFill = 0.74f;
    [Tooltip("Hitbox menor que o corredor para permitir curvas sem alinhamento perfeito.")]
    [SerializeField] [Range(0.4f, 0.75f)] private float actorColliderFill = 0.52f;
    [SerializeField] private float actorSpawnRadius = 0.45f;

    [Header("References (optional — auto-find if empty)")]
    [SerializeField] private Transform wallsParent;
    [SerializeField] private Transform player;
    [SerializeField] private Transform enemy;
    [SerializeField] private GameObject wallPrefab;
    [SerializeField] private GameObject pelletPrefab;

    [Header("Camera")]
    [SerializeField] private bool adjustCamera = true;
    [SerializeField] private float cameraPadding = 1f;

    public Vector2 PlayerSpawnWorld { get; private set; }

    // Frota clássica: cor + personalidade por índice (0 = fantasma primário da cena).
    static readonly Color[] FleetColors =
    {
        new Color(0.95f, 0.15f, 0.15f, 1f), // vermelho — direto
        new Color(0.95f, 0.45f, 0.75f, 1f), // rosa — emboscada
        new Color(0.15f, 0.85f, 0.95f, 1f), // ciano — errante
        new Color(0.95f, 0.55f, 0.12f, 1f)  // laranja — emboscada
    };

    static readonly GhostPersonality[] FleetPersonalities =
    {
        GhostPersonality.Direct,
        GhostPersonality.Ambush,
        GhostPersonality.Wander,
        GhostPersonality.Ambush
    };

    private Transform generatedRoot;
    private readonly List<Vector2Int> pathCells = new List<Vector2Int>();
    private readonly HashSet<Vector2Int> pathCellSet = new HashSet<Vector2Int>();
    private LayerMask wallLayerMask;
    private Vector2 mazeCenter;
    private Vector2 mazeOrigin;

    void Awake()
    {
        Instance = this;
        wallLayerMask = LayerMask.GetMask("Wall");
        BuildLevel();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void BuildLevel()
    {
        ResolveReferences();
        CenterMazeLayout();
        HideManualLevel();

        int usedSeed = MazeRuntimeState.ConsumeSeedForGeneration(seed);
        if (usedSeed == 0)
            usedSeed = Random.Range(1, int.MaxValue);

        MazeGenerator.MazeData maze = MazeGenerator.Generate(cellsX, cellsY, usedSeed, extraLoops);
        mazeOrigin = GetMazeOrigin(maze.GridWidth, maze.GridHeight);
        mazeCenter = GetMazeCenter(maze.GridWidth, maze.GridHeight, mazeOrigin, cellSize);
        MazeNavigation.Configure(maze, mazeOrigin, cellSize);

        EnsureGeneratedRoot();
        ClearGeneratedChildren();
        pathCells.Clear();
        pathCellSet.Clear();

        SpawnWalls(maze, mazeOrigin);
        Physics2D.SyncTransforms();

        CollectPathCells(maze);
        Vector2Int playerCell = FindSpawnCell(preferCorner: true);
        Vector2Int enemyCell = FindSpawnCell(preferCorner: false, avoid: playerCell);

        List<Vector2Int> powerCells = ChoosePowerPelletCells(playerCell);
        SpawnPellets(maze, mazeOrigin, playerCell, enemyCell, powerCells);
        SpawnPowerPellets(powerCells);
        PlaceActors(playerCell, enemyCell, mazeOrigin);
        SpawnGhostFleet();
        RefreshGameManager();

        if (adjustCamera)
            FitCamera(maze.GridWidth, maze.GridHeight, mazeCenter);
    }

    void ResolveReferences()
    {
        if (wallsParent == null)
        {
            GameObject walls = GameObject.Find("Walls");
            if (walls != null)
                wallsParent = walls.transform;
        }

        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (enemy == null)
        {
            GameObject enemyObject = GameObject.FindGameObjectWithTag("Enemy");
            if (enemyObject != null)
                enemy = enemyObject.transform;
        }

        if (enemy != null)
        {
            SpriteRenderer enemyRenderer = enemy.GetComponent<SpriteRenderer>();
            if (enemyRenderer != null && enemyRenderer.sprite != null)
                GhostAppearance.RegisterDefaultSourceSprite(enemyRenderer.sprite);
        }

        if (wallPrefab == null)
            wallPrefab = Resources.Load<GameObject>("Prefabs/WallCell");

        if (pelletPrefab == null)
            pelletPrefab = Resources.Load<GameObject>("Prefabs/Pellet");
    }

    void CenterMazeLayout()
    {
        if (wallsParent != null)
        {
            wallsParent.localPosition = Vector3.zero;
            wallsParent.localRotation = Quaternion.identity;
        }
    }

    void HideManualLevel()
    {
        if (wallsParent != null)
        {
            foreach (Transform child in wallsParent)
            {
                if (child.name == "Generated")
                    continue;

                child.gameObject.SetActive(false);
            }
        }

        foreach (Collectible collectible in FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            collectible.gameObject.SetActive(false);
    }

    void EnsureGeneratedRoot()
    {
        if (wallsParent == null)
        {
            GameObject walls = new GameObject("Walls");
            wallsParent = walls.transform;
            wallsParent.localPosition = Vector3.zero;
        }

        Transform existing = wallsParent.Find("Generated");
        if (existing != null)
        {
            generatedRoot = existing;
            generatedRoot.localPosition = Vector3.zero;
            return;
        }

        GameObject generated = new GameObject("Generated");
        generated.transform.SetParent(wallsParent, false);
        generated.transform.localPosition = Vector3.zero;
        generatedRoot = generated.transform;
    }

    void ClearGeneratedChildren()
    {
        if (generatedRoot == null)
            return;

        for (int i = generatedRoot.childCount - 1; i >= 0; i--)
            Destroy(generatedRoot.GetChild(i).gameObject);
    }

    Vector2 GetMazeOrigin(int gridWidth, int gridHeight)
    {
        return new Vector2(
            -gridWidth * cellSize * 0.5f + cellSize * 0.5f,
            -gridHeight * cellSize * 0.5f + cellSize * 0.5f);
    }

    static Vector2 GetMazeCenter(int gridWidth, int gridHeight, Vector2 origin, float cell)
    {
        return origin + new Vector2(
            (gridWidth - 1) * cell * 0.5f,
            (gridHeight - 1) * cell * 0.5f);
    }

    Vector2 GridToWorld(Vector2 origin, int gridX, int gridY)
    {
        return origin + new Vector2(gridX * cellSize, gridY * cellSize);
    }

    void SpawnWalls(MazeGenerator.MazeData maze, Vector2 origin)
    {
        for (int x = 0; x < maze.GridWidth; x++)
        {
            for (int y = 0; y < maze.GridHeight; y++)
            {
                if (!maze.IsWall[x, y])
                    continue;

                Vector3 position = GridToWorld(origin, x, y);
                GameObject wall = CreateWall(position);
                wall.transform.SetParent(generatedRoot, true);
            }
        }
    }

    GameObject CreateWall(Vector3 position)
    {
        GameObject wall;

        if (wallPrefab != null)
            wall = Instantiate(wallPrefab, position, Quaternion.identity);
        else
        {
            wall = new GameObject("WallCell");
            wall.transform.position = position;
            wall.layer = LayerMask.NameToLayer("Wall");
            wall.tag = "Wall";

            SpriteRenderer renderer = wall.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateSquareSprite();
            renderer.color = new Color(0f, 0f, 1f, 1f);

            BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;

            Rigidbody2D wallBody = wall.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;
        }

        if (wall.GetComponent<Rigidbody2D>() == null)
        {
            Rigidbody2D wallBody = wall.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;
        }

        wall.transform.localScale = Vector3.one * cellSize;
        return wall;
    }

    void CollectPathCells(MazeGenerator.MazeData maze)
    {
        for (int x = 0; x < maze.GridWidth; x++)
        {
            for (int y = 0; y < maze.GridHeight; y++)
            {
                if (maze.IsWall[x, y])
                    continue;

                Vector2Int cell = new Vector2Int(x, y);
                pathCells.Add(cell);
                pathCellSet.Add(cell);
            }
        }
    }

    Vector2Int FindSpawnCell(bool preferCorner, Vector2Int avoid = default)
    {
        List<Vector2Int> candidates = GetSpawnCandidates(avoid);
        if (candidates.Count == 0)
            candidates = new List<Vector2Int>(pathCells);

        SortSpawnCandidates(candidates, preferCorner, avoid);

        float spawnRadius = actorSpawnRadius;

        foreach (Vector2Int cell in candidates)
        {
            Vector2 worldPos = GridToWorld(mazeOrigin, cell.x, cell.y);
            if (IsSpawnClear(worldPos, spawnRadius))
                return cell;
        }

        foreach (Vector2Int cell in pathCells)
        {
            if (cell == avoid)
                continue;

            Vector2 worldPos = GridToWorld(mazeOrigin, cell.x, cell.y);
            if (IsSpawnClear(worldPos, spawnRadius))
                return cell;
        }

        return pathCells.Count > 0 ? pathCells[0] : Vector2Int.zero;
    }

    Vector2Int FindSpawnCellFarFrom(Vector2Int primaryEnemyCell, Vector2Int playerCell)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();

        foreach (Vector2Int cell in pathCells)
        {
            if (cell == playerCell || cell == primaryEnemyCell)
                continue;

            if (CountPathNeighbors(cell) < 2)
                continue;

            candidates.Add(cell);
        }

        if (candidates.Count == 0)
            return FindSpawnCell(preferCorner: false, avoid: playerCell);

        candidates.Sort((a, b) =>
        {
            float distFromPrimaryA = Vector2Int.Distance(a, primaryEnemyCell);
            float distFromPrimaryB = Vector2Int.Distance(b, primaryEnemyCell);
            int byPrimary = distFromPrimaryB.CompareTo(distFromPrimaryA);
            if (byPrimary != 0)
                return byPrimary;

            float distFromPlayerA = Vector2Int.Distance(a, playerCell);
            float distFromPlayerB = Vector2Int.Distance(b, playerCell);
            return distFromPlayerB.CompareTo(distFromPlayerA);
        });

        foreach (Vector2Int cell in candidates)
        {
            Vector2 worldPos = GridToWorld(mazeOrigin, cell.x, cell.y);
            if (IsSpawnClear(worldPos, actorSpawnRadius))
                return cell;
        }

        return FindSpawnCell(preferCorner: false, avoid: playerCell);
    }

    List<Vector2Int> GetSpawnCandidates(Vector2Int avoid)
    {
        List<Vector2Int> candidates = new List<Vector2Int>();

        foreach (Vector2Int cell in pathCells)
        {
            if (cell == avoid)
                continue;

            if (CountPathNeighbors(cell) < 2)
                continue;

            candidates.Add(cell);
        }

        return candidates;
    }

    int CountPathNeighbors(Vector2Int cell)
    {
        int count = 0;

        if (pathCellSet.Contains(new Vector2Int(cell.x + 1, cell.y)))
            count++;
        if (pathCellSet.Contains(new Vector2Int(cell.x - 1, cell.y)))
            count++;
        if (pathCellSet.Contains(new Vector2Int(cell.x, cell.y + 1)))
            count++;
        if (pathCellSet.Contains(new Vector2Int(cell.x, cell.y - 1)))
            count++;

        return count;
    }

    void SortSpawnCandidates(List<Vector2Int> candidates, bool preferCorner, Vector2Int avoid)
    {
        if (preferCorner)
        {
            GetPathBounds(out int minX, out int maxX, out int minY, out int maxY);

            candidates.Sort((a, b) =>
            {
                float scoreA = CornerScore(a, minX, minY, maxX, maxY);
                float scoreB = CornerScore(b, minX, minY, maxX, maxY);
                return scoreA.CompareTo(scoreB);
            });
        }
        else
        {
            candidates.Sort((a, b) =>
            {
                float distA = Vector2Int.Distance(a, avoid);
                float distB = Vector2Int.Distance(b, avoid);
                return distB.CompareTo(distA);
            });
        }
    }

    static float CornerScore(Vector2Int cell, int minX, int minY, int maxX, int maxY)
    {
        float distToMin = Vector2Int.Distance(cell, new Vector2Int(minX, minY));
        float distToMax = Vector2Int.Distance(cell, new Vector2Int(maxX, maxY));
        return Mathf.Min(distToMin, distToMax);
    }

    bool IsSpawnClear(Vector2 worldPos, float radius)
    {
        return Physics2D.OverlapCircle(worldPos, radius, wallLayerMask) == null;
    }

    void GetPathBounds(out int minX, out int maxX, out int minY, out int maxY)
    {
        minX = int.MaxValue;
        maxX = int.MinValue;
        minY = int.MaxValue;
        maxY = int.MinValue;

        foreach (Vector2Int cell in pathCells)
        {
            minX = Mathf.Min(minX, cell.x);
            maxX = Mathf.Max(maxX, cell.x);
            minY = Mathf.Min(minY, cell.y);
            maxY = Mathf.Max(maxY, cell.y);
        }
    }

    // Quatro power pellets, um próximo de cada canto do labirinto.
    List<Vector2Int> ChoosePowerPelletCells(Vector2Int playerCell)
    {
        GetPathBounds(out int minX, out int maxX, out int minY, out int maxY);

        Vector2Int[] corners =
        {
            new Vector2Int(minX, minY),
            new Vector2Int(maxX, minY),
            new Vector2Int(minX, maxY),
            new Vector2Int(maxX, maxY)
        };

        List<Vector2Int> chosen = new List<Vector2Int>();

        foreach (Vector2Int corner in corners)
        {
            Vector2Int best = default;
            int bestDist = int.MaxValue;
            bool found = false;

            foreach (Vector2Int cell in pathCells)
            {
                if (cell == playerCell || chosen.Contains(cell))
                    continue;

                if (Vector2Int.Distance(cell, playerCell) < 2f)
                    continue;

                int dist = Mathf.Abs(cell.x - corner.x) + Mathf.Abs(cell.y - corner.y);
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = cell;
                    found = true;
                }
            }

            if (found)
                chosen.Add(best);
        }

        return chosen;
    }

    void SpawnPowerPellets(List<Vector2Int> cells)
    {
        foreach (Vector2Int cell in cells)
        {
            Vector3 position = GridToWorld(mazeOrigin, cell.x, cell.y);
            GameObject pellet = CreatePellet(position);
            pellet.name = "PowerPellet";

            // Troca o Collectible comum pelo PowerPellet (imediato: o GameManager
            // conta os Collectibles ainda neste frame).
            Collectible plain = pellet.GetComponent<Collectible>();
            if (plain != null && !(plain is PowerPellet))
                DestroyImmediate(plain);

            pellet.AddComponent<PowerPellet>();

            SpriteRenderer renderer = pellet.GetComponent<SpriteRenderer>();
            if (renderer != null)
                renderer.color = new Color(1f, 0.96f, 0.45f, 1f);

            pellet.transform.localScale = Vector3.one * (0.55f * cellSize);
            pellet.transform.SetParent(generatedRoot, true);
        }
    }

    void SpawnGhostFleet()
    {
        bool isTutorial = gameObject.scene.name == "Fase1";
        int desired = LevelProgression.GhostCount(isTutorial);
        Vector2Int[] corners = GetScatterCorners();

        if (enemy != null)
        {
            EnemyMovement primary = enemy.GetComponent<EnemyMovement>();
            if (primary != null)
            {
                primary.personality = FleetPersonalities[0];
                primary.SetScatterCorner(corners[0]);
            }
        }

        for (int i = 1; i < desired; i++)
        {
            Transform ghost = SpawnSecondaryEnemy(enemy, FleetColors[i % FleetColors.Length]);
            if (ghost == null)
                continue;

            EnemyMovement movement = ghost.GetComponent<EnemyMovement>();
            if (movement != null)
            {
                movement.personality = FleetPersonalities[i % FleetPersonalities.Length];
                movement.SetScatterCorner(corners[i % corners.Length]);
            }
        }
    }

    // Cada fantasma recua para um canto diferente no modo scatter.
    Vector2Int[] GetScatterCorners()
    {
        GetPathBounds(out int minX, out int maxX, out int minY, out int maxY);

        return new[]
        {
            new Vector2Int(maxX, maxY),
            new Vector2Int(minX, minY),
            new Vector2Int(maxX, minY),
            new Vector2Int(minX, maxY)
        };
    }

    public Vector2 GetFruitSpawnWorld()
    {
        Vector2Int cell = MazeNavigation.GetNearestWalkable(MazeNavigation.WorldToGrid(mazeCenter));
        return MazeNavigation.GridToWorld(cell);
    }

    public float GetFruitScale()
    {
        return cellSize * 0.7f;
    }

    void SpawnPellets(MazeGenerator.MazeData maze, Vector2 origin, Vector2Int playerCell, Vector2Int enemyCell, List<Vector2Int> powerCells)
    {
        foreach (Vector2Int cell in pathCells)
        {
            if (cell == playerCell || cell == enemyCell)
                continue;

            if (powerCells.Contains(cell))
                continue;

            if (Vector2Int.Distance(cell, playerCell) < 1.5f)
                continue;

            if (Vector2Int.Distance(cell, enemyCell) < 1.5f)
                continue;

            if (Random.value > pelletDensity)
                continue;

            Vector3 position = GridToWorld(origin, cell.x, cell.y);
            GameObject pellet = CreatePellet(position);
            pellet.transform.SetParent(generatedRoot, true);
        }
    }

    GameObject CreatePellet(Vector3 position)
    {
        GameObject pellet;

        if (pelletPrefab != null)
            pellet = Instantiate(pelletPrefab, position, Quaternion.identity);
        else
        {
            pellet = new GameObject("Pellet");
            pellet.transform.position = position;

            SpriteRenderer renderer = pellet.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateCircleSprite();
            renderer.color = new Color(1f, 0.92f, 0.016f, 1f);

            CircleCollider2D collider = pellet.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            collider.radius = 0.5f;

            pellet.AddComponent<Collectible>();
        }

        pellet.transform.localScale = Vector3.one * (0.3f * cellSize);
        return pellet;
    }

    public Transform SpawnSecondaryEnemy(Transform template, Color ghostColor)
    {
        if (template == null || player == null)
            return null;

        Vector2Int playerCell = MazeNavigation.WorldToGrid(player.position);
        Transform primaryEnemy = enemy != null ? enemy : template;
        Vector2Int primaryEnemyCell = MazeNavigation.WorldToGrid(primaryEnemy.position);
        Vector2Int spawnCell = FindSpawnCellFarFrom(primaryEnemyCell, playerCell);

        GameObject clone = Instantiate(template.gameObject);
        clone.name = "Enemy (2)";
        clone.SetActive(true);

        Transform cloneTransform = clone.transform;
        ApplyActorMazeSetup(cloneTransform, isPlayer: false);
        ApplyGhostColor(cloneTransform, ghostColor);
        cloneTransform.position = GridToWorld(mazeOrigin, spawnCell.x, spawnCell.y);

        EnemyMovement enemyMovement = clone.GetComponent<EnemyMovement>();
        if (enemyMovement != null)
        {
            enemyMovement.SetHome(cloneTransform.position);
            enemyMovement.RefreshCombatSetup();
            enemyMovement.InvalidatePath();
        }

        return cloneTransform;
    }

    static void ApplyGhostColor(Transform actor, Color color)
    {
        SpriteRenderer renderer = actor.GetComponent<SpriteRenderer>();
        if (renderer == null)
            return;

        Sprite source = GhostAppearance.ResolveSourceSprite(renderer);
        GhostEyeLook look = actor.GetComponent<GhostEyeLook>();
        if (look == null)
            look = actor.gameObject.AddComponent<GhostEyeLook>();

        EnemyMovement movement = actor.GetComponent<EnemyMovement>();
        look.Bind(movement != null ? movement.player : null);
        look.Configure(renderer, source, color, recolorBody: true);
    }

    void PlaceActors(Vector2Int playerCell, Vector2Int enemyCell, Vector2 origin)
    {
        if (player != null)
        {
            ApplyActorMazeSetup(player, isPlayer: true);
            player.position = GridToWorld(origin, playerCell.x, playerCell.y);
            PlayerSpawnWorld = player.position;

            PlayerStealthVisual stealthVisual = player.GetComponent<PlayerStealthVisual>();
            if (stealthVisual != null)
                stealthVisual.RefreshBaseScale();
        }

        if (enemy != null)
        {
            ApplyActorMazeSetup(enemy, isPlayer: false);
            enemy.position = GridToWorld(origin, enemyCell.x, enemyCell.y);

            EnemyMovement enemyMovement = enemy.GetComponent<EnemyMovement>();
            if (enemyMovement != null)
            {
                enemyMovement.SetHome(enemy.position);
                enemyMovement.RefreshCombatSetup();
                enemyMovement.InvalidatePath();
            }
        }
    }

    void ApplyActorMazeSetup(Transform actor, bool isPlayer)
    {
        float spriteExtent = GetSpriteExtent(actor);
        float targetVisualSize = cellSize * actorVisualFill;
        float scale = targetVisualSize / Mathf.Max(spriteExtent, 0.01f);
        actor.localScale = new Vector3(scale, scale, 1f);

        int layer = LayerMask.NameToLayer(isPlayer ? "Player" : "Enemy");
        if (layer >= 0)
            actor.gameObject.layer = layer;

        float appliedScale = Mathf.Max(actor.lossyScale.x, 0.001f);
        ConfigureMovementCollider(actor, appliedScale);

        if (!isPlayer)
            ConfigureKillTrigger(actor, appliedScale);

        Rigidbody2D body = actor.GetComponent<Rigidbody2D>();
        if (body != null)
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    void ConfigureMovementCollider(Transform actor, float appliedScale)
    {
        float worldDiameter = cellSize * actorColliderFill;
        float radius = worldDiameter * 0.5f / appliedScale;

        foreach (BoxCollider2D box in actor.GetComponents<BoxCollider2D>())
        {
            if (!box.isTrigger)
                box.enabled = false;
        }

        CircleCollider2D movementCircle = null;
        foreach (CircleCollider2D circle in actor.GetComponents<CircleCollider2D>())
        {
            if (!circle.isTrigger)
            {
                movementCircle = circle;
                break;
            }
        }

        if (movementCircle == null)
            movementCircle = actor.gameObject.AddComponent<CircleCollider2D>();

        movementCircle.isTrigger = false;
        movementCircle.radius = radius;
    }

    void ConfigureKillTrigger(Transform actor, float appliedScale)
    {
        float worldRadius = cellSize * actorVisualFill * 0.5f;

        foreach (CircleCollider2D circle in actor.GetComponents<CircleCollider2D>())
        {
            if (!circle.isTrigger)
                continue;

            circle.radius = worldRadius / appliedScale;
            return;
        }
    }

    static float GetSpriteExtent(Transform actor)
    {
        SpriteRenderer renderer = actor.GetComponent<SpriteRenderer>();
        if (renderer != null && renderer.sprite != null)
        {
            Vector2 bounds = renderer.sprite.bounds.size;
            return Mathf.Max(bounds.x, bounds.y);
        }

        BoxCollider2D box = actor.GetComponent<BoxCollider2D>();
        if (box != null)
            return Mathf.Max(box.size.x, box.size.y);

        return 0.32f;
    }

    void RefreshGameManager()
    {
        if (GameManager.instance == null)
            return;

        GameManager.instance.RefreshCollectibleCount();
    }

    void FitCamera(int gridWidth, int gridHeight, Vector2 center)
    {
        Camera cam = Camera.main;
        if (cam == null || !cam.orthographic)
            return;

        float mazeHeight = gridHeight * cellSize;
        float mazeWidth = gridWidth * cellSize;
        float aspect = cam.aspect > 0f ? cam.aspect : 16f / 9f;

        float sizeForHeight = mazeHeight * 0.5f + cameraPadding;
        float sizeForWidth = mazeWidth / (2f * aspect) + cameraPadding;
        cam.orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth);
        cam.transform.position = new Vector3(center.x, center.y, -10f);
    }

    static Sprite CreateSquareSprite()
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    static Sprite CreateCircleSprite()
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float radius = size * 0.45f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), center);
                texture.SetPixel(x, y, dist <= radius ? Color.white : Color.clear);
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }
}
