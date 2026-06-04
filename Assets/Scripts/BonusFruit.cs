using UnityEngine;

// Fruta bônus: aparece no centro do labirinto em 30% e 70% das bolinhas
// comidas, some após alguns segundos (piscando no fim). Não conta para a
// condição de vitória — só pontos.
public class BonusFruit : MonoBehaviour
{
    const float Lifetime = 10f;
    const float BlinkWindow = 3f;

    SpriteRenderer body;
    float spawnTime;
    bool collected;

    public static BonusFruit Spawn(Vector2 worldPosition, float scale)
    {
        GameObject fruitObject = new GameObject("BonusFruit");
        fruitObject.transform.position = worldPosition;
        fruitObject.transform.localScale = Vector3.one * scale;

        CircleCollider2D trigger = fruitObject.AddComponent<CircleCollider2D>();
        trigger.isTrigger = true;
        trigger.radius = 0.5f;

        return fruitObject.AddComponent<BonusFruit>();
    }

    void Awake()
    {
        spawnTime = Time.time;
        body = gameObject.AddComponent<SpriteRenderer>();
        body.sprite = CreateCherrySprite();
        body.sortingOrder = 1;
    }

    void Update()
    {
        float age = Time.time - spawnTime;

        if (age >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        float remaining = Lifetime - age;
        if (remaining <= BlinkWindow && body != null)
            body.enabled = Mathf.FloorToInt(remaining * 5f) % 2 == 0;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other == null || !other.CompareTag("Player"))
            return;

        collected = true;

        if (GameManager.instance != null)
            GameManager.instance.OnFruitCollected(transform.position);

        Destroy(gameObject);
    }

    static Sprite CreateCherrySprite()
    {
        const int size = 16;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;

        Color clear = Color.clear;
        Color red = new Color(0.92f, 0.12f, 0.18f, 1f);
        Color stem = new Color(0.25f, 0.7f, 0.2f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
                texture.SetPixel(x, y, clear);
        }

        // Duas cerejas.
        FillCircle(texture, 5, 5, 4, red);
        FillCircle(texture, 11, 6, 4, red);

        // Cabinhos.
        for (int i = 0; i < 5; i++)
        {
            texture.SetPixel(6 + i / 2, 9 + i, stem);
            texture.SetPixel(11, 10 + i / 2, stem);
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
    }

    static void FillCircle(Texture2D texture, int cx, int cy, int radius, Color color)
    {
        for (int y = cy - radius; y <= cy + radius; y++)
        {
            for (int x = cx - radius; x <= cx + radius; x++)
            {
                if (x < 0 || y < 0 || x >= texture.width || y >= texture.height)
                    continue;

                int dx = x - cx;
                int dy = y - cy;
                if (dx * dx + dy * dy <= radius * radius)
                    texture.SetPixel(x, y, color);
            }
        }
    }
}
