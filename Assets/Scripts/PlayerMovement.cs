using UnityEngine;

public class PlayerMovement : MonoBehaviour
{
    public float speed = 5f;

    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float wallCheckSkin = 0.02f;
    [SerializeField] [Range(0.75f, 1f)] private float wallCheckRadiusScale = 0.88f;

    private Vector2 direction = Vector2.zero;
    private Rigidbody2D rb;
    private CircleCollider2D movementCircle;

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
            direction = Vector2.up;

        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            direction = Vector2.down;

        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            direction = Vector2.left;

        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            direction = Vector2.right;

        RotatePlayer();
    }

    void FixedUpdate()
    {
        if (direction == Vector2.zero)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        if (IsBlocked(direction))
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        rb.linearVelocity = direction * speed;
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
        if (direction == Vector2.right)
            transform.rotation = Quaternion.Euler(0, 0, 0);

        else if (direction == Vector2.left)
            transform.rotation = Quaternion.Euler(0, 0, 180);

        else if (direction == Vector2.up)
            transform.rotation = Quaternion.Euler(0, 0, 90);

        else if (direction == Vector2.down)
            transform.rotation = Quaternion.Euler(0, 0, -90);
    }
}
