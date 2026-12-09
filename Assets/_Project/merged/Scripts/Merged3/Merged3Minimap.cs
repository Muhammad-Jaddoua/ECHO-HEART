using System.Collections.Generic;
using Echoheart.Core;
using Echoheart.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.UI
{
    /// <summary>
    /// Colored topographic atlas with a separate, undisclosed-until-entered grotto chart. Round mode is the in-game
    /// dial: a window around the player that turns with the camera. Otherwise it is the whole chart, north up.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Merged3Minimap : MaskableGraphic
    {
        private const int Resolution=256;
        private const int Rings=14,Sectors=64;
        // World metres from the middle of the dial to its rim: roughly half the island across.
        private const float IslandView=68,GrottoView=26;
        private bool _round;
        private float _yaw;
        private Vector3 _centre;
        public bool Round{get=>_round;set{_round=value;SetVerticesDirty();}}
        private float View=>_context==1?GrottoView:IslandView;
        private static readonly Rect Island=new Rect(-126,-146,308,284),Grotto=new Rect(296,-12,48,88);
        private readonly Color[][] _cache=new Color[2][];
        private readonly int[] _samples=new int[2];
        private readonly List<Vector3> _trees=new List<Vector3>();
        private Merged3World _world;
        private Texture2D _texture;
        private int _context=-1,_sample;
        private float _refresh;
        public override Texture mainTexture=>_texture!=null?_texture:Texture2D.whiteTexture;
        private Rect Chart=>_context==1?Grotto:Island;
        public void Bind(Merged3World world)
        {
            _world=world;raycastTarget=false;
            _texture=new Texture2D(Resolution,Resolution,TextureFormat.RGBA32,false){name="Merged3 live atlas",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            foreach(var renderer in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if(renderer.gameObject.layer!=Layers.Environment||renderer.bounds.size.y<1.5f)continue;
                string label=(renderer.name+" "+(renderer.transform.parent!=null?renderer.transform.parent.name:"")).ToLowerInvariant();
                if(label.Contains("tree")||label.Contains("pine")||label.Contains("cedar"))
                {if(_trees.Count<700&&Island.Contains(new Vector2(renderer.bounds.center.x,renderer.bounds.center.z)))_trees.Add(renderer.bounds.center);}
            }
        }
        private void Update()
        {
            if(_world==null||_texture==null)return;
            int context=_world.InSecret?1:0;
            if(context!=_context)
            {
                if(_context>=0)_samples[_context]=_sample;
                _context=context;_sample=_samples[context];
                if(_cache[context]==null)
                {
                    _cache[context]=new Color[Resolution*Resolution];
                    for(int i=0;i<_cache[context].Length;i++)_cache[context][i]=new Color(.05f,.15f,.20f);
                }
                _texture.SetPixels(_cache[context]);_texture.SetPixel(0,0,Color.white);_texture.Apply(false);
                SetMaterialDirty();SetVerticesDirty();
            }
            if(_sample<Resolution*Resolution)
            {
                int end=Mathf.Min(_sample+1024,Resolution*Resolution);
                for(;_sample<end;_sample++)
                {
                    int x=_sample%Resolution,z=_sample/Resolution;
                    float wx=Chart.xMin+(x+.5f)/Resolution*Chart.width,wz=Chart.yMin+(z+.5f)/Resolution*Chart.height;
                    _cache[_context][_sample]=Sample(wx,wz);
                }
                _texture.SetPixels(_cache[_context]);_texture.SetPixel(0,0,Color.white);_texture.Apply(false);
            }
            if(_round||Time.unscaledTime>=_refresh){_refresh=Time.unscaledTime+.08f;SetVerticesDirty();}
        }
        private Color Sample(float x,float z)
        {
            if((_context==0&&Merged3Rules.OutsideRim(x,z))||!Physics.Raycast(new Vector3(x,100,z),Vector3.down,out RaycastHit hit,150,Layers.EnvironmentMask,QueryTriggerInteraction.Ignore))return new Color(.055f,.18f,.25f);
            if(_context==1)
            {
                float warm=Mathf.Clamp01((z-20)/50f);
                return hit.normal.y<.65f?new Color(.20f,.15f,.20f):Color.Lerp(new Color(.28f,.26f,.31f),new Color(.47f,.24f,.19f),warm);
            }
            Color c=Color.Lerp(new Color(.20f,.43f,.27f),new Color(.48f,.60f,.38f),Mathf.Clamp01(hit.point.y/35f));
            c=Color.Lerp(c,new Color(.68f,.40f,.18f),Merged3Rules.Autumn(x,z));
            c=Color.Lerp(c,new Color(.83f,.94f,.97f),Merged3Rules.Snow(x,z));
            if(hit.point.y>26)c=Color.Lerp(c,new Color(.59f,.64f,.67f),Mathf.Clamp01((hit.point.y-26)/12));
            float lx=(x-52)/29f,lz=(z+3)/35f;
            if(lx*lx+lz*lz<1)c=new Color(.12f,.51f,.65f);
            string label=hit.collider.name.ToLowerInvariant();
            if(label.Contains("path")||label.Contains("trail")||label.Contains("route"))c=new Color(.72f,.65f,.44f);
            float contour=Mathf.Repeat(hit.point.y,4f)<.30f?.82f:1f;
            return new Color(c.r*contour,c.g*contour,c.b*contour,1);
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            bool ready=_world!=null&&_world.Flow.Player.Player!=null;
            if(ready)_centre=_world.PlayerMapPosition;
            _yaw=Camera.main!=null?Camera.main.transform.eulerAngles.y*Mathf.Deg2Rad:0;
            if(_round)Dial(vh);
            else
            {
                vh.AddVert(P(Vector2.zero),Color.white,Vector2.zero);vh.AddVert(P(Vector2.up),Color.white,Vector2.up);
                vh.AddVert(P(Vector2.one),Color.white,Vector2.one);vh.AddVert(P(Vector2.right),Color.white,Vector2.right);
                vh.AddTriangle(0,1,2);vh.AddTriangle(0,2,3);
            }
            if(!ready){if(_round)Rim(vh);return;}
            float mark=_round?1.35f:1;
            bool marks=Merged3Options.Current==null||Merged3Options.Current.Landmarks;
            if(_context==0)
            {
                float[] river=Merged3Rules.MapRiver;
                for(int i=2;i+1<river.Length;i+=2)
                {
                    Vector3 from=new Vector3(river[i-2],0,river[i-1]),to=new Vector3(river[i],0,river[i+1]);
                    int pieces=_round?8:1;
                    for(int k=0;k<pieces;k++)
                    {
                        Vector2 a=Map(Vector3.Lerp(from,to,k/(float)pieces)),b=Map(Vector3.Lerp(from,to,(k+1f)/pieces));
                        if(Inside(a)&&Inside(b))Line(vh,a,b,.005f*mark*mark,new Color(.27f,.77f,.88f,.9f));
                    }
                }
                if(marks)foreach(Vector3 tree in _trees)
                {
                    Vector2 p=Map(tree);if(!Inside(p))continue;Color c=Color.Lerp(new Color(.12f,.30f,.22f),new Color(.66f,.81f,.86f),Merged3Rules.Snow(tree.x,tree.z));
                    Triangle(vh,p+new Vector2(0,.006f)*mark,p+new Vector2(-.004f,-.004f)*mark,p+new Vector2(.004f,-.004f)*mark,c);
                }
                // The secret entrance, layout and its guardian never appear on the island chart.
                for(int i=0;i<4;i++)if(i!=1&&_world.Boss(i)!=null)Boss(vh,i,_world.MapPosition(i));
                Diamond(vh,Pinned(Map(Merged3World.Lake)),.013f*mark,_world.PortalReady?Color.white:new Color(.45f,.88f,.91f));
            }
            else if(_world.Boss(1)!=null)Boss(vh,1,_world.Boss(1).transform.position);
            Vector2 player=Map(_world.PlayerMapPosition);
            float yaw=_world.Flow.Player.Player.eulerAngles.y*Mathf.Deg2Rad-(_round?_yaw:0);
            Vector2 d=new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw))*mark,side=new Vector2(-d.y,d.x);
            Diamond(vh,player,.024f*mark,new Color(.03f,.09f,.15f,.85f));
            Triangle(vh,player+d*.028f,player-d*.018f+side*.016f,player-d*.018f-side*.016f,Color.white);
            if(_round)Rim(vh);
        }
        // A slightly see-through disc of the chart around the player, turned so the camera's forward is up.
        private void Dial(VertexHelper vh)
        {
            Color tint=new Color(1,1,1,.84f);
            for(int ring=0;ring<=Rings;ring++)
                for(int s=0;s<=Sectors;s++)
                {
                    float angle=s*Mathf.PI*2/Sectors,r=ring/(float)Rings;
                    Vector2 screen=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*r;
                    float cos=Mathf.Cos(_yaw),sin=Mathf.Sin(_yaw);
                    float wx=_centre.x+(screen.x*cos+screen.y*sin)*View,wz=_centre.z+(-screen.x*sin+screen.y*cos)*View;
                    // The corner texel is reserved white for the markers, so stay just inside the chart.
                    Vector2 uv=new Vector2(Mathf.Clamp((wx-Chart.xMin)/Chart.width,2f/Resolution,1-1f/Resolution),
                        Mathf.Clamp((wz-Chart.yMin)/Chart.height,2f/Resolution,1-1f/Resolution));
                    vh.AddVert(P(new Vector2(.5f,.5f)+screen*.5f),tint,uv);
                }
            for(int ring=0;ring<Rings;ring++)
                for(int s=0;s<Sectors;s++)
                {
                    int a=ring*(Sectors+1)+s,b=a+Sectors+1;
                    vh.AddTriangle(a,b,b+1);vh.AddTriangle(a,b+1,a+1);
                }
        }
        private void Rim(VertexHelper vh)
        {
            Band(vh,.468f,.5f,new Color(.04f,.07f,.1f,.9f));
            Band(vh,.474f,.486f,new Color(.94f,.79f,.5f,.95f));
        }
        private void Band(VertexHelper vh,float inner,float outer,Color tint)
        {
            Vector2 middle=new Vector2(.5f,.5f);
            for(int s=0;s<Sectors;s++)
            {
                float a=s*Mathf.PI*2/Sectors,b=(s+1)*Mathf.PI*2/Sectors;
                Vector2 from=new Vector2(Mathf.Cos(a),Mathf.Sin(a)),to=new Vector2(Mathf.Cos(b),Mathf.Sin(b));
                Triangle(vh,middle+from*inner,middle+from*outer,middle+to*outer,tint);
                Triangle(vh,middle+from*inner,middle+to*outer,middle+to*inner,tint);
            }
        }
        private bool Inside(Vector2 p)=>!_round||(p-new Vector2(.5f,.5f)).sqrMagnitude<.45f*.45f;
        // Guardians and the lake stay on the rim when they are further away than the dial shows.
        private Vector2 Pinned(Vector2 p)
        {
            Vector2 offset=p-new Vector2(.5f,.5f);
            return _round&&offset.magnitude>.43f?new Vector2(.5f,.5f)+offset.normalized*.43f:p;
        }
        private void Boss(VertexHelper vh,int i,Vector3 position)
        {
            float mark=_round?1.35f:1;
            Vector2 p=Pinned(Map(position));Diamond(vh,p,.023f*mark,new Color(.04f,.09f,.14f));
            Diamond(vh,p,.017f*mark,_world.Defeated(i)?new Color(.37f,.50f,.47f):BossColor(i));
            if(_world.Defeated(i))Line(vh,p+new Vector2(-.008f,0)*mark,p+new Vector2(0,-.009f)*mark,.004f*mark,Color.white);
        }
        public static Color BossColor(int i)=>i==0?new Color(.96f,.78f,.42f):i==1?new Color(1,.43f,.27f):i==2?new Color(.37f,.86f,1):new Color(.77f,.64f,1);
        private Vector2 Map(Vector3 p)
        {
            if(!_round)return new Vector2(Mathf.Clamp01((p.x-Chart.xMin)/Chart.width),Mathf.Clamp01((p.z-Chart.yMin)/Chart.height));
            float x=(p.x-_centre.x)/View,z=(p.z-_centre.z)/View,cos=Mathf.Cos(_yaw),sin=Mathf.Sin(_yaw);
            return new Vector2(.5f+(x*cos-z*sin)*.5f,.5f+(x*sin+z*cos)*.5f);
        }
        private Vector2 P(Vector2 p)
        {
            Rect r=GetPixelAdjustedRect();float aspect=_round?1:Chart.width/Chart.height;
            if(r.width/r.height>aspect){float width=r.height*aspect;r.xMin+=(r.width-width)*.5f;r.width=width;}
            else {float height=r.width/aspect;r.yMin+=(r.height-height)*.5f;r.height=height;}
            return new Vector2(r.xMin+p.x*r.width,r.yMin+p.y*r.height);
        }
        private void Triangle(VertexHelper vh,Vector2 a,Vector2 b,Vector2 c,Color tint)
        {int n=vh.currentVertCount;vh.AddVert(P(a),tint,Vector2.zero);vh.AddVert(P(b),tint,Vector2.zero);vh.AddVert(P(c),tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
        private void Diamond(VertexHelper vh,Vector2 p,float r,Color c){Triangle(vh,p+Vector2.up*r,p+Vector2.right*r,p+Vector2.down*r,c);Triangle(vh,p+Vector2.up*r,p+Vector2.down*r,p+Vector2.left*r,c);}
        private void Line(VertexHelper vh,Vector2 a,Vector2 b,float width,Color c){Vector2 d=b-a,n=new Vector2(-d.y,d.x).normalized*width*.5f;Triangle(vh,a+n,b+n,b-n,c);Triangle(vh,a+n,b-n,a-n,c);}
        protected override void OnDestroy(){if(_texture!=null)Destroy(_texture);base.OnDestroy();}
    }
}
