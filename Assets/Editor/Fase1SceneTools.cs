#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Fase1SceneTools
{
    const string Fase1Path = "Assets/Scenes/Fase1.unity";

    [MenuItem("Tools/Packman/Recarregar Fase1 do disco")]
    static void ReloadFase1FromDisk()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EditorSceneManager.OpenScene(Fase1Path, OpenSceneMode.Single);
        Debug.Log($"Fase1 recarregada. Objetos raiz: {SceneManager.GetActiveScene().rootCount}");
    }

    [InitializeOnLoadMethod]
    static void WarnWhenFase1LooksEmpty()
    {
        EditorApplication.delayCall += () =>
        {
            var scene = SceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Fase1.unity") || scene.rootCount > 0)
                return;

            Debug.LogWarning(
                "Fase1 parece vazia no Unity. Se o arquivo foi editado fora do Editor, " +
                "recarregue com Tools > Packman > Recarregar Fase1 do disco. " +
                "Nao salve a cena vazia.");
        };
    }
}
#endif
