using TMPro;
using UnityEngine;

// Texto de pontos que sobe e some (fantasma comido, fruta).
public class FloatingText : MonoBehaviour
{
    const float Lifetime = 0.9f;
    const float RiseSpeed = 0.9f;

    TextMeshPro label;
    float spawnTime;

    public static void Spawn(Vector3 position, string text)
    {
        GameObject textObject = new GameObject("FloatingText");
        textObject.transform.position = position;

        TextMeshPro tmp = textObject.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 3.2f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.5f, 0.95f, 1f, 1f);

        MeshRenderer meshRenderer = textObject.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
            meshRenderer.sortingOrder = 60;

        FloatingText floating = textObject.AddComponent<FloatingText>();
        floating.label = tmp;
        floating.spawnTime = Time.time;
    }

    void Update()
    {
        float age = Time.time - spawnTime;

        if (age >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += Vector3.up * (RiseSpeed * Time.deltaTime);

        if (label != null)
            label.alpha = 1f - Mathf.Clamp01((age - 0.3f) / (Lifetime - 0.3f));
    }
}
