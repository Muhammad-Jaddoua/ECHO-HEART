using UnityEngine;

namespace Echoheart.Player
{
    /// <summary>Bind the original Rogue atlas before hit feedback caches the rest materials.</summary>
    [DefaultExecutionOrder(-1050)]
    public sealed class Merged3Appearance : MonoBehaviour
    {
        [SerializeField] private Transform _player;
        [SerializeField] private Material _material;
        private void Awake()
        {
            if(_player==null||_material==null){Debug.LogError("Merged3 hero palette is missing.",this);return;}
            foreach(var renderer in _player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)materials[i]=_material;
                renderer.sharedMaterials=materials;
            }
        }
    }
}
