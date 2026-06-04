using UnityEngine;

public class Collectible : MonoBehaviour
{
    private bool collected;

    void OnTriggerEnter2D(Collider2D other)
    {
        TryCollect(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryCollect(other);
    }

    public void TryCollect(Collider2D other)
    {
        if (collected || other == null || !other.CompareTag("Player"))
            return;

        collected = true;

        if (GameManager.instance == null)
            GameManager.instance = FindFirstObjectByType<GameManager>();

        if (GameManager.instance != null)
            GameManager.instance.AddScore();

        Destroy(gameObject);
    }
}
