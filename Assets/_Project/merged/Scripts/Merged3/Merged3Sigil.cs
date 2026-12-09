using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.UI
{
    /// <summary>Original, resolution-independent Echoheart branding and power icons.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Merged3Sigil : MaskableGraphic
    {
        public enum Mark { EchoHeart, Ice, Sword, Fire, Relic }
        public Mark Kind { get; set; }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Kind == Mark.Ice)
            {
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3;
                    Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    Vector2 n = new Vector2(-d.y, d.x);
                    Line(vh, Vector2.one * .5f, Vector2.one * .5f + d * .43f, .045f, color);
                    Vector2 branch = Vector2.one * .5f + d * .27f;
                    Line(vh, branch, branch - d * .10f + n * .11f, .032f, color);
                    Line(vh, branch, branch - d * .10f - n * .11f, .032f, color);
                }
                return;
            }
            if (Kind == Mark.Sword)
            {
                Poly(vh, new[] { new Vector2(.23f,.10f), new Vector2(.34f,.14f), new Vector2(.84f,.79f), new Vector2(.85f,.94f), new Vector2(.69f,.89f), new Vector2(.22f,.27f) }, color);
                Line(vh, new Vector2(.15f,.36f), new Vector2(.48f,.13f), .07f, color); return;
            }
            if (Kind == Mark.Fire)
            {
                Poly(vh, new[] { new Vector2(.48f,.06f), new Vector2(.16f,.27f), new Vector2(.23f,.62f), new Vector2(.40f,.49f), new Vector2(.61f,.96f), new Vector2(.84f,.50f), new Vector2(.76f,.21f) }, color); return;
            }
            if (Kind == Mark.Relic)
            {
                Poly(vh, new[] { new Vector2(.5f,.05f), new Vector2(.82f,.5f), new Vector2(.5f,.95f), new Vector2(.18f,.5f) }, color); return;
            }
            Color mint = new Color(.43f,.94f,.81f)*color, blue = new Color(.27f,.65f,.79f)*color, gold = new Color(.96f,.81f,.51f)*color;
            Vector2 bottom = new Vector2(.5f,.12f), centre = new Vector2(.5f,.48f);
            Triangle(vh, bottom, new Vector2(.12f,.58f), centre, blue);
            Triangle(vh, bottom, centre, new Vector2(.88f,.58f), mint);
            Poly(vh, new[] { new Vector2(.12f,.58f), new Vector2(.24f,.80f), new Vector2(.39f,.83f), new Vector2(.5f,.69f), centre }, mint);
            Poly(vh, new[] { centre, new Vector2(.5f,.69f), new Vector2(.61f,.83f), new Vector2(.76f,.80f), new Vector2(.88f,.58f) }, gold);
            for (int i = 0; i < 42; i++)
            {
                float a = (-.18f + i / 41f * 1.30f) * Mathf.PI;
                float b = (-.18f + (i + 1) / 41f * 1.30f) * Mathf.PI;
                Vector2 p = new Vector2(.5f + .47f * Mathf.Cos(a), .51f + .44f * Mathf.Sin(a));
                Vector2 q = new Vector2(.5f + .47f * Mathf.Cos(b), .51f + .44f * Mathf.Sin(b));
                Line(vh, p, q, .012f, new Color(gold.r, gold.g, gold.b, .65f));
            }
            Poly(vh, new[] { new Vector2(.88f,.87f), new Vector2(.91f,.94f), new Vector2(.94f,.87f), new Vector2(.91f,.80f) }, gold);
            // Four orbiting echoes frame the split heart, linking the mark to the four guardians.
            Color[] echoes={gold,new Color(1,.46f,.34f)*color,new Color(.49f,.86f,1)*color,new Color(.77f,.65f,1)*color};
            for(int i=0;i<4;i++)
            {
                float a=(.15f+i*.5f)*Mathf.PI;Vector2 p=new Vector2(.5f+Mathf.Cos(a)*.44f,.5f+Mathf.Sin(a)*.44f);
                Poly(vh,new[]{p+new Vector2(0,.032f),p+new Vector2(.022f,0),p-new Vector2(0,.032f),p-new Vector2(.022f,0)},echoes[i]);
            }
        }
        private Vector2 P(Vector2 p) { Rect r = GetPixelAdjustedRect(); return new Vector2(r.xMin + p.x * r.width, r.yMin + p.y * r.height); }
        private void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color tint)
        { int n = vh.currentVertCount; vh.AddVert(P(a),tint,Vector2.zero); vh.AddVert(P(b),tint,Vector2.zero); vh.AddVert(P(c),tint,Vector2.zero); vh.AddTriangle(n,n+1,n+2); }
        private void Poly(VertexHelper vh, Vector2[] points, Color tint)
        { for (int i = 1; i < points.Length - 1; i++) Triangle(vh, points[0], points[i], points[i+1], tint); }
        private void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color tint)
        { Vector2 d = b-a, n = new Vector2(-d.y,d.x).normalized*width*.5f; Poly(vh,new[]{a+n,b+n,b-n,a-n},tint); }
    }
}
