using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.UI
{
    /// <summary>
    /// The Island Heart on the HUD: an anatomical heart whose four chambers start empty, fill with a guardian's echo
    /// when it is collected, and come alive once that echo has been set into the lake gate. Upper chambers are Stone
    /// and Cinder, lower ones Frost and Aether. Every layer is a full-size picture in Resources/Merged4/Echo.
    /// </summary>
    public sealed class Merged4EchoHeart
    {
        public enum Piece { Empty, Collected, Restored }

        public static readonly string[] Names = { "STONE", "CINDER", "FROST", "AETHER" };
        private const float Shown = 256f, Left = 40f;
        private static readonly string[] Files = { "stone", "cinder", "frost", "aether" };
        // Middle of each chamber in the picture (from the left, from the top), so a piece grows around itself.
        private static readonly Vector2[] Middle =
            { new Vector2(0.347f, 0.462f), new Vector2(0.672f, 0.397f), new Vector2(0.467f, 0.720f), new Vector2(0.728f, 0.668f) };
        // Where each name sits: left of the two left chambers, right of the two right ones.
        private static readonly Vector2[] Name =
            { new Vector2(-6f, -102f), new Vector2(286f, -92f), new Vector2(-6f, -190f), new Vector2(276f, -179f) };

        private readonly RawImage _frame;
        private readonly RawImage[] _art = new RawImage[4], _glow = new RawImage[4];
        private readonly Text[] _labels = new Text[4];
        private readonly Piece[] _state = new Piece[4];
        private readonly float[] _changed = { -9f, -9f, -9f, -9f };

        public Merged4EchoHeart(UiFactoryMerged3 ui, RectTransform root)
        {
            _frame = Layer(ui, root, "Echo heart frame", new Vector2(0.5f, 0.5f), Load("frame"));
            for (int i = 0; i < 4; i++) _glow[i] = Layer(ui, root, "Echo glow " + i, Pivot(i), Load(Files[i] + "_glow"));
            for (int i = 0; i < 4; i++) _art[i] = Layer(ui, root, "Echo piece " + i, Pivot(i), null);
            for (int i = 0; i < 4; i++)
            {
                var label = ui.Label(root, Names[i], Name[i].x, Name[i].y, 84f, 24f, 17, UiFactoryMerged3.Cream, true,
                    i % 2 == 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
                var shadow = label.gameObject.AddComponent<Outline>();
                shadow.effectColor = new Color(0.02f, 0.03f, 0.05f, 0.95f);
                shadow.effectDistance = new Vector2(1.6f, -1.6f);
                _labels[i] = label;
                Paint(i);
            }
        }

        public void Set(int index, Piece state)
        {
            if (_state[index] == state) return;
            if (state > _state[index]) _changed[index] = Time.unscaledTime;
            _state[index] = state;
            Paint(index);
        }

        public void Tick(bool reduceMotion)
        {
            for (int i = 0; i < 4; i++)
            {
                float since = Time.unscaledTime - _changed[i];
                float pop = !reduceMotion && since < 0.6f ? Mathf.Sin(since / 0.6f * Mathf.PI) * 0.22f : 0f;
                bool alive = _state[i] == Piece.Restored;
                float beat = alive && !reduceMotion ? Beat(i < 2, Time.unscaledTime) : 0f;
                _art[i].rectTransform.localScale = Vector3.one * (1f + pop + beat * (i < 2 ? 0.09f : 0.12f));
                if (!alive) continue;
                Color tint = Merged3Minimap.BossColor(i);
                tint.a = 0.4f + beat * 0.6f;
                _glow[i].color = tint;
                _glow[i].rectTransform.localScale = Vector3.one * (1.02f + beat * 0.16f);
            }
        }

        // A real heartbeat: both upper chambers (atria) squeeze together, a moment later both lower ones
        // (ventricles) squeeze together and harder, then everything rests. "lub-dub ... lub-dub".
        private const float CycleSeconds = 1.15f;

        private static float Beat(bool atrium, float time)
        {
            float into = Mathf.Repeat(time, CycleSeconds) - (atrium ? 0f : 0.24f);
            float length = atrium ? 0.18f : 0.28f;
            return into >= 0f && into < length ? Mathf.Sin(into / length * Mathf.PI) : 0f;
        }

        private void Paint(int i)
        {
            Piece state = _state[i];
            _art[i].texture = Load(Files[i] + (state == Piece.Empty ? "_empty" : state == Piece.Collected ? "_on" : "_active"));
            _glow[i].gameObject.SetActive(state == Piece.Restored);
            _labels[i].color = state == Piece.Empty ? new Color(0.82f, 0.85f, 0.86f, 0.75f)
                : Color.Lerp(Merged3Minimap.BossColor(i), Color.white, 0.15f);
            // With all four back in the gate the whole heart takes its colour again.
            bool whole = true;
            for (int k = 0; k < 4; k++) whole &= _state[k] == Piece.Restored;
            _frame.texture = Load(whole ? "frame_alive" : "frame");
        }

        private static Vector2 Pivot(int i) => new Vector2(Middle[i].x, 1f - Middle[i].y);

        private static Texture2D Load(string file) => Resources.Load<Texture2D>("Merged4/Echo/" + file);

        private static RawImage Layer(UiFactoryMerged3 ui, RectTransform root, string name, Vector2 pivot, Texture2D texture)
        {
            var rect = ui.Rect(name, root, 0f, 0f, Shown, Shown);
            rect.pivot = pivot;
            rect.anchoredPosition = new Vector2(Left + pivot.x * Shown, -(1f - pivot.y) * Shown);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }
    }
}
