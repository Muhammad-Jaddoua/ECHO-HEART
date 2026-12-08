using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.UI
{
    /// <summary>
    /// Renames the final boss in a scene whose main boss is not the Corrupted Guardian. The HUD, menus and toasts
    /// write the Guardian's name in code, and the main scene still needs them that way, so this scene-local
    /// component rewrites those strings after the UI sets them instead of forking the UI scripts.
    /// </summary>
    public sealed class BossTitleOverride : MonoBehaviour
    {
        [Serializable]
        private struct Swap
        {
            public string From;
            public string To;
        }

        [Tooltip("Applied in order, case-sensitive. Put longer phrases first.")]
        [SerializeField] private Swap[] _swaps =
        {
            new Swap { From = "CORRUPTED GUARDIAN", To = "CELESTIAL SENTINEL" },
            new Swap { From = "Corrupted Guardian", To = "Celestial Sentinel" },
            new Swap { From = "the Guardian", To = "the Celestial Sentinel" },
        };
        [Tooltip("How often new UI text (toasts, rebuilt panels) is searched for.")]
        [SerializeField] private float _rescanInterval = 0.5f;

        // Texts that have shown a Guardian name once; the UI rewrites them every frame, so they are re-fixed in LateUpdate.
        private readonly List<Text> _watched = new List<Text>();
        private readonly HashSet<Text> _known = new HashSet<Text>();
        private float _nextScan;

        private void LateUpdate()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + _rescanInterval;
                foreach (Text text in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (!_known.Contains(text) && NeedsSwap(text.text)) { _known.Add(text); _watched.Add(text); }
            }

            for (int i = _watched.Count - 1; i >= 0; i--)
            {
                Text text = _watched[i];
                if (text == null) { _known.Remove(text); _watched.RemoveAt(i); continue; }
                string value = text.text;
                if (!NeedsSwap(value)) continue;
                foreach (Swap swap in _swaps) value = value.Replace(swap.From, swap.To);
                text.text = value;
            }
        }

        private bool NeedsSwap(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (Swap swap in _swaps)
                if (!string.IsNullOrEmpty(swap.From) && value.Contains(swap.From)) return true;
            return false;
        }
    }
}
