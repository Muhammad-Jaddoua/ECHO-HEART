using Echoheart.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.UI
{
    /// <summary>Original heart containers: one container per health point, ten per row.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Merged3Hearts : MaskableGraphic
    {
        private int _current,_maximum,_baseMaximum;
        private float _changed;
        private int _lostFrom;
        private bool _motion;
        public void Observe(int current,int maximum)
        {
            if(_baseMaximum==0)_baseMaximum=maximum;
            if(current<_current){_lostFrom=_current;_changed=Time.unscaledTime;}
            _current=Mathf.Clamp(current,0,maximum);_maximum=Mathf.Max(1,maximum);SetVerticesDirty();
        }
        public void Tick(bool reduceMotion){_motion=!reduceMotion&&(Merged3Options.Current==null||Merged3Options.Current.HeartPulse);SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();Rect r=GetPixelAdjustedRect();int rows=Merged3Rules.HeartRows(_maximum);
            float cell=Mathf.Min(r.width/10f,r.height/rows),size=cell*.92f;
            for(int i=0;i<_maximum;i++)
            {
                Vector2 centre=new Vector2(r.xMin+(i%10+.5f)*cell,r.yMax-(i/10+.5f)*cell);
                bool full=i<_current;Color fill=full?new Color(1,.27f,.36f):new Color(.12f,.1f,.14f);
                if(!full&&i<_lostFrom&&Time.unscaledTime-_changed<.55f)fill=Color.Lerp(fill,new Color(1,.77f,.40f),1-(Time.unscaledTime-_changed)/.55f);
                float scale=full&&_current<=2&&_motion?1+.065f*Mathf.Sin(Time.unscaledTime*6):1;
                // A dark rim keeps each heart readable on snow and sky, with no panel behind them.
                Heart(vh,centre+new Vector2(0,-size*.05f),size*1.12f*scale,new Color(0,0,0,.45f));
                Heart(vh,centre,size*1.04f*scale,new Color(.07f,.03f,.05f));
                Heart(vh,centre,size*.9f*scale,i>=_baseMaximum?new Color(.98f,.8f,.38f):full?new Color(.74f,.13f,.24f):new Color(.45f,.45f,.5f));
                Heart(vh,centre,size*.72f*scale,fill);
                if(full)Heart(vh,centre+new Vector2(-size*.12f,size*.13f),size*.18f,new Color(1,.74f,.73f));
            }
        }
        private static void Heart(VertexHelper vh,Vector2 c,float size,Color tint)
        {
            Vector2[] points={new Vector2(0,-.48f),new Vector2(-.48f,.04f),new Vector2(-.48f,.27f),new Vector2(-.27f,.43f),new Vector2(-.10f,.38f),new Vector2(0,.24f),new Vector2(.10f,.38f),new Vector2(.27f,.43f),new Vector2(.48f,.27f),new Vector2(.48f,.04f)};
            for(int i=0;i<points.Length;i++){int n=vh.currentVertCount;vh.AddVert(c,tint,Vector2.zero);vh.AddVert(c+points[i]*size,tint,Vector2.zero);vh.AddVert(c+points[(i+1)%points.Length]*size,tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
        }
    }
}
