using System.Collections.Generic;
using Echoheart.Core;
using Echoheart.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.UI
{
    /// <summary>Colored topographic atlas with a separate, undisclosed-until-entered grotto chart.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Merged3Minimap : MaskableGraphic
    {
        private const int Resolution=128;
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
                int end=Mathf.Min(_sample+512,Resolution*Resolution);
                for(;_sample<end;_sample++)
                {
                    int x=_sample%Resolution,z=_sample/Resolution;
                    float wx=Chart.xMin+(x+.5f)/Resolution*Chart.width,wz=Chart.yMin+(z+.5f)/Resolution*Chart.height;
                    _cache[_context][_sample]=Sample(wx,wz);
                }
                _texture.SetPixels(_cache[_context]);_texture.SetPixel(0,0,Color.white);_texture.Apply(false);
            }
            if(Time.unscaledTime>=_refresh){_refresh=Time.unscaledTime+.08f;SetVerticesDirty();}
        }
        private Color Sample(float x,float z)
        {
            if(!Physics.Raycast(new Vector3(x,100,z),Vector3.down,out RaycastHit hit,150,Layers.EnvironmentMask,QueryTriggerInteraction.Ignore))return new Color(.055f,.18f,.25f);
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
            int n=vh.currentVertCount;
            vh.AddVert(P(Vector2.zero),Color.white,Vector2.zero);vh.AddVert(P(Vector2.up),Color.white,Vector2.up);
            vh.AddVert(P(Vector2.one),Color.white,Vector2.one);vh.AddVert(P(Vector2.right),Color.white,Vector2.right);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
            if(_world==null||_world.Flow.Player.Player==null)return;
            bool marks=Merged3Options.Current==null||Merged3Options.Current.Landmarks;
            if(_context==0)
            {
                Vector3[] river={new Vector3(108,0,-55),new Vector3(98,0,-49),new Vector3(89,0,-43),new Vector3(80,0,-35),new Vector3(74,0,-25),new Vector3(67,0,-17)};
                for(int i=1;i<river.Length;i++)Line(vh,Map(river[i-1]),Map(river[i]),.005f,new Color(.27f,.77f,.88f));
                if(marks)foreach(Vector3 tree in _trees)
                {
                    Vector2 p=Map(tree);Color c=Color.Lerp(new Color(.12f,.30f,.22f),new Color(.66f,.81f,.86f),Merged3Rules.Snow(tree.x,tree.z));
                    Triangle(vh,p+new Vector2(0,.006f),p+new Vector2(-.004f,-.004f),p+new Vector2(.004f,-.004f),c);
                }
                // The secret entrance, layout and its guardian never appear on the island chart.
                for(int i=0;i<4;i++)if(i!=1&&_world.Boss(i)!=null)Boss(vh,i,_world.MapPosition(i));
                Diamond(vh,Map(Merged3World.Lake),.013f,_world.PortalReady?Color.white:new Color(.45f,.88f,.91f));
            }
            else if(_world.Boss(1)!=null)Boss(vh,1,_world.Boss(1).transform.position);
            Vector2 player=Map(_world.PlayerMapPosition);
            float yaw=_world.Flow.Player.Player.eulerAngles.y*Mathf.Deg2Rad;
            Vector2 d=new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw)),side=new Vector2(-d.y,d.x);
            Diamond(vh,player,.024f,new Color(.03f,.09f,.15f));
            Triangle(vh,player+d*.024f,player-d*.016f+side*.013f,player-d*.016f-side*.013f,Color.white);
        }
        private void Boss(VertexHelper vh,int i,Vector3 position)
        {
            Vector2 p=Map(position);Diamond(vh,p,.023f,new Color(.04f,.09f,.14f));
            Diamond(vh,p,.017f,_world.Defeated(i)?new Color(.37f,.50f,.47f):BossColor(i));
            if(_world.Defeated(i))Line(vh,p+new Vector2(-.008f,0),p+new Vector2(0,-.009f),.004f,Color.white);
        }
        public static Color BossColor(int i)=>i==0?new Color(.96f,.78f,.42f):i==1?new Color(1,.43f,.27f):i==2?new Color(.37f,.86f,1):new Color(.77f,.64f,1);
        private Vector2 Map(Vector3 p)=>new Vector2(Mathf.Clamp01((p.x-Chart.xMin)/Chart.width),Mathf.Clamp01((p.z-Chart.yMin)/Chart.height));
        private Vector2 P(Vector2 p)
        {
            Rect r=GetPixelAdjustedRect();float aspect=Chart.width/Chart.height;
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
