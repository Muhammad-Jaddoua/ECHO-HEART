using Echoheart.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echoheart.EditorTools
{
    /// <summary>One-step integration: adds the drop-in atmosphere and game feel prefabs to whatever scene is open.</summary>
    public static class AtmosphereSetupMenu
    {
        private const string Folder = "Assets/_Project/Prefabs/Atmosphere/";

        [MenuItem("Echoheart/Add Atmosphere And Game Feel")]
        private static void AddCore()
        {
            Add("Atmosphere", Object.FindFirstObjectByType<AtmosphereDirector>() != null);
            Add("GameFeel", Object.FindFirstObjectByType<GameFeelDirector>() != null);
        }

        // The zone boxes are placed for the original island; a new map wants its own.
        [MenuItem("Echoheart/Add Island Mood Zones")]
        private static void AddZones() => Add("AtmosphereZones_Island", GameObject.Find("AtmosphereZones_Island") != null);

        private static void Add(string prefabName, bool alreadyThere)
        {
            if (alreadyThere)
            {
                Debug.Log(prefabName + " is already in the scene.");
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + prefabName + ".prefab");
            if (prefab == null)
            {
                Debug.LogError("Missing prefab " + Folder + prefabName);
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            Undo.RegisterCreatedObjectUndo(instance, "Add " + prefabName);
            EditorSceneManager.MarkSceneDirty(instance.scene);
        }
    }
}
