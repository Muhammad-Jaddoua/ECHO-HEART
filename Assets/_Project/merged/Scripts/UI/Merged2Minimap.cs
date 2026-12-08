using Echoheart.Core;
using Echoheart.World;
using UnityEngine;
using UnityEngine.UI;

namespace Echoheart.UI
{
    /// <summary>North-up atlas: one terrain sample, no second camera or render texture.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Merged2Minimap : MaskableGraphic
    {
        private const int Columns = 44, Rows = 36;
        private readonly Color[] _terrain = new Color[Columns * Rows];
        private static readonly Rect Bounds = new Rect(-125f, -150f, 360f, 300f);
        private Merged2World _world;
        private bool _sampled;
        private float _nextRefresh;
        public void Bind(Merged2World world) { _world = world; raycastTarget = false; if (_world != null && !_sampled) SampleTerrain(); }
        private void Update()
        {
            if (_world == null) return;
            if (!_sampled) SampleTerrain();
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + .10f;
            SetVerticesDirty();
        }
        private void SampleTerrain()
        {
            for (int z = 0; z < Rows; z++) for (int x = 0; x < Columns; x++)
            {
                float wx = Bounds.xMin + (x+.5f)/Columns*Bounds.width, wz = Bounds.yMin+(z+.5f)/Rows*Bounds.height;
                Color tint = new Color(.07f,.13f,.18f);
                if (Physics.Raycast(new Vector3(wx,95,wz), Vector3.down, out RaycastHit hit, 130, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
                {
                    tint = Color.Lerp(new Color(.13f,.27f,.25f), new Color(.32f,.42f,.37f), Mathf.Clamp01(hit.point.y/35f));
                    if (wx < -38f && wz < -30f) tint = new Color(.36f,.30f,.20f);
                    if (wx > 119f && wz < -8f) tint = new Color(.36f,.57f,.61f);
                    if (new Vector2((wx-53f)/29f, (wz-2f)/32f).sqrMagnitude < 1f) tint = new Color(.12f,.29f,.37f);
                }
                _terrain[z*Columns+x] = tint;
            }
            _sampled = true; SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int z = 0; z < Rows; z++) for (int x = 0; x < Columns; x++)
                Quad(vh,new Vector2((float)x/Columns,(float)z/Rows),new Vector2((x+1f)/Columns,(z+1f)/Rows),_terrain[z*Columns+x]);
            if (_world == null || _world.Flow == null || _world.Flow.Player.Player == null) return;
            for (int i = 0; i < 4; i++)
            {
                if (_world.Boss(i) == null) continue;
                Vector2 p = Map(_world.MapPosition(i));
                Color tint = _world.Defeated(i) ? new Color(.42f,.61f,.56f) : BossColor(i);
                Diamond(vh,p,.020f,tint);
                if (_world.Defeated(i)) Line(vh,p+new Vector2(-.008f,0),p+new Vector2(0,-.009f),.004f,Color.white);
            }
            Diamond(vh,Map(Merged2World.Lake),.014f,_world.PortalReady?Color.white:new Color(.42f,.67f,.75f));
            Diamond(vh,Map(Merged2World.IceGate),.011f,new Color(.45f,.96f,1f));
            Vector2 player = Map(_world.PlayerMapPosition);
            float yaw = _world.Flow.Player.Player.eulerAngles.y * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw)), normal = new Vector2(-direction.y,direction.x);
            Triangle(vh,player+direction*.026f,player-direction*.016f+normal*.014f,player-direction*.016f-normal*.014f,Color.white);
        }
        public static Color BossColor(int index) => index==0?new Color(.92f,.78f,.48f):index==1?new Color(1f,.45f,.28f):index==2?new Color(.43f,.86f,1f):new Color(.75f,.62f,1f);
        private static Vector2 Map(Vector3 p) => new Vector2(Mathf.Clamp01((p.x-Bounds.xMin)/Bounds.width), Mathf.Clamp01((p.z-Bounds.yMin)/Bounds.height));
        private Vector2 P(Vector2 p) { Rect r=GetPixelAdjustedRect(); return new Vector2(r.xMin+p.x*r.width,r.yMin+p.y*r.height); }
        private void Triangle(VertexHelper vh, Vector2 a,Vector2 b,Vector2 c,Color tint)
        {int n=vh.currentVertCount; vh.AddVert(P(a),tint,Vector2.zero);vh.AddVert(P(b),tint,Vector2.zero);vh.AddVert(P(c),tint,Vector2.zero);vh.AddTriangle(n,n+1,n+2);}
        private void Quad(VertexHelper vh,Vector2 a,Vector2 b,Color tint)
        {Triangle(vh,a,new Vector2(a.x,b.y),b,tint);Triangle(vh,a,b,new Vector2(b.x,a.y),tint);}
        private void Diamond(VertexHelper vh,Vector2 p,float r,Color tint)
        {Triangle(vh,p+Vector2.up*r,p+Vector2.right*r,p+Vector2.down*r,tint);Triangle(vh,p+Vector2.up*r,p+Vector2.down*r,p+Vector2.left*r,tint);}
        private void Line(VertexHelper vh,Vector2 a,Vector2 b,float w,Color tint)
        {Vector2 d=b-a,n=new Vector2(-d.y,d.x).normalized*w;Triangle(vh,a+n,b+n,b-n,tint);Triangle(vh,a+n,b-n,a-n,tint);}
    }
}
