using Echoheart.Audio;
using Echoheart.Player;
using Echoheart.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace Echoheart.Editor
{
    public static class Merged3Editor
    {
        [MenuItem("Echoheart/Merged/Open Merged3")]
        public static void Open()
        {
            if(EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())EditorSceneManager.OpenScene("Assets/_Project/merged/Scenes/Echoheart_Merged3.unity");
        }
        [MenuItem("Echoheart/Merged/Check Merged3 live systems")]
        public static void Check()
        {
            var world=Object.FindFirstObjectByType<Merged3World>();
            if(!Application.isPlaying||world==null){Debug.LogWarning("Open Merged3 and enter Play mode first.");return;}
            int errors=0;
            for(int i=0;i<4;i++)
            {
                var boss=world.Boss(i);
                if(boss==null||boss.IsMainBoss||world.BossHealth(i)==null){errors++;Debug.LogError("Missing independent guardian "+i);continue;}
                if(!world.Defeated(i)&&boss.TryGetComponent(out NavMeshAgent agent)&&!agent.isOnNavMesh){errors++;Debug.LogError(boss.name+" is off its relocated navigation.");}
            }
            var music=Object.FindFirstObjectByType<Merged3Music>();
            if(music==null){errors++;Debug.LogError("Scene soundtrack is missing.");}
            foreach(var renderer in world.Flow.Player.Player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach(var mat in renderer.sharedMaterials)if(mat==null||!mat.HasProperty("_BaseMap")||mat.GetTexture("_BaseMap")==null)
                {errors++;Debug.LogError("Hero renderer has no color atlas: "+renderer.name);}
            Debug.Log("Merged3 live validation: "+errors+" errors. Secret chart="+world.InSecret+". Listen to area/boss transitions and inspect the terrain seams, hearts and atlas during play.");
        }
    }
}
