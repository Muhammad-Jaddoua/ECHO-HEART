using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.World
{
    /// <summary>A soft red edge that pulses like a heartbeat while health is low. Builds its own overlay.</summary>
    public sealed class LowHealthEdge : MonoBehaviour
    {
        [SerializeField] private Color _color = new Color(0.75f, 0.03f, 0.05f);
        [SerializeField, Range(0f, 1f)] private float _strength = 0.6f;
        [SerializeField, Min(0.1f)] private float _beatsPerSecond = 1.3f;
        [Tooltip("Drawn below the HUD.")]
        [SerializeField] private int _sortingOrder = -20;

        private RawImage _image;
        private Texture2D _texture;
        private float _shown;

        public bool Low { get; set; }

        private void Awake()
        {
            var go = new GameObject("Low health edge", typeof(Canvas));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = _sortingOrder;

            var child = new GameObject("Edge", typeof(RawImage));
            child.transform.SetParent(go.transform, false);
            _image = child.GetComponent<RawImage>();
            _image.raycastTarget = false;
            RectTransform rect = _image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _image.texture = Edge();
            _image.enabled = false;
        }

        private Texture2D Edge()
        {
            const int size = 128;
            _texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var from = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.3f, from.magnitude));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
            _texture.SetPixels32(pixels);
            _texture.Apply();
            return _texture;
        }

        private void Update()
        {
            _shown = Mathf.MoveTowards(_shown, Low ? 1f : 0f, Time.unscaledDeltaTime * 2.5f);
            _image.enabled = _shown > 0f;
            if (!_image.enabled) return;
            float phase = Mathf.Repeat(Time.unscaledTime * _beatsPerSecond, 1f);
            // Two quick beats, then a rest.
            float beat = Mathf.Max(Beat(phase, 0.05f), Beat(phase, 0.28f) * 0.7f);
            Color color = _color;
            color.a = _shown * _strength * (0.55f + 0.45f * beat);
            _image.color = color;
        }

        private static float Beat(float phase, float at) => Mathf.Exp(-Mathf.Pow((phase - at) / 0.07f, 2f));

        private void OnDestroy()
        {
            if (_texture != null) Destroy(_texture);
        }
    }
}
