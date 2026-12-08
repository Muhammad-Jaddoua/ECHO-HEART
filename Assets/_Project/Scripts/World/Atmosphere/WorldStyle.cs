using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>
    /// While playing, swaps scenery materials for the painted shaders (and water for painted water), keeping each
    /// material's own colour and texture. Saved materials are never changed.
    /// </summary>
    public sealed class WorldStyle : MonoBehaviour
    {
        [SerializeField] private Material _painted;
        [SerializeField] private Material _water;
        [Tooltip("Only objects on these layers are restyled, so characters and pickups keep their own look.")]
        [SerializeField] private LayerMask _layers = (1 << 0) | (1 << 13);

        private readonly Dictionary<Material, Material> _made = new Dictionary<Material, Material>();
        private readonly List<(Renderer renderer, Material[] original)> _swapped = new List<(Renderer, Material[])>();
        private InstancedFoliageV12[] _batched = new InstancedFoliageV12[0];

        // Runs after FoliageWind, which claims the plants first.
        private void Start()
        {
            if (_painted == null) return;
            foreach (MeshRenderer renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if ((_layers.value & (1 << renderer.gameObject.layer)) == 0) continue;
                Material[] original = renderer.sharedMaterials;
                var styled = new Material[original.Length];
                bool changed = false;
                for (int i = 0; i < original.Length; i++)
                {
                    styled[i] = Styled(original[i]);
                    changed |= styled[i] != original[i];
                }
                if (!changed) continue;
                _swapped.Add((renderer, original));
                renderer.sharedMaterials = styled;
            }
        }

        private Material Styled(Material original)
        {
            if (original == null || original.shader == null) return original;
            if (_made.TryGetValue(original, out Material made)) return made;
            string shader = original.shader.name;
            if (_water != null && shader.Contains("Water"))
                made = new Material(_water);
            else if (shader == "Universal Render Pipeline/Lit" && original.renderQueue < (int)RenderQueue.AlphaTest)
            {
                made = new Material(_painted) { enableInstancing = true };
                made.SetTexture("_BaseMap", original.GetTexture("_BaseMap"));
                made.SetTextureScale("_BaseMap", original.GetTextureScale("_BaseMap"));
                made.SetTextureOffset("_BaseMap", original.GetTextureOffset("_BaseMap"));
                made.SetColor("_BaseColor", original.GetColor("_BaseColor"));
                if (original.IsKeywordEnabled("_EMISSION")) made.SetColor("_EmissionColor", original.GetColor("_EmissionColor"));
            }
            else
                return original;
            made.name = original.name + " (painted)";
            _made[original] = made;
            return made;
        }

        private void OnDestroy()
        {
            foreach ((Renderer renderer, Material[] original) in _swapped)
                if (renderer != null) renderer.sharedMaterials = original;
            foreach (Material material in _made.Values) Destroy(material);
        }
    }
}
