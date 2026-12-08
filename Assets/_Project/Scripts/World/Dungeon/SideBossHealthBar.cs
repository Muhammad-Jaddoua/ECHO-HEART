using Echoheart.AI;
using Echoheart.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.World
{
    /// <summary>
    /// Health bar for a side boss (BossBrain with Is Main Boss off). The team HUD's bar belongs to the Corrupted
    /// Guardian and listens to the global boss events, which a side boss never raises, so this one listens to its
    /// own boss only. It builds its own overlay canvas (same look as the HUD) under the menus, and shows only while
    /// that fight is on, the game is being played and the player is near the boss.
    /// </summary>
    public sealed class SideBossHealthBar : MonoBehaviour
    {
        private const float BarWidth = 536f;

        [SerializeField] private BossBrain _boss;
        [SerializeField] private string _title = "FIRE BOSS";
        [SerializeField] private Color _fillColor = new Color(1f, 0.45f, 0.15f);
        [Tooltip("Hidden when the camera is farther than this from the boss (the player left the dungeon).")]
        [SerializeField, Min(1f)] private float _hideDistance = 60f;
        [SerializeField, Min(0f)] private float _hideDelayAfterDefeat = 1.2f;

        // The HUD palette (UiFactoryV17), so the two bars look like one family.
        private static readonly Color Panel = new Color(.025f, .09f, .08f, .96f);
        private static readonly Color Cream = new Color(.96f, .94f, .86f);
        private static readonly Color Muted = new Color(.63f, .77f, .71f);
        private static readonly Color Track = new Color(.20f, .18f, .24f);
        private static readonly Color Trail = new Color(.93f, .78f, .45f, .65f);

        private GameObject _root;
        private RectTransform _fill;
        private RectTransform _trail;
        private Text _numbers;

        private bool _fightOn;
        private bool _playing = true;
        private float _hideAt = -1f;
        private float _shown = 1f;
        private float _trailShown = 1f;
        private float _target = 1f;

        private void Awake()
        {
            Build();
            _root.SetActive(false);
        }

        private void OnEnable()
        {
            if (_boss != null)
            {
                _boss.EncounterStarted += HandleStarted;
                _boss.HealthChanged += HandleHealth;
                _boss.Defeated += HandleDefeated;
            }
            GameEvents.PlayerDied += HandleEnd;
            GameEvents.RetryRequested += HandleRetry;
            GameEvents.StateChanged += HandleState;
        }

        private void OnDisable()
        {
            if (_boss != null)
            {
                _boss.EncounterStarted -= HandleStarted;
                _boss.HealthChanged -= HandleHealth;
                _boss.Defeated -= HandleDefeated;
            }
            GameEvents.PlayerDied -= HandleEnd;
            GameEvents.RetryRequested -= HandleRetry;
            GameEvents.StateChanged -= HandleState;
        }

        private void HandleStarted()
        {
            _fightOn = true;
            _hideAt = -1f;
        }

        private void HandleHealth(int current, int max)
        {
            _target = max > 0 ? Mathf.Clamp01((float)current / max) : 0f;
            if (_target > _shown) _shown = _trailShown = _target; // a reset snaps up, damage eases down
            _numbers.text = current + " / " + max;
        }

        private void HandleDefeated() => _hideAt = Time.unscaledTime + _hideDelayAfterDefeat;

        private void HandleEnd()
        {
            _fightOn = false;
            _hideAt = -1f;
        }

        private void HandleRetry(RetryScope scope) => HandleEnd();

        private void HandleState(GameState state)
        {
            _playing = state == GameState.Playing;
            if (state == GameState.Title) HandleEnd();
        }

        private void Update()
        {
            if (_hideAt >= 0f && Time.unscaledTime >= _hideAt) HandleEnd();

            bool near = _boss != null && Camera.main != null &&
                        Vector3.Distance(Camera.main.transform.position, _boss.transform.position) <= _hideDistance;
            bool visible = _fightOn && _playing && near;
            if (_root.activeSelf != visible) _root.SetActive(visible);
            if (!visible) return;

            // Unscaled, so the bar still settles during hit-stop.
            _shown = Mathf.MoveTowards(_shown, _target, Time.unscaledDeltaTime * 2.5f);
            _trailShown = Mathf.MoveTowards(_trailShown, _shown, Time.unscaledDeltaTime * 0.6f);
            _fill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, BarWidth * _shown);
            _trail.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, BarWidth * _trailShown);
        }

        private void Build()
        {
            var canvasGo = new GameObject("SideBossBarCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90; // under the menus (100), so pause and death screens cover it
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            _root = Box("Panel", canvasGo.transform, new Vector2(.5f, 1f), new Vector2(0, -24), new Vector2(580, 82), Panel).gameObject;
            Label("Title", _root.transform, _title, new Vector2(22, -13), new Vector2(430, 27), 19, Cream, FontStyle.Bold, TextAnchor.UpperLeft, font);
            _numbers = Label("Numbers", _root.transform, "", new Vector2(446, -13), new Vector2(112, 27), 18, Muted, FontStyle.Normal, TextAnchor.UpperRight, font);

            RectTransform track = Box("Track", _root.transform, new Vector2(0, 1), new Vector2(22, -53), new Vector2(BarWidth, 10), Track);
            track.pivot = new Vector2(0, 1);
            track.anchoredPosition = new Vector2(22, -53);
            _trail = Box("RecentLoss", track, new Vector2(0, 1), Vector2.zero, new Vector2(BarWidth, 10), Trail);
            _trail.pivot = new Vector2(0, 1);
            _fill = Box("Fill", track, new Vector2(0, 1), Vector2.zero, new Vector2(BarWidth, 10), _fillColor);
            _fill.pivot = new Vector2(0, 1);
        }

        private static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rt;
        }

        private static Text Label(string name, Transform parent, string value, Vector2 pos, Vector2 size, int fontSize,
            Color color, FontStyle style, TextAnchor align, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.color = color;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }
    }
}
