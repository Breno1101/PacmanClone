using UnityEngine;

[DisallowMultipleComponent]
public class GhostEyeLook : MonoBehaviour
{
    [SerializeField] private int maxPupilShift = 2;

    SpriteRenderer spriteRenderer;
    Transform player;
    Sprite sourceSprite;
    Color bodyColor = Color.white;
    bool recolorBody;
    bool hideBody;
    Color normalBodyColor = Color.white;
    bool normalRecolorBody;
    Vector2Int lastOffset = new Vector2Int(int.MinValue, int.MinValue);
    bool configured;

    public static void EnsureOnEnemy(GameObject enemy, Transform playerTransform)
    {
        if (enemy == null)
            return;

        GhostEyeLook look = enemy.GetComponent<GhostEyeLook>();
        if (look == null)
            look = enemy.AddComponent<GhostEyeLook>();

        look.Bind(playerTransform);

        SpriteRenderer renderer = enemy.GetComponent<SpriteRenderer>();
        if (renderer == null)
            return;

        if (look.configured)
        {
            look.Bind(playerTransform);
            return;
        }

        Sprite source = GhostAppearance.ResolveSourceSprite(renderer);
        look.Configure(renderer, source, Color.white, recolorBody: false);
    }

    public Sprite GetSourceSprite()
    {
        return sourceSprite;
    }

    public void Configure(SpriteRenderer renderer, Sprite source, Color tint, bool recolorBody)
    {
        spriteRenderer = renderer;
        sourceSprite = source;
        bodyColor = tint;
        this.recolorBody = recolorBody;
        normalBodyColor = tint;
        normalRecolorBody = recolorBody;
        hideBody = false;
        configured = source != null && renderer != null;
        lastOffset = new Vector2Int(int.MinValue, int.MinValue);
        RefreshLook();
    }

    // Sobrescreve o visual mantendo o look normal guardado (frightened/eaten).
    public void SetLookOverride(Color tint, bool recolor, bool hide)
    {
        bodyColor = tint;
        recolorBody = recolor;
        hideBody = hide;
        RefreshLook();
    }

    public void SetNormalLook()
    {
        bodyColor = normalBodyColor;
        recolorBody = normalRecolorBody;
        hideBody = false;
        RefreshLook();
    }

    public void Bind(Transform playerTransform)
    {
        player = playerTransform;
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
                player = playerObject.transform;
        }
    }

    void LateUpdate()
    {
        if (!configured || spriteRenderer == null || sourceSprite == null)
            return;

        if (player == null)
            Bind(null);

        Vector2Int offset = ComputePupilOffset();
        if (offset == lastOffset)
            return;

        lastOffset = offset;
        GhostAppearance.ApplyPupilLook(spriteRenderer, sourceSprite, bodyColor, offset, recolorBody, hideBody);
    }

    public void RefreshLook()
    {
        if (!configured || spriteRenderer == null || sourceSprite == null)
            return;

        lastOffset = new Vector2Int(int.MinValue, int.MinValue);
        LateUpdate();
    }

    Vector2Int ComputePupilOffset()
    {
        if (player == null)
            return Vector2Int.zero;

        Vector2 direction = player.position - transform.position;
        if (direction.sqrMagnitude < 0.0001f)
            return Vector2Int.zero;

        direction.Normalize();

        int shift = Mathf.Max(1, maxPupilShift);
        float facingSign = transform.lossyScale.x < 0f ? -1f : 1f;
        int offsetX = Mathf.Clamp(Mathf.RoundToInt(direction.x * shift * facingSign), -shift, shift);
        int offsetY = Mathf.Clamp(Mathf.RoundToInt(direction.y * shift), -shift, shift);
        return new Vector2Int(offsetX, offsetY);
    }
}
