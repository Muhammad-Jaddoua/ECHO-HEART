using System.IO;
using Echoheart.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echoheart.Editor
{
    public static class Merged2Editor
    {
        public const string ScenePath = "Assets/_Project/merged/Scenes/Echoheart_Merged2.unity";

        [MenuItem("Echoheart/Merged/Open Merged2")]
        public static void Open()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("Echoheart/Merged/Validate portable assets")]
        public static void ValidateAssets()
        {
            int errors = 0, models = 0;
            const string root = "Assets/_Project/merged";
            foreach (string path in Directory.GetFiles(root + "/Art/Models", "*.fbx", SearchOption.AllDirectories))
            {
                models++;
                using (var stream = File.OpenRead(path))
                {
                    var header = new byte[32];
                    int count = stream.Read(header, 0, header.Length);
                    string text = System.Text.Encoding.ASCII.GetString(header, 0, count);
                    if (!text.StartsWith("Kaydara FBX Binary")) { Debug.LogError("Missing/corrupt portable model: " + path); errors++; }
                }
            }
            string[] prefabs = { "Player/Player", "Enemies/Enemy_BladeBeetle", "Enemies/Enemy_ThornArcher", "Enemies/Enemy_Emberling", "Boss/Boss_Celestial" };
            foreach (string relative in prefabs)
            {
                string path = root + "/Prefabs/" + relative + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                bool mesh = false;
                if (prefab != null)
                {
                    foreach (SkinnedMeshRenderer renderer in prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                        if (renderer.sharedMesh != null && renderer.enabled) mesh = true;
                    foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                        if (filter.sharedMesh != null) mesh = true;
                }
                if (!mesh) { Debug.LogError("Portable character has no usable imported mesh: " + path); errors++; }
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { Debug.LogError("Merged2 scene is missing."); errors++; }
            Debug.Log("Merged2 asset validation: " + models + " binary models, " + prefabs.Length + " prefabs, " + errors + " errors.");
        }

        [MenuItem("Echoheart/Merged/Check live encounters")]
        public static void CheckEncounters()
        {
            Merged2World world = Object.FindFirstObjectByType<Merged2World>();
            if (!Application.isPlaying || world == null) { Debug.LogWarning("Open Merged2 and enter Play mode first."); return; }
            for (int i = 0; i < Merged2Progress.Total; i++)
            {
                var boss = world.Boss(i);
                if (boss == null || boss.IsMainBoss || world.BossHealth(i) == null)
                    Debug.LogError("Invalid independent encounter: " + Merged2World.BossNames[i]);
                else Debug.Log(Merged2World.BossNames[i] + ": " + boss.Current + ", independent access, reward claimed=" + world.Defeated(i));
            }
        }
    }
}
