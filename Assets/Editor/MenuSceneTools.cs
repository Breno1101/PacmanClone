#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MenuSceneTools
{
    const string MenuPath = "Assets/Scenes/Menu.unity";

    [InitializeOnLoadMethod]
    static void CleanupMenuOnLoad()
    {
        EditorApplication.delayCall += TryCleanupMenuScene;
    }

    static void TryCleanupMenuScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        var scene = SceneManager.GetActiveScene();
        if (!scene.isLoaded || !scene.path.EndsWith("Menu.unity"))
            return;

        bool changed = false;
        foreach (GameObject root in scene.GetRootGameObjects())
            changed |= RemoveMissingScriptsRecursive(root);

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            changed |= RemoveLegacyComponents(canvas.gameObject);
            Transform decor = canvas.transform.Find("MenuDecor");
            if (decor != null)
                changed |= RemoveLegacyComponentsRecursive(decor.gameObject);
        }

        if (!changed)
            return;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Menu: scripts legados removidos e cena salva.");
    }

    static bool RemoveLegacyComponents(GameObject go)
    {
        bool changed = false;

        MenuVisuals visuals = go.GetComponent<MenuVisuals>();
        if (visuals != null)
        {
            Object.DestroyImmediate(visuals);
            changed = true;
        }

        MenuAnimController anim = go.GetComponent<MenuAnimController>();
        if (anim != null)
        {
            Object.DestroyImmediate(anim);
            changed = true;
        }

        MenuGhostAnchor anchor = go.GetComponent<MenuGhostAnchor>();
        if (anchor != null)
        {
            Object.DestroyImmediate(anchor);
            changed = true;
        }

        return changed;
    }

    static bool RemoveLegacyComponentsRecursive(GameObject go)
    {
        bool changed = RemoveLegacyComponents(go);
        for (int i = 0; i < go.transform.childCount; i++)
            changed |= RemoveLegacyComponentsRecursive(go.transform.GetChild(i).gameObject);
        return changed;
    }

    [MenuItem("Tools/Packman/Recarregar Menu do disco")]
    static void ReloadMenuFromDisk()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        Debug.Log($"Menu recarregada. Objetos raiz: {SceneManager.GetActiveScene().rootCount}");
    }

    [MenuItem("Tools/Packman/Forcar visual do Menu")]
    static void ForceMenuVisual()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.path.EndsWith("Menu.unity"))
            scene = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);

        if (!scene.isLoaded)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
            RemoveMissingScriptsRecursive(root);

        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas != null)
        {
            RemoveLegacyComponentsRecursive(canvas.gameObject);
        }

        Transform decor = canvas != null ? canvas.transform.Find("MenuDecor") : null;
        if (decor != null)
            Object.DestroyImmediate(decor.gameObject);

        foreach (MenuManager manager in Object.FindObjectsByType<MenuManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            manager.enabled = false;
            manager.enabled = true;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Visual do Menu aplicado e salvo.");
    }

    static bool RemoveMissingScriptsRecursive(GameObject go)
    {
        int removed = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        if (removed > 0)
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);

        bool changed = removed > 0;
        for (int i = 0; i < go.transform.childCount; i++)
            changed |= RemoveMissingScriptsRecursive(go.transform.GetChild(i).gameObject);

        return changed;
    }
}
#endif
