using Echoheart.Core;
using UnityEngine;

namespace Echoheart.AI
{
    public enum BossElement { Stone, Fire, Ice, Celestial }

    /// <summary>
    /// Gives a boss its element. When the slam lands this raises the matching ground effect over the hit area, and
    /// the boss's shots read the element from here. Looks only: damage, timing and range stay in BossBrain.
    /// </summary>
    [RequireComponent(typeof(BossBrain))]
    public sealed class BossElementEffects : MonoBehaviour
    {
        [SerializeField] private BossElement _element;
        [Header("Materials")]
        [Tooltip("Lit surface for rocks, ice and plates.")]
        [SerializeField] private Material _solid;
        [Tooltip("Additive glow for cracks and ripples.")]
        [SerializeField] private Material _glow;
        [Tooltip("Alpha-blended decal for dark cracks and frost.")]
        [SerializeField] private Material _decal;
        [SerializeField] private Material _spark;
        [SerializeField] private Material _puff;

        private BossBrain _brain;
        private BossBrain.State _last;

        public BossElement Element => _element;
        public Material Solid => _solid;
        public Material Glow => _glow;
        public Material Decal => _decal;
        public Material Spark => _spark;
        public Material Puff => _puff;

        private void Awake() => _brain = GetComponent<BossBrain>();
        private void OnEnable() => _last = _brain.Current;

        private void Update()
        {
            BossBrain.State now = _brain.Current;
            if (now == _last) return;
            _last = now;
            // Attack is entered once per attack, so one slam raises exactly one effect.
            if (now == BossBrain.State.Attack && _brain.CurrentAttack == BossBrain.AttackKind.Slam) Slam();
        }

        /// <summary>Raises the ground effect for this element over the slam area.</summary>
        public void Slam()
        {
            if (_solid == null || _glow == null || _decal == null || _brain == null || _brain.Definition == null) return;
            Vector3 centre = transform.position;
            if (Physics.Raycast(centre + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 12f, 1 << Layers.Environment, QueryTriggerInteraction.Ignore))
                centre = ground.point;
            var effect = new GameObject(_element + " slam");
            effect.transform.position = centre;
            effect.AddComponent<ElementSlam>().Begin(this, _brain.Definition.SlamRadius);
        }
    }
}
