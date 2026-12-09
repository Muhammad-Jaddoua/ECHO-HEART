using UnityEngine;

namespace Echoheart.World
{
    /// <summary>Merged4's map layout: wider amber forest, Celestial arena deeper inside it, wider snow range.</summary>
    [DefaultExecutionOrder(-700)] // before the biome and world components read the layout
    public sealed class Merged4Layout : MonoBehaviour
    {
        [SerializeField] private Vector2 _amberCentre = new Vector2(-54f, -54f);
        [SerializeField] private Vector2 _amberRadius = new Vector2(70f, 72f);
        [SerializeField] private Vector2 _sanctumCentre = new Vector2(-72f, -72f);

        [Header("Ice area")]
        [SerializeField] private float _snowStart = 70f;
        [SerializeField] private float _snowWidth = 36f;
        [SerializeField] private Vector3 _frostCore = new Vector3(130f, -76f, 24f); // x, z, radius
        [SerializeField] private Vector4[] _icePatches =
        {
            new Vector4(90f, -80f, 6f, 3.5f), new Vector4(106f, -79f, 5f, 3f), new Vector4(112f, -34f, 8f, 5f),
        };

        private void Awake()
        {
            Merged3Rules.AmberX = _amberCentre.x;
            Merged3Rules.AmberZ = _amberCentre.y;
            Merged3Rules.AmberRX = _amberRadius.x;
            Merged3Rules.AmberRZ = _amberRadius.y;
            Merged3Rules.SanctumX = _sanctumCentre.x;
            Merged3Rules.SanctumZ = _sanctumCentre.y;
            Merged3Rules.SnowStart = _snowStart;
            Merged3Rules.SnowWidth = _snowWidth;
            Merged3Rules.FrostCoreX = _frostCore.x;
            Merged3Rules.FrostCoreZ = _frostCore.y;
            Merged3Rules.FrostCoreR = _frostCore.z;
            var patches = new float[_icePatches.Length * 4];
            for (int i = 0; i < _icePatches.Length; i++)
                for (int k = 0; k < 4; k++) patches[i * 4 + k] = _icePatches[i][k];
            Merged3Rules.IcePatches = patches;
            Merged3Rules.MapRiver = new[] { 100f, -45f, 92f, -41f, 84f, -36f, 76f, -28f, 67f, -17f };
            GrassField.Bare = UnderSnow;
        }

        // Grass thins out as the snow thickens, and stays off the way to the ice cave.
        private static bool UnderSnow(Vector3 p)
        {
            float hash = Mathf.Repeat(Mathf.Sin(p.x * 12.9898f + p.z * 78.233f) * 43758.5453f, 1f);
            bool lane = p.x > 80f && p.x < 112f && Mathf.Abs(p.z + 79f) < 4.5f;
            return lane || Merged3Rules.Snow(p.x, p.z) > 0.12f + hash * 0.55f;
        }

        private void OnDestroy()
        {
            GrassField.Bare = null;
            Merged3Rules.ResetLayout();
        }
    }
}
