using UnityEngine;

namespace Echoheart.Player
{
    /// <summary>
    /// Animates the inhale funnel: pops open, spins its layers and pulls the stripes toward the mouth.
    /// While an enemy is caught, funnel and streaks take the colours of the power it will give.
    /// </summary>
    public class InhaleVortex : MonoBehaviour
    {
        [Tooltip("Funnel layers, outer first; neighbours spin in opposite directions.")]
        [SerializeField] private Renderer[] _layers;
        [SerializeField] private float _spinDegreesPerSecond = 220f;
        [SerializeField] private float _pullSpeed = 1.8f;
        [SerializeField] private float _tintSpeed = 14f;

        private MaterialPropertyBlock _block;
        private PlayerInhale _inhale;
        private ParticleSystem _streaks;
        private Color _outer, _inner;
        private float _open;

        private void Awake()
        {
            _inhale = GetComponentInParent<PlayerInhale>();
            _streaks = GetComponentInChildren<ParticleSystem>(true);
        }

        private void OnEnable()
        {
            _open = 0f;
            transform.localScale = Vector3.one * 0.3f;
            AbilityPalette.Colors neutral = AbilityPalette.For(null);
            _outer = neutral.Outer;
            _inner = neutral.Inner;
        }

        private void Update()
        {
            _block ??= new MaterialPropertyBlock();
            _open = Mathf.MoveTowards(_open, 1f, 7f * Time.deltaTime);
            float pulse = 1f + 0.05f * Mathf.Sin(Time.time * 18f);
            transform.localScale = new Vector3(pulse, pulse, 1f) * Mathf.Lerp(0.3f, 1f, _open);

            AbilityPalette.Colors palette = AbilityPalette.For(_inhale != null ? _inhale.PullingAbility : null);
            float blend = 1f - Mathf.Exp(-_tintSpeed * Time.deltaTime);
            _outer = Color.Lerp(_outer, palette.Outer, blend);
            _inner = Color.Lerp(_inner, palette.Inner, blend);
            if (_streaks != null)
            {
                ParticleSystem.MainModule main = _streaks.main;
                main.startColor = new ParticleSystem.MinMaxGradient(palette.SparkA, palette.SparkB);
            }

            for (int i = 0; i < _layers.Length; i++)
            {
                float direction = i % 2 == 0 ? 1f : -1f;
                _layers[i].transform.Rotate(0f, 0f, direction * _spinDegreesPerSecond * Time.deltaTime, Space.Self);
                Color tint = i % 2 == 0 ? _outer : _inner;
                tint.a = _layers[i].sharedMaterial.GetColor("_BaseColor").a; // the material keeps the layer's opacity
                _block.SetColor("_BaseColor", tint);
                _block.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, Mathf.Repeat(Time.time * _pullSpeed, 1f)));
                _layers[i].SetPropertyBlock(_block);
            }
        }
    }
}
