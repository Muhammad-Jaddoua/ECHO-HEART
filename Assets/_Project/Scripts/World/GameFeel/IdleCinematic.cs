using System.Collections.Generic;
using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.Player;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Echoheart.World
{
    /// <summary>
    /// Leave the controls alone for a while and the view becomes a slow painting: the HUD steps aside, the camera
    /// drifts around the spirit with a soft background and thin cinema bars. Any input or a hit brings play back.
    /// </summary>
    public sealed class IdleCinematic : MonoBehaviour
    {
        [SerializeField, Min(3f)] private float _delay = 14f;
        [SerializeField] private float _degreesPerSecond = 4.5f;
        [SerializeField] private Vector2 _distance = new Vector2(6f, 9.5f);
        [SerializeField] private Vector2 _height = new Vector2(1.2f, 2.8f);
        [SerializeField, Range(20f, 70f)] private float _fieldOfView = 42f;
        [SerializeField, Range(0f, 0.2f)] private float _barHeight = 0.085f;

        private readonly List<Canvas> _hidden = new List<Canvas>();
        private PlayerMotor _player;
        private Health _health;
        private CinemachineCamera _view;
        private CinemachineBrain _brain;
        private CinemachineBlendDefinition _usualBlend;
        private Volume _volume;
        private DepthOfField _focus;
        private Canvas _canvas;
        private RectTransform _top, _bottom;
        private GameState _state = GameState.Title;
        private bool _fight, _active;
        private float _quiet, _time, _yaw, _reach, _shown, _restoreBlendAt = -1f;

        public bool Active => _active;

        private void OnEnable()
        {
            GameEvents.StateChanged += HandleState;
            GameEvents.BossEncounterStarted += HandleFightStarted;
            GameEvents.BossDefeated += HandleFightEnded;
            GameEvents.RetryRequested += HandleRetry;
        }

        private void OnDisable()
        {
            GameEvents.StateChanged -= HandleState;
            GameEvents.BossEncounterStarted -= HandleFightStarted;
            GameEvents.BossDefeated -= HandleFightEnded;
            GameEvents.RetryRequested -= HandleRetry;
            if (_health != null) _health.Damaged -= HandleDamaged;
            _health = null;
            _player = null;
            Leave();
            RestoreBlend();
        }

        private void HandleState(GameState state)
        {
            _state = state;
            if (state != GameState.Playing) Leave();
            if (state == GameState.Title) _fight = false;
        }

        private void HandleFightStarted() { _fight = true; Leave(); }
        private void HandleFightEnded() => _fight = false;
        private void HandleRetry(RetryScope scope) { _fight = false; Leave(); }
        private void HandleDamaged(DamageInfo info) => Leave();

        private void Start()
        {
            var cameraObject = new GameObject("Idle camera");
            cameraObject.transform.SetParent(transform, false);
            cameraObject.SetActive(false);
            _view = cameraObject.AddComponent<CinemachineCamera>();
            _view.Priority = 50;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _focus = profile.Add<DepthOfField>(true);
            _focus.mode.value = DepthOfFieldMode.Gaussian;
            _focus.gaussianMaxRadius.value = 1f;
            _volume = gameObject.AddComponent<Volume>();
            _volume.priority = 100f;
            _volume.weight = 0f;
            _volume.sharedProfile = profile;

            var bars = new GameObject("Cinema bars", typeof(Canvas));
            bars.transform.SetParent(transform, false);
            _canvas = bars.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 200;
            _canvas.enabled = false;
            _top = Bar(bars.transform, 1f);
            _bottom = Bar(bars.transform, 0f);
        }

        private static RectTransform Bar(Transform parent, float edge)
        {
            var go = new GameObject("Bar", typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0f, edge);
            rect.anchorMax = new Vector2(1f, edge);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static bool AnyInput()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.isPressed) return true;
            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.isPressed ||
                                  mouse.rightButton.isPressed || mouse.scroll.ReadValue().sqrMagnitude > 0.01f)) return true;
            Gamepad pad = Gamepad.current;
            if (pad == null) return false;
            if (pad.leftStick.ReadValue().sqrMagnitude > 0.04f || pad.rightStick.ReadValue().sqrMagnitude > 0.04f) return true;
            foreach (InputControl control in pad.allControls)
                if (control is ButtonControl button && !button.synthetic && button.isPressed) return true;
            return false;
        }

        private void Update()
        {
            if (_player == null)
            {
                _player = FindFirstObjectByType<PlayerMotor>();
                if (_player != null)
                {
                    _health = _player.GetComponent<Health>();
                    if (_health != null) _health.Damaged += HandleDamaged;
                }
            }

            bool calm = _player != null && _state == GameState.Playing && !_fight && !AnyInput();
            _quiet = calm ? _quiet + Time.unscaledDeltaTime : 0f;
            if (!calm) Leave();
            else if (!_active && _quiet >= _delay) Enter();

            if (_restoreBlendAt >= 0f && Time.unscaledTime >= _restoreBlendAt) RestoreBlend();
            Fade();
        }

        private void Enter()
        {
            Camera main = Camera.main;
            if (_view == null || main == null) return;
            RestoreBlend();
            _brain = main.GetComponent<CinemachineBrain>();
            if (_brain != null)
            {
                _usualBlend = _brain.DefaultBlend;
                _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 2.5f);
            }
            _active = true;
            _time = 0f;
            _yaw = main.transform.eulerAngles.y;
            _reach = Vector3.Distance(main.transform.position, _player.transform.position);
            _view.Lens = LensSettings.FromCamera(main);
            _view.Lens.FieldOfView = _fieldOfView;
            Frame(0f);
            _view.gameObject.SetActive(true);

            _hidden.Clear();
            foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
            {
                if (canvas == _canvas || !canvas.enabled || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
                canvas.enabled = false;
                _hidden.Add(canvas);
            }
            _canvas.enabled = true;
        }

        private void Leave()
        {
            _quiet = 0f;
            if (!_active) return;
            _active = false;
            foreach (Canvas canvas in _hidden)
                if (canvas != null) canvas.enabled = true;
            _hidden.Clear();
            // Come back quicker than we left, so control never feels delayed.
            if (_brain != null)
            {
                _brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.45f);
                _restoreBlendAt = Time.unscaledTime + 0.6f;
            }
            if (_view != null) _view.gameObject.SetActive(false);
        }

        private void RestoreBlend()
        {
            if (_restoreBlendAt < 0f) return;
            _restoreBlendAt = -1f;
            if (_brain != null) _brain.DefaultBlend = _usualBlend;
        }

        private void Fade()
        {
            if (_volume == null) return;
            _shown = Mathf.MoveTowards(_shown, _active ? 1f : 0f, Time.unscaledDeltaTime * (_active ? 0.5f : 3f));
            _volume.weight = _shown;
            _canvas.enabled = _shown > 0f;
            float pixels = _barHeight * Screen.height * Mathf.SmoothStep(0f, 1f, _shown) / Mathf.Max(0.01f, _canvas.scaleFactor);
            _top.offsetMin = new Vector2(0f, -pixels);
            _bottom.offsetMax = new Vector2(0f, pixels);
        }

        private void LateUpdate()
        {
            if (_active && _player != null) Frame(Time.deltaTime);
        }

        // One slow orbit that breathes in and out, and never lets a wall or trunk sit between camera and spirit.
        private void Frame(float step)
        {
            _time += step;
            Vector3 target = _player.transform.position + Vector3.up * 1.0f;
            float distance = Mathf.Lerp(_distance.x, _distance.y, 0.5f + 0.5f * Mathf.Sin(_time * 0.13f));
            float height = Mathf.Lerp(_height.x, _height.y, 0.5f + 0.5f * Mathf.Sin(_time * 0.09f + 4.2f));
            Vector3 offset = Quaternion.Euler(0f, _yaw + _time * _degreesPerSecond, 0f) * new Vector3(0f, 0f, -distance) + Vector3.up * height;
            float wanted = offset.magnitude;
            Vector3 direction = offset / wanted;
            if (Physics.SphereCast(target, 0.35f, direction, out RaycastHit hit, wanted, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
                wanted = Mathf.Max(3.5f, hit.distance);
            // Pull in at once, ease back out.
            _reach = step <= 0f || wanted < _reach ? wanted : Mathf.MoveTowards(_reach, wanted, step * 1.5f);
            Vector3 eye = target + direction * _reach;
            if (Physics.Raycast(eye + Vector3.up * 3f, Vector3.down, out RaycastHit floor, 3.6f, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
                eye.y = Mathf.Max(eye.y, floor.point.y + 0.6f);
            // Aim just above the head so sky shares the picture and the spirit stays whole between the bars.
            Vector3 aim = target + Vector3.up * 0.35f;
            _view.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(aim - eye));
            _focus.gaussianStart.value = _reach + 6f;
            _focus.gaussianEnd.value = _reach + 55f;
        }

        private void OnDestroy()
        {
            if (_volume != null && _volume.sharedProfile != null) Destroy(_volume.sharedProfile);
        }
    }
}
