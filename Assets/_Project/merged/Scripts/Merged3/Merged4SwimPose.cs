using Echoheart.Player;
using UnityEngine;

namespace Echoheart.World
{
    /// <summary>
    /// A swim animation made in code, since the character pack has none: a front crawl while moving
    /// (faster when sprinting) and treading water while still. It is laid over the animator's pose after
    /// it has run, and leaves the arms alone while they are attacking or inhaling.
    /// </summary>
    public sealed class Merged4SwimPose : MonoBehaviour
    {
        [SerializeField] private PlayerMotor _motor;
        [SerializeField] private PlayerVisual _visual;

        private readonly Transform[] _upperArm = new Transform[2], _lowerArm = new Transform[2], _hand = new Transform[2];
        private readonly Transform[] _upperLeg = new Transform[2], _lowerLeg = new Transform[2], _foot = new Transform[2];
        private float _blend, _arms, _phase;

        /// <summary>True when the skeleton was found, for tests.</summary>
        public bool Ready => _upperArm[0] != null && _upperArm[1] != null && _upperLeg[0] != null && _upperLeg[1] != null;

        private void Start()
        {
            foreach (Transform bone in _visual.GetComponentsInChildren<Transform>(true))
            {
                string name = bone.name.ToLowerInvariant();
                int side = name.EndsWith(".l") ? 0 : name.EndsWith(".r") ? 1 : -1;
                if (side < 0) continue;
                string part = name.Substring(0, name.Length - 2);
                if (part == "upperarm") _upperArm[side] = bone;
                else if (part == "lowerarm") _lowerArm[side] = bone;
                else if (part == "hand" || part == "wrist") _hand[side] = _hand[side] != null ? _hand[side] : bone;
                else if (part == "upperleg") _upperLeg[side] = bone;
                else if (part == "lowerleg") _lowerLeg[side] = bone;
                else if (part == "foot") _foot[side] = bone;
            }
        }

        private void LateUpdate()
        {
            if (_motor == null || _visual == null || !Ready) return;
            float dt = Time.deltaTime;
            _blend = Mathf.MoveTowards(_blend, _motor.IsSwimming ? 1f : 0f, dt / 0.25f);
            _arms = Mathf.MoveTowards(_arms, _visual.ArmsBusy ? 0f : 1f, dt / 0.12f);
            if (_blend <= 0f) return;

            bool stroking = _motor.NormalizedSpeed > 0.15f;
            float rate = _motor.IsSwimSprinting ? 1.7f : stroking ? 1.05f : 0.55f;
            _phase = Mathf.Repeat(_phase + dt * rate * Mathf.PI * 2f, Mathf.PI * 2f);
            Transform body = _motor.transform;

            for (int side = 0; side < 2; side++)
            {
                float out_ = side == 0 ? -1f : 1f;
                float arm = _phase + side * Mathf.PI;
                Vector3 reach, bend, thigh, shin;
                if (stroking)
                {
                    // Front crawl: reach forward, pull back underwater, bring the arm over the top.
                    reach = new Vector3(out_ * 1.1f, 0.2f - Mathf.Sin(arm), Mathf.Cos(arm));
                    bend = new Vector3(out_ * 0.75f, 0.25f - Mathf.Sin(arm - 0.5f), Mathf.Cos(arm - 0.5f));
                    float kick = Mathf.Sin(_phase * 3f + side * Mathf.PI);
                    thigh = new Vector3(out_ * 0.12f, -0.35f + kick * 0.4f, -1f);
                    shin = new Vector3(out_ * 0.12f, -0.35f - kick * 0.15f, -1f);
                }
                else
                {
                    // Treading water: arms sculling out to the sides, legs pedalling.
                    reach = new Vector3(out_, -0.15f + Mathf.Sin(_phase * 2f) * 0.15f, 0.35f + Mathf.Cos(_phase * 2f) * 0.35f);
                    bend = new Vector3(out_ * 0.6f, -0.1f, 0.8f);
                    float pedal = Mathf.Sin(_phase * 2f + side * Mathf.PI);
                    thigh = new Vector3(out_ * 0.25f, -1f, 0.25f + pedal * 0.45f);
                    shin = new Vector3(out_ * 0.15f, -1f, -0.35f + pedal * 0.25f);
                }
                Aim(_upperArm[side], _lowerArm[side], body.TransformDirection(reach), _blend * _arms);
                Aim(_lowerArm[side], _hand[side], body.TransformDirection(bend), _blend * _arms);
                Aim(_upperLeg[side], _lowerLeg[side], body.TransformDirection(thigh), _blend);
                Aim(_lowerLeg[side], _foot[side], body.TransformDirection(shin), _blend);
            }
        }

        // Turns a bone so that it points from itself to its child along the wanted direction.
        private static void Aim(Transform bone, Transform child, Vector3 wanted, float weight)
        {
            if (bone == null || child == null || weight <= 0f) return;
            Vector3 now = child.position - bone.position;
            if (now.sqrMagnitude < 1e-6f) return;
            Quaternion turn = Quaternion.FromToRotation(now, wanted);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * bone.rotation;
        }
    }
}
