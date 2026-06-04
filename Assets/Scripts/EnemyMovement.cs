using System.Collections.Generic;
using UnityEngine;

public enum GhostPersonality
{
    Direct,  // mira a célula do jogador (Blinky)
    Ambush,  // mira 4 células à frente do jogador (Pinky)
    Wander   // mira a vizinhança do jogador com desvio aleatório (Clyde-ish)
}

public enum GhostState
{
    Chase,
    Scatter,
    Frightened,
    Eaten
}

public class EnemyMovement : MonoBehaviour
{
    static readonly Color FrightenedBlue = new Color(0.15f, 0.25f, 0.95f, 1f);
    static readonly Color FrightenedFlash = new Color(0.92f, 0.92f, 1f, 1f);

    public Transform player;
    public float speed = 2f;
    public GhostPersonality personality = GhostPersonality.Direct;

    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float killDetectionDelay = 2f;
    [SerializeField] private float pathRecalcInterval = 0.25f;
    [SerializeField] private float waypointReachThreshold = 0.4f;

    public GhostState State { get; private set; } = GhostState.Scatter;

    private Rigidbody2D rb;
    private CircleCollider2D movementCircle;
    private BoxCollider2D physicsBox;
    private CircleCollider2D killTrigger;
    private Collider2D playerCollider;
    private GhostEyeLook eyeLook;
    private Vector2 currentDirection;
    private bool hasKilled;
    private float killEnableTime;
    private bool frightenedFlashOn;

    private Vector2 homePosition;
    private bool hasHomePosition;
    private Vector2Int scatterCorner;
    private bool hasScatterCorner;

    private readonly List<Vector2Int> currentPath = new List<Vector2Int>();
    private int pathIndex;
    private float nextPathRecalcTime;
    private Vector2Int lastPlayerCell = new Vector2Int(int.MinValue, int.MinValue);
    private Vector2Int currentTargetCell = new Vector2Int(int.MinValue, int.MinValue);
    private GhostState lastPathState = GhostState.Scatter;
    private static bool enemyWallCollisionIgnored;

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
        eyeLook = GetComponent<GhostEyeLook>();

        if (!hasHomePosition)
            SetHome(transform.position);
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
        currentTargetCell = new Vector2Int(int.MinValue, int.MinValue);
    }

    public void SetHome(Vector2 worldPosition)
    {
        homePosition = worldPosition;
        hasHomePosition = true;
    }

    public void SetScatterCorner(Vector2Int corner)
    {
        scatterCorner = corner;
        hasScatterCorner = true;
    }

    public void ResetForRespawn()
    {
        if (hasHomePosition)
            transform.position = homePosition;

        hasKilled = false;
        killEnableTime = Time.time + killDetectionDelay;
        currentDirection = Vector2.zero;
        State = GhostState.Scatter;

        if (eyeLook != null)
            eyeLook.SetNormalLook();

        if (rb != null)
        {
            rb.position = transform.position;
            rb.linearVelocity = Vector2.zero;
        }

        InvalidatePath();
    }

    // Chamado pelo GameManager quando um power pellet é comido (mesmo se já assustado).
    public void OnPowerModeStarted()
    {
        if (State == GhostState.Eaten)
            return;

        State = GhostState.Frightened;
        frightenedFlashOn = false;

        if (eyeLook != null)
            eyeLook.SetLookOverride(FrightenedBlue, recolor: true, hide: false);

        // Tell clássico: fantasmas invertem a direção quando o poder ativa.
        currentDirection = -currentDirection;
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

        return Time.time >= killEnableTime;
    }

    void FixedUpdate()
    {
        if (!GameManager.IsGameplayActive || player == null || !MazeNavigation.IsReady)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        UpdateState();

        Vector2 playerPos = player.position;
        UpdatePath(playerPos);

        Vector2 chosen = GetPathDirection();
        if (chosen == Vector2.zero)
            chosen = GetGridFallbackDirection();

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
            rb.linearVelocity = chosen * GetCurrentSpeed(playerPos);
        }

        if (IsTouchingPlayer())
            ResolvePlayerContact();
    }

    void UpdateState()
    {
        if (State == GhostState.Eaten)
        {
            if (Vector2.Distance(rb.position, homePosition) <= GetWaypointReachThreshold())
                Revive();
            return;
        }

        if (PowerMode.IsActive)
        {
            if (State != GhostState.Frightened)
                OnPowerModeStarted();
            else
                UpdateFrightenedFlash();
            return;
        }

        GhostState globalState = GhostMode.IsChase ? GhostState.Chase : GhostState.Scatter;
        if (State != globalState)
        {
            bool leavingFrightened = State == GhostState.Frightened;
            State = globalState;
            InvalidatePath();

            if (leavingFrightened && eyeLook != null)
                eyeLook.SetNormalLook();
        }
    }

    void UpdateFrightenedFlash()
    {
        if (!PowerMode.IsEnding)
            return;

        bool flashOn = Mathf.FloorToInt(PowerMode.RemainingSeconds * 4f) % 2 == 0;
        if (flashOn == frightenedFlashOn)
            return;

        frightenedFlashOn = flashOn;

        if (eyeLook != null)
            eyeLook.SetLookOverride(flashOn ? FrightenedFlash : FrightenedBlue, recolor: true, hide: false);
    }

    void Revive()
    {
        State = GhostMode.IsChase ? GhostState.Chase : GhostState.Scatter;
        killEnableTime = Time.time + 0.5f;

        if (eyeLook != null)
            eyeLook.SetNormalLook();

        InvalidatePath();
    }

    void BecomeEaten()
    {
        if (State == GhostState.Eaten)
            return;

        State = GhostState.Eaten;

        if (GameManager.instance != null)
            GameManager.instance.OnGhostEaten(this);

        if (eyeLook != null)
            eyeLook.SetLookOverride(Color.white, recolor: false, hide: true);

        InvalidatePath();
    }

    void ResolvePlayerContact()
    {
        if (State == GhostState.Eaten)
            return;

        if (State == GhostState.Frightened)
        {
            BecomeEaten();
            return;
        }

        if (CanDetectKill())
            TryKillPlayer();
    }

    void UpdatePath(Vector2 playerPos)
    {
        Vector2Int playerCell = MazeNavigation.WorldToGrid(playerPos);

        bool shouldRecalc = currentPath.Count == 0
            || Time.time >= nextPathRecalcTime
            || lastPathState != State;

        if ((State == GhostState.Chase || State == GhostState.Frightened) && playerCell != lastPlayerCell)
            shouldRecalc = true;

        if (!shouldRecalc)
            return;

        Vector2Int enemyCell = MazeNavigation.GetNearestWalkable(MazeNavigation.WorldToGrid(rb.position));
        playerCell = MazeNavigation.GetNearestWalkable(playerCell);
        Vector2Int targetCell = MazeNavigation.GetNearestWalkable(
            MazeNavigation.ClampToGrid(ComputeTargetCell(enemyCell, playerCell)));

        currentPath.Clear();
        currentPath.AddRange(MazeNavigation.FindPath(enemyCell, targetCell));
        pathIndex = GetNextWaypointIndex();
        lastPlayerCell = playerCell;
        currentTargetCell = targetCell;
        lastPathState = State;
        nextPathRecalcTime = Time.time + pathRecalcInterval;
    }

    Vector2Int ComputeTargetCell(Vector2Int enemyCell, Vector2Int playerCell)
    {
        switch (State)
        {
            case GhostState.Eaten:
                return MazeNavigation.WorldToGrid(homePosition);

            case GhostState.Scatter:
                return GetScatterCorner();

            case GhostState.Frightened:
            {
                // Foge: projeta o vetor (fantasma - jogador) para longe, com desvio.
                Vector2Int away = enemyCell - playerCell;
                Vector2Int fleeTarget = enemyCell + away * 2 + new Vector2Int(
                    Random.Range(-2, 3),
                    Random.Range(-2, 3));
                return fleeTarget;
            }

            default:
                return GetChaseTarget(playerCell);
        }
    }

    Vector2Int GetChaseTarget(Vector2Int playerCell)
    {
        switch (personality)
        {
            case GhostPersonality.Ambush:
            {
                Vector2 facing = GetPlayerFacing();
                return playerCell + new Vector2Int(
                    Mathf.RoundToInt(facing.x) * 4,
                    Mathf.RoundToInt(facing.y) * 4);
            }

            case GhostPersonality.Wander:
                return playerCell + new Vector2Int(Random.Range(-3, 4), Random.Range(-3, 4));

            default:
                return playerCell;
        }
    }

    Vector2 GetPlayerFacing()
    {
        if (player == null)
            return Vector2.zero;

        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        return movement != null ? movement.CurrentDirection : Vector2.zero;
    }

    Vector2Int GetScatterCorner()
    {
        if (hasScatterCorner)
            return scatterCorner;

        // Fallback: canto derivado do id da instância (cada fantasma tende a um
        // canto diferente). Valores grandes são clampados à grade no UpdatePath.
        const int far = 1000;
        switch (Mathf.Abs(GetInstanceID()) % 4)
        {
            case 0: return new Vector2Int(0, 0);
            case 1: return new Vector2Int(far, 0);
            case 2: return new Vector2Int(0, far);
            default: return new Vector2Int(far, far);
        }
    }

    float GetCurrentSpeed(Vector2 playerPos)
    {
        float baseSpeed = speed * LevelProgression.GhostSpeedMultiplier;

        switch (State)
        {
            case GhostState.Frightened:
                return baseSpeed * LevelProgression.FrightenedSpeedMultiplier;

            case GhostState.Eaten:
                return baseSpeed * LevelProgression.EatenSpeedMultiplier;

            case GhostState.Chase:
                return HasLineOfSightToPlayer(playerPos) ? baseSpeed * 1.15f : baseSpeed;

            default:
                return baseSpeed * 0.9f;
        }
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

    Vector2 GetPathDirection()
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

        return ToCardinalDirection(GetTargetWorld() - (Vector2)rb.position);
    }

    Vector2 GetTargetWorld()
    {
        if (currentTargetCell.x == int.MinValue)
            return player != null ? (Vector2)player.position : rb.position;

        return MazeNavigation.GridToWorld(currentTargetCell);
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

    Vector2 GetGridFallbackDirection()
    {
        Vector2Int from = MazeNavigation.GetNearestWalkable(MazeNavigation.WorldToGrid(rb.position));
        Vector2Int goal = MazeNavigation.GetNearestWalkable(currentTargetCell.x == int.MinValue
            ? MazeNavigation.WorldToGrid(player.position)
            : currentTargetCell);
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
        HandleTriggerContact(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        HandleTriggerContact(other);
    }

    void HandleTriggerContact(Collider2D other)
    {
        if (!other.CompareTag("Player") || !GameManager.IsGameplayActive)
            return;

        ResolvePlayerContact();
    }
}
