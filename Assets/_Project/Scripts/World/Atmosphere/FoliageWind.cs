using System.Collections.Generic;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Gives grass, bushes and flowers a material that sways in the wind and bends around characters. Works on the
    /// instanced foliage batches and on ordinary objects whose mesh name matches, so new maps need no setup.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class FoliageWind : MonoBehaviour
    {
        private static readonly int WindDirection = Shader.PropertyToID("_EchoWindDirection");
        private static readonly int WindStrength = Shader.PropertyToID("_EchoWindStrength");

        [Tooltip("Material using the Echoheart/Foliage shader.")]
        [SerializeField] private Material _template;
        [Tooltip("Mesh names containing any of these are treated as plants.")]
        [SerializeField] private string[] _plantNames = { "bush", "shrub", "grass", "flower", "fern", "plant" };
        [SerializeField] private Vector2 _direction = new Vector2(1f, 0.35f);
        [SerializeField, Range(0f, 0.3f)] private float _swayPerMetre = 0.09f;

        private readonly Dictionary<Material, Material> _swaying = new Dictionary<Material, Material>();
        private readonly List<(Renderer renderer, Material original)> _swapped = new List<(Renderer, Material)>();
        private InstancedFoliageV12[] _batched = new InstancedFoliageV12[0];

        private bool IsPlant(string meshName)
        {
            string lower = meshName.ToLowerInvariant();
            foreach (string part in _plantNames)
                if (lower.Contains(part)) return true;
            return false;
        }

        private void Start()
        {
            if (_template == null) return;
            _batched = FindObjectsByType<InstancedFoliageV12>(FindObjectsSortMode.None);
            foreach (InstancedFoliageV12 foliage in _batched)
                if (foliage.Material != null) foliage.MaterialOverride = Swaying(foliage.Material);

            foreach (MeshRenderer renderer in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                // Static batching bakes meshes into world space, which would break the sway.
                if (renderer.isPartOfStaticBatch || renderer.sharedMaterial == null) continue;
                if (!renderer.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null || !IsPlant(filter.sharedMesh.name)) continue;
                _swapped.Add((renderer, renderer.sharedMaterial));
                renderer.sharedMaterial = Swaying(renderer.sharedMaterial);
            }
        }

        private Material Swaying(Material original)
        {
            if (_swaying.TryGetValue(original, out Material made)) return made;
            made = new Material(_template) { name = original.name + " (wind)", enableInstancing = true };
            if (original.HasProperty("_BaseMap")) made.SetTexture("_BaseMap", original.GetTexture("_BaseMap"));
            if (original.HasProperty("_BaseColor")) made.SetColor("_BaseColor", original.GetColor("_BaseColor"));
            _swaying[original] = made;
            return made;
        }

        public void Set(float wind)
        {
            Vector2 heading = _direction.normalized;
            Shader.SetGlobalVector(WindDirection, new Vector4(heading.x, 0f, heading.y, 0f));
            Shader.SetGlobalFloat(WindStrength, wind * _swayPerMetre);
        }

        private void OnDestroy()
        {
            foreach (InstancedFoliageV12 foliage in _batched)
                if (foliage != null) foliage.MaterialOverride = null;
            foreach ((Renderer renderer, Material original) in _swapped)
                if (renderer != null) renderer.sharedMaterial = original;
            foreach (Material material in _swaying.Values) Destroy(material);
            Shader.SetGlobalFloat(WindStrength, 0f);
        }
    }
}
