using UnityEngine;

namespace Echoheart.AI
{
    /// <summary>
    /// The ground line that warns of a boss charge: it follows the player while the boss aims, then holds still and
    /// turns bright, which is the moment to sidestep. One look for every boss, so the warning always reads the same.
    /// Added by BossBrain when its definition allows charging; the material lives in Resources so builds include it.
    /// </summary>
    public sealed class BossChargeWarning : MonoBehaviour
    {
        private const string MaterialPath = "Merged5/ChargeLine";
        private const float Lift = 0.14f;

        // Low alpha on purpose: the strip is as wide as the charge, so a solid colour covers a lot of the arena floor. The
        // slam warning is a thin translucent line; this keeps the same faint, see-the-ground-through-it look.
        private static readonly Color Aiming = new Color(0.8f, 0.14f, 0.08f, 0.16f);
        private static readonly Color Locked = new Color(1f, 0.4f, 0.12f, 0.34f);

        private BossBrain _brain;
        private LineRenderer _line;
        private Material _material;

        private void Awake()
        {
            _brain = GetComponent<BossBrain>();
            Material template = Resources.Load<Material>(MaterialPath);
            if (template == null) { Debug.LogWarning("Charge warning material is missing from Resources/" + MaterialPath, this); enabled = false; return; }
            _material = new Material(template);
            // A flat strip lying on the ground, facing up.
            var child = new GameObject("Charge warning");
            child.transform.SetParent(transform, false);
            child.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            _line = child.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.alignment = LineAlignment.TransformZ;
            _line.positionCount = 2;
            _line.sharedMaterial = _material;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.enabled = false;
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
        }

        private void LateUpdate()
        {
            bool show = _brain.CurrentAttack == BossBrain.AttackKind.Charge && _brain.Current == BossBrain.State.Telegraph;
            _line.enabled = show;
            if (!show) return;

            Vector3 direction = _brain.ChargeDirection;
            Vector3 start = transform.position + direction * 1.2f + Vector3.up * Lift;
            Vector3 end = start + direction * _brain.Definition.ChargeDistance;
            _line.SetPosition(0, start);
            _line.SetPosition(1, end);
            _line.widthMultiplier = _brain.Definition.ChargeHitRadius * 2f;
            Color color = _brain.ChargeLocked ? Locked : Color.Lerp(Aiming, Locked, 0.25f + 0.25f * Mathf.Sin(Time.time * 18f));
            _material.SetColor("_BaseColor", color);
        }
    }
}
