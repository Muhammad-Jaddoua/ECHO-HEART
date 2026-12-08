using System;
using Echoheart.Core;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>A pressure plate trigger. Reports the player stepping on; the puzzle decides what that means.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class ElementPlate : MonoBehaviour
    {
        [Tooltip("Pressed into the ground while the player stands on it.")]
        [SerializeField] private Transform _visual;
        [SerializeField, Min(0f)] private float _pressDepth = 0.08f;

        private Vector3 _visualHome;
        private int _inside;

        public event Action Pressed;

        private void Awake()
        {
            GetComponent<Collider>().isTrigger = true;
            if (_visual != null) _visualHome = _visual.localPosition;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.gameObject.layer != Layers.Player) return;
            _inside++;
            if (_visual != null) _visual.localPosition = _visualHome + Vector3.down * _pressDepth;
            Pressed?.Invoke();
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.gameObject.layer != Layers.Player) return;
            _inside = Mathf.Max(0, _inside - 1);
            if (_inside == 0 && _visual != null) _visual.localPosition = _visualHome;
        }

        private void OnDisable()
        {
            _inside = 0;
            if (_visual != null) _visual.localPosition = _visualHome;
        }
    }
}
