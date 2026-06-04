using UnityEngine;

public class SecondaryEnemySpawner : MonoBehaviour
{
    public static SecondaryEnemySpawner Instance { get; private set; }

    [SerializeField] private Transform enemyTemplate;
    [SerializeField] private int pelletsToSpawn = 25;
    [SerializeField] private Color ghostColor = new Color(0.2f, 0.95f, 0.25f, 1f);

    private bool hasSpawned;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void TrySpawnAtScore(int score)
    {
        if (hasSpawned || score < pelletsToSpawn)
            return;

        if (enemyTemplate == null)
        {
            GameObject existing = GameObject.FindGameObjectWithTag("Enemy");
            if (existing != null)
                enemyTemplate = existing.transform;
        }

        ProceduralLevelBuilder builder = ProceduralLevelBuilder.Instance;
        if (builder == null || enemyTemplate == null)
            return;

        hasSpawned = true;
        builder.SpawnSecondaryEnemy(enemyTemplate, ghostColor);
    }

    public void ResetSpawner()
    {
        hasSpawned = false;
    }
}
