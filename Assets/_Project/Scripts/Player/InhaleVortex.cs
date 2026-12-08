using UnityEngine;

namespace Echoheart.Player
{
    /// <summary>
    /// Animates the inhale funnel: pops open, spins its layers and pulls the stripes toward the mouth.
    /// While an enemy is caught, funnel and streaks take on the colours of the power it will give: faint when the
    /// catch is far, building as it nears the mouth.
    /// </summary>
    public class InhaleVortex : MonoBehaviour
    {
        [Tooltip("Funnel layers, outer first; neighbours spin in opposite directions.")]
        [SerializeField] private Renderer[] _layers;
        [SerializeField] private float _spinDegreesPerSecond = 220f;
        [SerializeField] private float _pullSpeed = 1.8f;
        [Header("Power colour")]
        [Tooltip("Share of the power colour with the catch at full range.")]
        [SerializeField, Range(0f, 1f)] private float _farTint = 0.06f;
        [Tooltip("Share of the power colour as the catch is swallowed.")]
        [SerializeField, Range(0f, 1f)] private float _nearTint = 0.85f;
        [Tooltip("How fast the colour may build, per second. A catch that starts close is caught up with at this rate.")]
        [SerializeField, Min(0.1f)] private float _buildPerSecond = 3.2f;
        [SerializeField, Min(0.1f)] private float _fadePerSecond = 5f;

        private MaterialPropertyBlock _block;
        private PlayerInhale _inhale;
        private ParticleSystem _streaks;
        private AbilityPalette.Colors _power;
        private float _strength;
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
            _power = AbilityPalette.For(null);
            _strength = 0f;
        }

        private void Update()
        {
            _block ??= new MaterialPropertyBlock();
            _open = Mathf.MoveTowards(_open, 1f, 7f * Time.deltaTime);
            float pulse = 1f + 0.05f * Mathf.Sin(Time.time * 18f);
            transform.localScale = new Vector3(pulse, pulse, 1f) * Mathf.Lerp(0.3f, 1f, _open);

            float target = 0f;
            if (_inhale != null && _inhale.PullingAbility != null)
            {
                _power = AbilityPalette.For(_inhale.PullingAbility);
                // Squared so the colour stays faint for most of the way and rushes in at the end.
                float closeness = _inhale.PullCloseness;
                target = Mathf.Lerp(_farTint, _nearTint, closeness * closeness);
            }
            float rate = target > _strength ? _buildPerSecond : _fadePerSecond;
            _strength = Mathf.MoveTowards(_strength, target, rate * Time.deltaTime);

            AbilityPalette.Colors neutral = AbilityPalette.For(null);
            Color outer = Color.Lerp(neutral.Outer, _power.Outer, _strength);
            Color inner = Color.Lerp(neutral.Inner, _power.Inner, _strength);
            if (_streaks != null)
            {
                ParticleSystem.MainModule main = _streaks.main;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    Color.Lerp(neutral.SparkA, _power.SparkA, _strength), Color.Lerp(neutral.SparkB, _power.SparkB, _strength));
            }

            for (int i = 0; i < _layers.Length; i++)
            {
                float direction = i % 2 == 0 ? 1f : -1f;
                _layers[i].transform.Rotate(0f, 0f, direction * _spinDegreesPerSecond * Time.deltaTime, Space.Self);
                Color tint = i % 2 == 0 ? outer : inner;
                tint.a = _layers[i].sharedMaterial.GetColor("_BaseColor").a; // the material keeps the layer's opacity
                _block.SetColor("_BaseColor", tint);
                _block.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, Mathf.Repeat(Time.time * _pullSpeed, 1f)));
                _layers[i].SetPropertyBlock(_block);
            }
        }
    }
}
