using System;
using System.Collections;
using System.Collections.Generic;
using Echoheart.AI;
using Echoheart.Combat;
using Echoheart.Core;
using Echoheart.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.World
{
    /// <summary>
    /// Every boss leaves a piece of the Echo Heart and +1 max health. The side bosses report through their own
    /// Defeated event; the final boss only raises the global one. Each source pays out once per run (a side boss that
    /// is beaten stays beaten, but the guard keeps a double event from paying twice), and a new game takes it all back.
    /// Shows a small counter under the held-power panel while playing.
    /// </summary>
    public sealed class EchoHeartPieces : MonoBehaviour, IResettable
    {
        [SerializeField] private BossBrain[] _sideBosses = Array.Empty<BossBrain>();
        [Tooltip("The final boss is spawned at runtime and only raises the global BossDefeated event.")]
        [SerializeField] private bool _countMainBoss = true;
        [SerializeField] private Health _playerHealth;
        [SerializeField] private WorldToastV110 _toast;
        [SerializeField] private Material _shardMaterial;
        [SerializeField, Min(1)] private int _healthPerPiece = 1;

        private static readonly Color Panel = new Color(.025f, .09f, .08f, .96f);
        private static readonly Color Cream = new Color(.96f, .94f, .86f);
        private static readonly Color Muted = new Color(.63f, .77f, .71f);
        private static readonly Color Empty = new Color(.20f, .18f, .24f);
        private static readonly Color Lit = new Color(.80f, .55f, 1f);

        private readonly HashSet<BossBrain> _paidSide = new HashSet<BossBrain>();
        private readonly List<Action> _unsubscribe = new List<Action>();
        private bool _paidMain;
        private int _bonusGiven;
        private bool _playing;

        private GameObject _panel;
        private Text _count;
        private Image[] _pips;

        public int Count { get; private set; }
        public int Total => _sideBosses.Length + (_countMainBoss ? 1 : 0);
        public bool Complete => Count >= Total;
        public event Action<int> Changed;

        private void Awake()
        {
            Build();
            Refresh();
        }

        private void OnEnable()
        {
            foreach (BossBrain boss in _sideBosses)
            {
                if (boss == null) continue;
                BossBrain captured = boss;
                Action handler = () => PaySide(captured);
                captured.Defeated += handler;
                _unsubscribe.Add(() => captured.Defeated -= handler);
            }
            GameEvents.BossDefeated += PayMain;
            GameEvents.StateChanged += HandleState;
        }

        private void OnDisable()
        {
            foreach (Action undo in _unsubscribe) undo();
            _unsubscribe.Clear();
            GameEvents.BossDefeated -= PayMain;
            GameEvents.StateChanged -= HandleState;
        }

        private void PaySide(BossBrain boss)
        {
            if (!_paidSide.Add(boss)) return;
            Pay(boss.transform.position);
        }

        private void PayMain()
        {
            if (!_countMainBoss || _paidMain) return;
            _paidMain = true;
            Vector3 from = _playerHealth != null ? _playerHealth.transform.position + _playerHealth.transform.forward * 4f : transform.position;
            Pay(from);
        }

        private void Pay(Vector3 from)
        {
            Count = Mathf.Min(Count + 1, Total);
            if (_playerHealth != null)
            {
                _playerHealth.SetBonusMax(_playerHealth.BonusMax + _healthPerPiece); // also fills the new point
                _bonusGiven += _healthPerPiece;
            }
            if (_toast != null)
            {
                bool whole = Complete;
                _toast.Show(new ToastNoticeV110("echo:piece:" + Count, ToastKindV110.Objective,
                    whole ? "THE ECHO HEART IS WHOLE" : $"ECHO HEART PIECE {Count} / {Total}",
                    whole ? $"+{_healthPerPiece} max health. The portal in the middle of the lake has awakened."
                          : $"+{_healthPerPiece} max health. {Total - Count} more to find."));
            }
            if (_playerHealth != null) StartCoroutine(FlyShard(from, _playerHealth.transform));
            Refresh();
            Changed?.Invoke(Count);
        }

        public void ResetFor(RetryScope scope)
        {
            if (scope != RetryScope.NewGame) return;
            Count = 0;
            _paidSide.Clear();
            _paidMain = false;
            // Take back only this component's share; other rewards (relics) handle their own.
            if (_playerHealth != null && _bonusGiven > 0) _playerHealth.SetBonusMax(_playerHealth.BonusMax - _bonusGiven);
            _bonusGiven = 0;
            Refresh();
            Changed?.Invoke(Count);
        }

        private void HandleState(GameState state) => _playing = state == GameState.Playing;

        private void Update()
        {
            if (_panel.activeSelf != _playing) _panel.SetActive(_playing);
        }

        // A glowing shard rises from the fallen boss and flies into the player: the reward reads in the world, not only the HUD.
        private IEnumerator FlyShard(Vector3 from, Transform to)
        {
            var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shard.name = "Echo Heart piece";
            Destroy(shard.GetComponent<Collider>());
            if (_shardMaterial != null) shard.GetComponent<Renderer>().sharedMaterial = _shardMaterial;
            shard.transform.localScale = new Vector3(.45f, .7f, .45f);
            var light = shard.AddComponent<Light>();
            light.color = Lit; light.range = 6f; light.intensity = 3f;

            Vector3 start = from + Vector3.up * 1.5f, top = from + Vector3.up * 4f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / .7f)
            {
                shard.transform.position = Vector3.Lerp(start, top, Mathf.SmoothStep(0f, 1f, t));
                shard.transform.rotation = Quaternion.Euler(45f, t * 360f, 45f);
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / .8f)
            {
                if (to == null) break;
                Vector3 target = to.position + Vector3.up;
                shard.transform.position = Vector3.Lerp(top, target, t * t);
                shard.transform.rotation = Quaternion.Euler(45f, 360f + t * 540f, 45f);
                shard.transform.localScale = new Vector3(.45f, .7f, .45f) * (1f - .6f * t);
                yield return null;
            }
            Destroy(shard);
        }

        private void Refresh()
        {
            if (_count == null) return;
            _count.text = Count + " / " + Total;
            for (int i = 0; i < _pips.Length; i++) _pips[i].color = i < Count ? Lit : Empty;
        }

        private void Build()
        {
            var canvasGo = new GameObject("EchoHeartCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90; // under the menus (100)
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Sits under the HUD's held-power panel, matching its width.
            RectTransform panel = Box("Echo Heart", canvasGo.transform, new Vector2(0, 1), new Vector2(29, -280), new Vector2(360, 78), Panel);
            _panel = panel.gameObject;
            Label("Title", panel, "ECHO HEART", new Vector2(22, -12), new Vector2(200, 24), 17, Muted, FontStyle.Bold, TextAnchor.UpperLeft, font);
            _count = Label("Count", panel, "", new Vector2(230, -10), new Vector2(108, 28), 22, Cream, FontStyle.Bold, TextAnchor.UpperRight, font);
            _pips = new Image[Total];
            for (int i = 0; i < Total; i++)
            {
                RectTransform pip = Box("Piece " + (i + 1), panel, new Vector2(0, 1), new Vector2(34 + i * 34, -54), new Vector2(16, 16), Empty);
                pip.localRotation = Quaternion.Euler(0, 0, 45f);
                _pips[i] = pip.GetComponent<Image>();
            }
            _panel.SetActive(false);
        }

        private static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(.5f, .5f); // centre pivot so a pip can turn into a diamond; pos is still the top-left corner
            rt.anchoredPosition = pos + new Vector2(size.x * .5f, -size.y * .5f);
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
