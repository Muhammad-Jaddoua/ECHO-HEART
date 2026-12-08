using System.Collections.Generic;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// Place, rotate and resize one of these over an area to give it a mood. The box is this object's position,
    /// rotation and <see cref="_size"/>; the mood fades in across <see cref="_blend"/> metres outside the box.
    /// </summary>
    public sealed class AtmosphereZone : MonoBehaviour
    {
        private static readonly List<AtmosphereZone> Active = new List<AtmosphereZone>();

        [SerializeField] private AtmosphereMood _mood;
        [Tooltip("Used during a boss fight inside this zone instead of the usual fight mood.")]
        [SerializeField] private AtmosphereMood _fightMood;
        [SerializeField] private Vector3 _size = new Vector3(60f, 40f, 60f);
        [SerializeField, Min(0.1f)] private float _blend = 12f;
        [Tooltip("Where zones overlap, the higher number wins.")]
        [SerializeField] private int _priority;
        [SerializeField] private Color _gizmo = new Color(0.4f, 0.9f, 0.6f, 1f);

        /// <summary>Active zones, highest priority first.</summary>
        public static IReadOnlyList<AtmosphereZone> All => Active;
        public AtmosphereMood Mood => _mood;
        public AtmosphereMood FightMood => _fightMood;

        private void OnEnable()
        {
            Active.Add(this);
            Active.Sort((a, b) => b._priority.CompareTo(a._priority));
        }

        private void OnDisable() => Active.Remove(this);

        /// <summary>1 inside the box, fading to 0 across the blend distance.</summary>
        public float Weight(Vector3 point)
        {
            Vector3 local = Quaternion.Inverse(transform.rotation) * (point - transform.position);
            Vector3 outside = new Vector3(
                Mathf.Max(0f, Mathf.Abs(local.x) - _size.x * 0.5f),
                Mathf.Max(0f, Mathf.Abs(local.y) - _size.y * 0.5f),
                Mathf.Max(0f, Mathf.Abs(local.z) - _size.z * 0.5f));
            return Mathf.SmoothStep(1f, 0f, outside.magnitude / _blend);
        }

        private void OnDrawGizmos()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.color = new Color(_gizmo.r, _gizmo.g, _gizmo.b, 0.8f);
            Gizmos.DrawWireCube(Vector3.zero, _size);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.color = new Color(_gizmo.r, _gizmo.g, _gizmo.b, 0.12f);
            Gizmos.DrawCube(Vector3.zero, _size);
            Gizmos.color = new Color(_gizmo.r, _gizmo.g, _gizmo.b, 0.3f);
            Gizmos.DrawWireCube(Vector3.zero, _size + Vector3.one * (_blend * 2f));
        }
    }
}
