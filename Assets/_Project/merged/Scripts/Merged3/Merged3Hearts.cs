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
            float cell=Mathf.Min(r.width/10f,r.height/rows),size=cell*.76f;
            for(int i=0;i<_maximum;i++)
            {
                Vector2 centre=new Vector2(r.xMin+(i%10+.5f)*cell,r.yMax-(i/10+.5f)*cell);
                bool full=i<_current;Color fill=full?new Color(1,.34f,.40f):new Color(.16f,.19f,.24f);
                if(!full&&i<_lostFrom&&Time.unscaledTime-_changed<.55f)fill=Color.Lerp(fill,new Color(1,.77f,.40f),1-(Time.unscaledTime-_changed)/.55f);
                float scale=full&&_current<=2&&_motion?1+.065f*Mathf.Sin(Time.unscaledTime*6):1;
                Heart(vh,centre,size*scale,i>=_baseMaximum?new Color(.93f,.76f,.42f):new Color(.72f,.38f,.43f));
                Heart(vh,centre,size*.78f*scale,fill);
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
