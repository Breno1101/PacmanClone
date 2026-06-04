#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public static class MazePrefabCreator
{
    const string PrefabFolder = "Assets/Resources/Prefabs";

    [MenuItem("Tools/PacMan/Create Maze Prefabs")]
    public static void CreatePrefabs()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
            AssetDatabase.CreateFolder("Assets", "Resources");

        if (!AssetDatabase.IsValidFolder(PrefabFolder))
            AssetDatabase.CreateFolder("Assets/Resources", "Prefabs");

        CreateWallPrefab();
        CreatePelletPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Maze prefabs created at Assets/Resources/Prefabs/");
    }

    static void CreateWallPrefab()
    {
        GameObject wall = new GameObject("WallCell");
        wall.layer = LayerMask.NameToLayer("Wall");
        wall.tag = "Wall";

        SpriteRenderer renderer = wall.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        if (renderer.sprite == null)
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        renderer.color = new Color(0f, 0f, 1f, 1f);

        BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();
        collider.size = Vector2.one;

        SavePrefab(wall, $"{PrefabFolder}/WallCell.prefab");
        Object.DestroyImmediate(wall);
    }

    static void CreatePelletPrefab()
    {
        GameObject pellet = new GameObject("Pellet");
        pellet.transform.localScale = new Vector3(0.3f, 0.3f, 1f);

        SpriteRenderer renderer = pellet.AddComponent<SpriteRenderer>();
        renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        renderer.color = new Color(1f, 0.92f, 0.016f, 1f);

        CircleCollider2D collider = pellet.AddComponent<CircleCollider2D>();
        collider.isTrigger = true;
        collider.radius = 0.5f;

        pellet.AddComponent<Collectible>();

        SavePrefab(pellet, $"{PrefabFolder}/Pellet.prefab");
        Object.DestroyImmediate(pellet);
    }

    static void SavePrefab(GameObject source, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(source, path);
    }
}
#endif
