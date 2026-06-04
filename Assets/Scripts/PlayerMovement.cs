using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;

    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float wallCheckSkin = 0.02f;
    [SerializeField] [Range(0.75f, 1f)] private float wallCheckRadiusScale = 0.88f;
    [Tooltip("Distância máxima do centro do corredor (em células) para permitir curva com snap.")]
    [SerializeField] [Range(0.1f, 0.45f)] private float corneringTolerance = 0.3f;

    private Vector2 currentDirection = Vector2.zero;
    private Vector2 desiredDirection = Vector2.zero;
    private Rigidbody2D rb;
    private CircleCollider2D movementCircle;

    // Direção atual de movimento (usada pelos fantasmas de emboscada).
    public Vector2 CurrentDirection => currentDirection;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        movementCircle = GetMovementCircle();

        if (GetComponent<PlayerStealthVisual>() == null)
            gameObject.AddComponent<PlayerStealthVisual>();

        if (wallLayer.value == 0)
            wallLayer = LayerMask.GetMask("Wall");

        if (rb != null)
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            desiredDirection = Vector2.up;

        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            desiredDirection = Vector2.down;

        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            desiredDirection = Vector2.left;

        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            desiredDirection = Vector2.right;
    }

    void FixedUpdate()
    {
        if (!GameManager.IsGameplayActive)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        TryApplyDesiredDirection();

        if (currentDirection == Vector2.zero || IsBlocked(currentDirection))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        AlignToCorridorCenter();
        rb.linearVelocity = currentDirection * speed;
    }

    public void ResetForRespawn()
    {
        currentDirection = Vector2.zero;
        desiredDirection = Vector2.zero;
        transform.rotation = Quaternion.identity;

        if (rb != null)
            rb.linearVelocity = Vector2.zero;
    }

    // Input buffering: a direção desejada fica guardada e é aplicada no primeiro
    // instante em que a curva se torna possível. Enquanto isso o jogador segue
    // na direção atual (nunca para "grudado" na parede por ter pedido cedo demais).
    void TryApplyDesiredDirection()
    {
        if (desiredDirection == Vector2.zero || desiredDirection == currentDirection)
            return;

        if (!IsBlocked(desiredDirection) || TryCorneringTurn(desiredDirection))
        {
            currentDirection = desiredDirection;
            RotatePlayer();
        }
    }

    // Cornering assist: perto do centro da célula, se a grade permite o passo,
    // encosta o eixo perpendicular no centro do corredor e libera a curva —
    // mesmo que o CircleCast físico ainda esbarre na quina.
    bool TryCorneringTurn(Vector2 dir)
    {
        if (!MazeNavigation.IsReady)
            return false;

        Vector2Int cell = MazeNavigation.WorldToGrid(rb.position);
        if (!MazeNavigation.IsWalkable(cell))
            return false;

        Vector2 center = MazeNavigation.GridToWorld(cell);
        float tolerance = MazeNavigation.CellSize * corneringTolerance;
        bool horizontalTurn = Mathf.Abs(dir.x) > 0.5f;

        float perpendicularOffset = horizontalTurn
            ? Mathf.Abs(rb.position.y - center.y)
            : Mathf.Abs(rb.position.x - center.x);

        if (perpendicularOffset > tolerance)
            return false;

        if (!MazeNavigation.CanStepFromWorld(center, dir))
            return false;

        rb.position = horizontalTurn
            ? new Vector2(rb.position.x, center.y)
            : new Vector2(center.x, rb.position.y);

        return true;
    }

    // Mantém o eixo perpendicular convergindo para o centro do corredor enquanto anda,
    // para que a próxima curva já encontre o jogador alinhado.
    void AlignToCorridorCenter()
    {
        if (!MazeNavigation.IsReady)
            return;

        Vector2Int cell = MazeNavigation.WorldToGrid(rb.position);
        if (!MazeNavigation.IsWalkable(cell))
            return;

        Vector2 center = MazeNavigation.GridToWorld(cell);
        Vector2 pos = rb.position;
        float snapStep = speed * 2f * Time.fixedDeltaTime;

        if (Mathf.Abs(currentDirection.x) > 0.5f)
            pos.y = Mathf.MoveTowards(pos.y, center.y, snapStep);
        else
            pos.x = Mathf.MoveTowards(pos.x, center.x, snapStep);

        rb.position = pos;
    }

    CircleCollider2D GetMovementCircle()
    {
        foreach (CircleCollider2D circle in GetComponents<CircleCollider2D>())
        {
            if (!circle.isTrigger)
                return circle;
        }

        return null;
    }

    bool IsBlocked(Vector2 dir)
    {
        if (movementCircle == null)
            return false;

        Vector2 origin = rb.position + movementCircle.offset;
        float distance = speed * Time.fixedDeltaTime + wallCheckSkin;
        float radius = movementCircle.radius * transform.lossyScale.x * wallCheckRadiusScale;

        return Physics2D.CircleCast(origin, radius, dir, distance, wallLayer);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    void TryCollect(Collider2D other)
    {
        Collectible collectible = other.GetComponent<Collectible>();
        if (collectible != null)
        {
            Collider2D collector = GetMovementCircle();
            collectible.TryCollect(collector != null ? collector : GetComponent<Collider2D>());
        }
    }

    void RotatePlayer()
    {
        if (currentDirection == Vector2.right)
            transform.rotation = Quaternion.Euler(0, 0, 0);

        else if (currentDirection == Vector2.left)
            transform.rotation = Quaternion.Euler(0, 0, 180);

        else if (currentDirection == Vector2.up)
            transform.rotation = Quaternion.Euler(0, 0, 90);

        else if (currentDirection == Vector2.down)
            transform.rotation = Quaternion.Euler(0, 0, -90);
    }
}
