using System.Collections.Generic;
using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    public Transform player;
    public float speed = 2f;

    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float killDetectionDelay = 2f;
    [SerializeField] private float pathRecalcInterval = 0.25f;
    [SerializeField] private float waypointReachThreshold = 0.4f;

    private Rigidbody2D rb;
    private CircleCollider2D movementCircle;
    private BoxCollider2D physicsBox;
    private CircleCollider2D killTrigger;
    private Collider2D playerCollider;
    private Vector2 currentDirection;
    private bool hasKilled;
    private float killEnableTime;

    private readonly List<Vector2Int> currentPath = new List<Vector2Int>();
    private int pathIndex;
    private float nextPathRecalcTime;
    private Vector2Int lastPlayerCell = new Vector2Int(int.MinValue, int.MinValue);
    private static bool enemyWallCollisionIgnored;
    private Vector2 homePosition;
    private bool hasHomePosition;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        EnsureEnemyIgnoresWallCollision();
        CacheCombatColliders();
        RefreshCombatSetup();

        killEnableTime = Time.time + killDetectionDelay;
        nextPathRecalcTime = 0f;

        if (rb != null)
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        GhostEyeLook.EnsureOnEnemy(gameObject, player);
    }

    public void RefreshCombatSetup()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }

        if (wallLayer.value == 0)
            wallLayer = LayerMask.GetMask("Wall");

        CacheCombatColliders();
        CachePlayerCollider();
        SetupPhysicsIgnore();
    }

    public void InvalidatePath()
    {
        currentPath.Clear();
        pathIndex = 0;
        nextPathRecalcTime = 0f;
        lastPlayerCell = new Vector2Int(int.MinValue, int.MinValue);
    }

    public void SetHome(Vector2 worldPosition)
    {
        homePosition = worldPosition;
        hasHomePosition = true;
    }

    public void ResetForRespawn()
    {
        if (hasHomePosition)
            transform.position = homePosition;

        hasKilled = false;
        killEnableTime = Time.time + killDetectionDelay;
        currentDirection = Vector2.zero;

        if (rb != null)
        {
            rb.position = transform.position;
            rb.linearVelocity = Vector2.zero;
        }

        InvalidatePath();
    }

    void CacheCombatColliders()
    {
        movementCircle = null;
        killTrigger = null;
        physicsBox = null;

        foreach (CircleCollider2D circle in GetComponents<CircleCollider2D>())
        {
            if (circle.isTrigger)
                killTrigger = circle;
            else
                movementCircle = circle;
        }

        if (movementCircle == null)
        {
            foreach (BoxCollider2D box in GetComponents<BoxCollider2D>())
            {
                if (!box.isTrigger)
                {
                    physicsBox = box;
                    break;
                }
            }
        }
    }

    void CachePlayerCollider()
    {
        playerCollider = null;

        if (player == null)
            return;

        foreach (Collider2D col in player.GetComponents<Collider2D>())
        {
            if (col.isTrigger || !col.enabled)
                continue;

            playerCollider = col;
            return;
        }
    }

    void SetupPhysicsIgnore()
    {
        if (player == null)
            return;

        Collider2D enemyBody = movementCircle != null ? movementCircle : physicsBox;
        if (enemyBody == null)
            return;

        foreach (Collider2D playerCol in player.GetComponents<Collider2D>())
        {
            if (!playerCol.isTrigger && playerCol.enabled)
                Physics2D.IgnoreCollision(enemyBody, playerCol, true);
        }
    }

    bool CanDetectKill()
    {
        if (!GameManager.IsGameplayActive)
            return false;

        if (PlayerStealthMode.IsActive)
            return false;

        return Time.time >= killEnableTime;
    }

    void FixedUpdate()
    {
        if (!GameManager.IsGameplayActive || player == null || !MazeNavigation.IsReady)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 playerPos = player.position;
        UpdatePath(playerPos);

        Vector2 chosen = GetPathDirection(playerPos);
        if (chosen == Vector2.zero)
            chosen = GetGridFallbackDirection(playerPos);

        if (chosen != Vector2.zero && !CanMoveOnGrid(chosen))
            chosen = Vector2.zero;

        if (chosen == Vector2.zero)
        {
            rb.linearVelocity = Vector2.zero;
        }
        else
        {
            currentDirection = chosen;
            AlignToCorridorCenter();
            float chaseSpeed = HasLineOfSightToPlayer(playerPos) ? speed * 1.15f : speed;
            rb.linearVelocity = chosen * chaseSpeed;
        }

        if (CanDetectKill() && IsTouchingPlayer())
            TryKillPlayer();
    }

    void UpdatePath(Vector2 playerPos)
    {
        Vector2Int playerCell = MazeNavigation.WorldToGrid(playerPos);
        bool shouldRecalc = currentPath.Count == 0
            || Time.time >= nextPathRecalcTime
            || playerCell != lastPlayerCell;

        if (!shouldRecalc)
            return;

        Vector2Int enemyCell = MazeNavigation.WorldToGrid(rb.position);
        enemyCell = MazeNavigation.GetNearestWalkable(enemyCell);
        playerCell = MazeNavigation.GetNearestWalkable(playerCell);

        currentPath.Clear();
        currentPath.AddRange(MazeNavigation.FindPath(enemyCell, playerCell));
        pathIndex = GetNextWaypointIndex();
        lastPlayerCell = playerCell;
        nextPathRecalcTime = Time.time + pathRecalcInterval;
    }

    float GetWaypointReachThreshold()
    {
        if (MazeNavigation.CellSize > 0f)
            return MazeNavigation.CellSize * 0.35f;

        return waypointReachThreshold;
    }

    int GetNextWaypointIndex()
    {
        if (currentPath.Count <= 1)
            return 0;

        float reachThreshold = GetWaypointReachThreshold();

        for (int i = 1; i < currentPath.Count; i++)
        {
            Vector2 waypointWorld = MazeNavigation.GridToWorld(currentPath[i]);
            if (Vector2.Distance(rb.position, waypointWorld) > reachThreshold)
                return i;
        }

        return currentPath.Count - 1;
    }

    Vector2 GetPathDirection(Vector2 playerPos)
    {
        if (currentPath.Count == 0)
            return Vector2.zero;

        float reachThreshold = GetWaypointReachThreshold();

        if (pathIndex < currentPath.Count)
        {
            Vector2 waypointWorld = MazeNavigation.GridToWorld(currentPath[pathIndex]);
            if (Vector2.Distance(rb.position, waypointWorld) <= reachThreshold)
                pathIndex = Mathf.Min(pathIndex + 1, currentPath.Count - 1);
        }

        if (pathIndex >= currentPath.Count)
            return Vector2.zero;

        Vector2 target = MazeNavigation.GridToWorld(currentPath[pathIndex]);
        Vector2 dir = ToCardinalDirection(target - (Vector2)rb.position);

        if (dir != Vector2.zero)
            return dir;

        if (pathIndex + 1 < currentPath.Count)
        {
            pathIndex++;
            target = MazeNavigation.GridToWorld(currentPath[pathIndex]);
            return ToCardinalDirection(target - (Vector2)rb.position);
        }

        return ToCardinalDirection(playerPos - (Vector2)rb.position);
    }

    static void EnsureEnemyIgnoresWallCollision()
    {
        if (enemyWallCollisionIgnored)
            return;

        int enemyLayer = LayerMask.NameToLayer("Enemy");
        int wallLayerIndex = LayerMask.NameToLayer("Wall");
        if (enemyLayer >= 0 && wallLayerIndex >= 0)
            Physics2D.IgnoreLayerCollision(enemyLayer, wallLayerIndex, true);

        enemyWallCollisionIgnored = true;
    }

    void AlignToCorridorCenter()
    {
        if (currentDirection == Vector2.zero || !MazeNavigation.IsReady)
            return;

        Vector2Int cell = MazeNavigation.GetNearestWalkable(MazeNavigation.WorldToGrid(rb.position));
        Vector2 center = MazeNavigation.GridToWorld(cell);
        Vector2 pos = rb.position;
        float snapStep = speed * 3f * Time.fixedDeltaTime;

        if (Mathf.Abs(currentDirection.x) > 0.5f)
            pos.y = Mathf.MoveTowards(pos.y, center.y, snapStep);
        else
            pos.x = Mathf.MoveTowards(pos.x, center.x, snapStep);

        rb.position = pos;
    }

    bool CanMoveOnGrid(Vector2 dir)
    {
        return MazeNavigation.CanStepFromWorld(rb.position, dir);
    }

    Vector2 GetGridFallbackDirection(Vector2 playerPos)
    {
        Vector2Int from = MazeNavigation.GetNearestWalkable(MazeNavigation.WorldToGrid(rb.position));
        Vector2Int goal = MazeNavigation.GetNearestWalkable(MazeNavigation.WorldToGrid(playerPos));
        return MazeNavigation.GetGridFallbackDirection(from, goal);
    }

    static Vector2 ToCardinalDirection(Vector2 delta)
    {
        if (delta.sqrMagnitude < 0.0001f)
            return Vector2.zero;

        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            return delta.x > 0f ? Vector2.right : Vector2.left;

        return delta.y > 0f ? Vector2.up : Vector2.down;
    }

    bool IsTouchingPlayer()
    {
        if (player == null)
            return false;

        if (playerCollider == null)
            CachePlayerCollider();

        float killRadius = GetKillRadius();
        float playerRadius = GetPlayerRadius();
        float touchDistance = killRadius + playerRadius;

        if (Vector2.Distance(transform.position, player.position) <= touchDistance)
            return true;

        if (playerCollider == null || killTrigger == null)
            return false;

        ColliderDistance2D dist = killTrigger.Distance(playerCollider);
        return dist.isOverlapped;
    }

    float GetKillRadius()
    {
        if (killTrigger != null)
            return killTrigger.radius * transform.lossyScale.x;

        return GetMovementRadius();
    }

    float GetPlayerRadius()
    {
        if (playerCollider is CircleCollider2D circle)
            return circle.radius * player.lossyScale.x;

        if (playerCollider is BoxCollider2D box)
        {
            Vector2 scaled = Vector2.Scale(box.size, player.lossyScale);
            return Mathf.Min(scaled.x, scaled.y) * 0.5f;
        }

        return 0.35f;
    }

    bool HasLineOfSightToPlayer(Vector2 playerPos)
    {
        RaycastHit2D hit = Physics2D.Linecast(rb.position, playerPos, wallLayer);
        return hit.collider == null;
    }

    float GetMovementRadius()
    {
        if (movementCircle != null)
            return movementCircle.radius * transform.lossyScale.x;

        if (physicsBox != null)
        {
            Vector2 scaledSize = Vector2.Scale(physicsBox.size, transform.lossyScale);
            return Mathf.Min(scaledSize.x, scaledSize.y) * 0.5f;
        }

        return 0f;
    }

    void TryKillPlayer()
    {
        if (hasKilled)
            return;

        if (GameManager.instance == null)
            return;

        hasKilled = true;
        GameManager.instance.OnPlayerCaught();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryKillPlayer(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryKillPlayer(other);
    }

    void TryKillPlayer(Collider2D other)
    {
        if (!other.CompareTag("Player") || !CanDetectKill())
            return;

        TryKillPlayer();
    }
}
