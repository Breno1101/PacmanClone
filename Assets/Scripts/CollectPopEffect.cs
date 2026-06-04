using UnityEngine;

// Pop rápido ao comer bolinha: círculo que expande e some.
public class CollectPopEffect : MonoBehaviour
{
    const float Lifetime = 0.22f;

    static Sprite circleSprite;

    SpriteRenderer body;
    float spawnTime;
    float startScale;
    float endScale;
    Color baseColor;

    public static void Spawn(Vector3 position, Color color, float scale)
    {
        GameObject popObject = new GameObject("CollectPop");
        popObject.transform.position = position;

        CollectPopEffect pop = popObject.AddComponent<CollectPopEffect>();
        pop.baseColor = color;
        pop.startScale = scale * 0.6f;
        pop.endScale = scale * 1.6f;
    }

    void Awake()
    {
        spawnTime = Time.time;
        body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = GetCircleSprite();
        body.sortingOrder = 30;
    }

    void Start()
    {
        body.color = baseColor;
        transform.localScale = Vector3.one * startScale;
    }

    void Update()
    {
        float t = Mathf.Clamp01((Time.time - spawnTime) / Lifetime);

        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);
        body.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - t);
    }

    static Sprite GetCircleSprite()
    {
        if (circleSprite != null)
            return circleSprite;

        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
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
        circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
        return circleSprite;
    }
}
