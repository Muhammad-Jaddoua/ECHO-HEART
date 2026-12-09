using System.Collections.Generic;
using Echoheart.Core;
using Echoheart.Player;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Echoheart.World
{
    /// <summary>Scene-owned terrain seam, mixed woodland edges, meltwater and real controller grip.</summary>
    [DefaultExecutionOrder(-650)]
    public sealed class Merged3Biome : MonoBehaviour
    {
        [SerializeField] private Terrain _terrain;
        [SerializeField] private Transform _caveRoot;
        [SerializeField] private NavMeshSurface _iceNavigation;
        [SerializeField] private Transform _player;
        [SerializeField] private Material _blend;
        [SerializeField] private Material _solidTemplate;
        [Tooltip("Simple round trees around the amber edge. Off where the scene places real trees there.")]
        [SerializeField] private bool _amberEdgeTrees=true;
        [Tooltip("The terrain asset is already the finished ground; do not stitch it to the meadow at runtime.")]
        [SerializeField] private bool _bakedGround;
        [Tooltip("East rim of the ice area, north to south. Empty keeps the old rectangular edge.")]
        [SerializeField] private Vector2[] _outline=new Vector2[0];
        [SerializeField] private Vector2[] _river=new Vector2[0];
        [SerializeField] private bool _simpleCedars=true;
        private readonly List<Object> _owned=new List<Object>();
        private TerrainData _original,_data;
        private PlayerMotor _motor;
        private TerrainCollider _collider;
        private bool _drawOriginal;
        public static bool IsSlippery(Vector3 p)
        {
            float[] q=Merged3Rules.IcePatches;
            for(int i=0;i+3<q.Length;i+=4)if(Ellipse(p,q[i],q[i+1],q[i+2],q[i+3]))return true;
            return false;
        }
        private static bool Ellipse(Vector3 p,float x,float z,float rx,float rz)
        {float a=(p.x-x)/rx,b=(p.z-z)/rz;return a*a+b*b<1;}
        private void Awake()
        {
            if(_terrain==null||_blend==null||_solidTemplate==null){Debug.LogError("Merged3 biome references are missing.",this);enabled=false;return;}
            OpenMeadowBoundary();
            if(_outline.Length>1)
            {
                var rim=new float[_outline.Length*2];
                for(int i=0;i<_outline.Length;i++){rim[i*2]=_outline[i].x;rim[i*2+1]=_outline[i].y;}
                Merged3Rules.MapRim=rim;
            }
            _motor=_player!=null?_player.GetComponent<PlayerMotor>():null;
            _original=_terrain.terrainData;_collider=_terrain.GetComponent<TerrainCollider>();
            _drawOriginal=_terrain.drawHeightmap;
            Vector3 size=_original.size,origin=_terrain.transform.position;
            if(!_bakedGround)
            {
            if(_collider!=null)_collider.enabled=false;
            Physics.SyncTransforms();
            const int n=129;var heights=new float[n,n];
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                float u=x/(n-1f),v=z/(n-1f),wx=origin.x+u*size.x,wz=origin.z+v*size.z;
                float native=_original.GetInterpolatedHeight(u,v)+origin.y;
                float h=native;
                if(wx<120f&&TryMainGround(wx,wz,out RaycastHit hit))
                    h=Mathf.Max(hit.point.y+.025f,Mathf.Lerp(hit.point.y+.025f,native,Merged3Rules.Smooth((wx-72f)/26f)));
                heights[z,x]=Mathf.Clamp01((h-origin.y)/size.y);
            }
            _data=Instantiate(_original);_data.name="Merged3 stitched Frostveil (runtime copy)";
            // Changing the resolution also rescales the terrain, so the size has to be put back
            // or the ground only covers a quarter of Frostveil and the player falls through the rest.
            _data.heightmapResolution=n;_data.size=size;_data.SetHeights(0,0,heights);_terrain.terrainData=_data;
            if(_collider!=null){_collider.terrainData=_data;_collider.enabled=true;}
            }
            else _data=null;
            Physics.SyncTransforms();
            // The color mesh uses exactly the same samples as the collision terrain.
            _terrain.drawHeightmap=false;
            Surface("Meadow to Frostveil",new Rect(origin.x,origin.z,size.x,size.z),_bakedGround?200:128,true);
            float left=Mathf.Max(-119f,Merged3Rules.AmberX-Merged3Rules.AmberRX),bottom=Mathf.Max(-123f,Merged3Rules.AmberZ-Merged3Rules.AmberRZ);
            Surface("Amber woodland feathered edge",new Rect(left,bottom,Merged3Rules.AmberX+Merged3Rules.AmberRX-left,Merged3Rules.AmberZ+Merged3Rules.AmberRZ-bottom),90,false);
            Physics.SyncTransforms();
            BuildRiver();
            BuildWoodland();
            float[] ice=Merged3Rules.IcePatches;
            for(int i=0;i+3<ice.Length;i+=4)Patch("Blue ice "+(i/4+1),ice[i],ice[i+1],ice[i+2],ice[i+3]);
            Physics.SyncTransforms();
        }
        private void Start()
        {
            if(_iceNavigation!=null)_iceNavigation.BuildNavMesh();
        }
        private bool TryMainGround(float x,float z,out RaycastHit best)
        {
            best=default;bool found=false;float y=float.NegativeInfinity;
            foreach(var hit in Physics.RaycastAll(new Vector3(x,90,z),Vector3.down,150,Layers.EnvironmentMask,QueryTriggerInteraction.Ignore))
            {
                if(_caveRoot!=null&&hit.collider.transform.IsChildOf(_caveRoot))continue;
                if(hit.collider==_collider||hit.normal.y<.45f)continue;
                if(hit.collider.bounds.size.x<10f||hit.collider.bounds.size.z<10f)continue;
                if(hit.point.y>y){best=hit;y=hit.point.y;found=true;}
            }
            return found;
        }
        private float Height(float x,float z)
        {
            TerrainData ground=_data!=null?_data:_bakedGround&&_terrain!=null?_terrain.terrainData:null;
            if(ground!=null)
            {
                Vector3 p=_terrain.transform.position,s=ground.size;
                if(x>=p.x&&x<=p.x+s.x&&z>=p.z&&z<=p.z+s.z)return _terrain.SampleHeight(new Vector3(x,0,z))+p.y;
            }
            return TryMainGround(x,z,out RaycastHit hit)?hit.point.y:0;
        }
        private void Surface(string label,Rect bounds,int cells,bool frost)
        {
            int n=cells+1;var vertices=new Vector3[n*n];var colors=new Color[n*n];var indices=new int[cells*cells*6];
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)
            {
                float wx=bounds.xMin+x/(float)cells*bounds.width,wz=bounds.yMin+z/(float)cells*bounds.height;
                if(frost&&_outline.Length>1){wz=Mathf.Max(wz,-120.5f);wx=Mathf.Min(wx,EdgeX(wz)+.8f);}
                float h=Height(wx,wz);int i=z*n+x;vertices[i]=new Vector3(wx,h+.035f,wz);
                float grain=Mathf.PerlinNoise(wx*.22f,wz*.22f)*.08f;
                if(frost)
                {
                    float snow=Merged3Rules.Snow(wx,wz);
                    // Snow lies thicker on raised ground and toward the far rim.
                    if(_bakedGround)snow=Mathf.Max(Mathf.Min(1f,snow*(1f+1.4f*Merged3Rules.Smooth((h-5f)/6f))),Merged3Rules.Smooth((wx-112f)/14f)*.85f);
                    colors[i]=Color.Lerp(new Color(.28f+grain,.46f+grain,.20f+grain),new Color(.83f+grain,.91f+grain,.95f+grain),snow);
                    if(_bakedGround)colors[i]=FrostColor(colors[i],wx,wz,h,snow);
                }
                else
                {
                    float autumn=Merged3Rules.Autumn(wx,wz);
                    var c=Color.Lerp(new Color(.27f+grain,.43f+grain,.19f),new Color(.51f+grain,.33f+grain,.12f),autumn);
                    float edge=Mathf.Clamp01(Mathf.Min(Mathf.Min(x,cells-x),Mathf.Min(z,cells-z))/5f);
                    c.a=autumn*.82f*edge*Mathf.Clamp01((27-h)/7f);
                    if(new Vector2(wx-Merged3Rules.SanctumX,wz-Merged3Rules.SanctumZ).sqrMagnitude<21*21)c.a=0;
                    colors[i]=c;
                }
            }
            int t=0;for(int z=0;z<cells;z++)for(int x=0;x<cells;x++)
            {int i=z*n+x;
indices[t++]=i;indices[t++]=i+n;indices[t++]=i+1;indices[t++]=i+1;indices[t++]=i+n;indices[t++]=i+n+1;}
            Mesh(label,vertices,colors,indices);
        }
        // Merged4 ice area: icier toward the cave, blue-grey on steep faces, fading into the meadow.
        private Color FrostColor(Color colour,float x,float z,float h,float snow)
        {
            float dx=x-Merged3Rules.FrostCoreX,dz=z-Merged3Rules.FrostCoreZ;
            float core=1f-Merged3Rules.Smooth(((float)System.Math.Sqrt(dx*dx+dz*dz)-Merged3Rules.FrostCoreR)/30f);
            float drift=Mathf.PerlinNoise(x*.09f+7f,z*.09f+3f);
            colour=Color.Lerp(colour,new Color(.66f,.83f,.95f),core*Mathf.Clamp01(drift*1.5f-.15f)*snow);
            float slope=Mathf.Max(Mathf.Abs(Height(x+.8f,z)-Height(x-.8f,z)),Mathf.Abs(Height(x,z+.8f)-Height(x,z-.8f)))/1.6f;
            colour=Color.Lerp(colour,new Color(.52f,.65f,.78f),Mathf.Clamp01((slope-.55f)/.9f)*snow);
            colour.a=x>=119f?1f:Mathf.Clamp01(Merged3Rules.Smooth(snow*1.35f));
            return colour;
        }
        // East edge of the ice area at this depth; the ground mesh is pulled in to it so the rim reads smooth.
        private float EdgeX(float z)
        {
            for(int i=0;i+1<_outline.Length;i++)
            {
                Vector2 a=_outline[i],b=_outline[i+1];
                if(z<=a.y&&z>=b.y)return Mathf.Lerp(a.x,b.x,(a.y-z)/(a.y-b.y));
            }
            return float.MaxValue;
        }
        private void Mesh(string label,Vector3[] vertices,Color[] colors,int[] triangles)
        {
            var go=new GameObject(label);go.transform.SetParent(transform,false);go.layer=Layers.Environment;
            var mesh=new Mesh{name=label};_owned.Add(mesh);mesh.indexFormat=IndexFormat.UInt32;
            mesh.vertices=vertices;mesh.colors=colors;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();
            Material material=_blend;
            if(label=="Meadow to Frostveil")
            {material=new Material(_blend);material.SetFloat("_ZWrite",1);material.renderQueue=2010;_owned.Add(material);}
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        private void Patch(string label,float x,float z,float rx,float rz)
        {
            // Solid centre, an inner ring, then an outer ring that fades to clear so the ice feathers into the snow.
            const int sides=40;var vertices=new Vector3[sides*2+1];var colors=new Color[sides*2+1];var tri=new int[sides*9];
            vertices[0]=new Vector3(x,Height(x,z)+.09f,z);colors[0]=new Color(.18f,.66f,.86f,.95f);
            for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.PI*2/sides,cx=Mathf.Cos(angle),cz=Mathf.Sin(angle);
                float ix=x+cx*rx*.65f,iz=z+cz*rz*.65f,ox=x+cx*rx*1.25f,oz=z+cz*rz*1.25f;
                vertices[1+i]=new Vector3(ix,Height(ix,iz)+.09f,iz);colors[1+i]=new Color(.40f,.80f,.94f,.85f);
                vertices[1+sides+i]=new Vector3(ox,Height(ox,oz)+.09f,oz);colors[1+sides+i]=new Color(.78f,.93f,1f,0f);
            }
            int t=0;
            for(int i=0;i<sides;i++)
            {
                int a=1+i,b=1+(i+1)%sides,oa=a+sides,ob=b+sides;
                tri[t++]=0;tri[t++]=b;tri[t++]=a;
                tri[t++]=a;tri[t++]=b;tri[t++]=ob;
                tri[t++]=a;tri[t++]=ob;tri[t++]=oa;
            }
            Mesh(label,vertices,colors,tri);
        }
        private void BuildRiver()
        {
            Vector2[] route=_river.Length>1?_river:new[]{new Vector2(108,-55),new Vector2(98,-49),new Vector2(89,-43),new Vector2(80,-35),new Vector2(74,-25),new Vector2(67,-17)};
            var vertices=new List<Vector3>();var colors=new List<Color>();var tri=new List<int>();
            for(int s=0;s<route.Length-1;s++)for(int k=0;k<8;k++)
            {
                Vector2 a=Vector2.Lerp(route[s],route[s+1],k/8f),b=Vector2.Lerp(route[s],route[s+1],(k+1)/8f);
                Vector2 d=(b-a).normalized,n=new Vector2(-d.y,d.x)*1.6f;
                int start=vertices.Count;
                foreach(var p in new[]{a-n,a+n,b-n,b+n}){vertices.Add(new Vector3(p.x,Height(p.x,p.y)+.07f,p.y));colors.Add(new Color(.10f,.52f,.68f,.90f));}
                tri.AddRange(new[]{start,start+1,start+2,start+2,start+1,start+3});
            }
            Mesh("Frostmelt river - meadow to lake",vertices.ToArray(),colors.ToArray(),tri.ToArray());
            Material stone=Solid("Riverbank stone",new Color(.44f,.52f,.55f));
            for(int i=0;i<route.Length;i++)for(int side=-1;side<=1;side+=2)
            {
                float x=route[i].x+side*2.5f,z=route[i].y+Mathf.Sin(i)*1.2f;
                Primitive(PrimitiveType.Sphere,transform,new Vector3(x,Height(x,z)+.20f,z),new Vector3(.8f,.5f,.65f),stone,false);
            }
        }
        private void OpenMeadowBoundary()
        {
            foreach(var col in Physics.OverlapBox(new Vector3(120,20,-76),new Vector3(3,35,60),Quaternion.identity,Layers.EnvironmentMask,QueryTriggerInteraction.Ignore))
            {
                if(!(col is BoxCollider)||col.bounds.size.y<50||col.bounds.size.x>8)continue;
                Bounds b=col.bounds;col.enabled=false;
                // Keep the old edge outside the new meadow/frost overlap.
                Boundary(b,b.min.z,Mathf.Min(b.max.z,_outline.Length>1?-110f:-137f));
                Boundary(b,Mathf.Max(b.min.z,_outline.Length>1?-9f:-15f),b.max.z);
            }
            if(_outline.Length>1){for(int i=0;i+1<_outline.Length;i++)Rim(_outline[i],_outline[i+1]);return;}
            Boundary(new Bounds(new Vector3(183,30,-76),new Vector3(2,70,140)),-146,-6);
            Boundary(new Bounds(new Vector3(151,30,-6),new Vector3(64,70,2)),-7,-5);
            Boundary(new Bounds(new Vector3(127,30,-146),new Vector3(112,70,2)),-147,-145);
        }
        private void Rim(Vector2 a,Vector2 b)
        {
            var go=new GameObject("Merged4 ice rim boundary");go.layer=Layers.Environment;go.transform.SetParent(transform,false);
            go.transform.position=new Vector3((a.x+b.x)*.5f,30f,(a.y+b.y)*.5f);
            go.transform.rotation=Quaternion.LookRotation(new Vector3(b.x-a.x,0f,b.y-a.y));
            go.AddComponent<BoxCollider>().size=new Vector3(2f,70f,Vector2.Distance(a,b)+1f);
        }
        private void Boundary(Bounds b,float from,float to)
        {
            if(to<=from)return;
            var go=new GameObject("Merged3 outer terrain boundary");go.layer=Layers.Environment;go.transform.SetParent(transform,false);
            go.transform.position=new Vector3(b.center.x,b.center.y,(from+to)*.5f);
            go.AddComponent<BoxCollider>().size=new Vector3(b.size.x,b.size.y,to-from);
        }
        private Material Solid(string name,Color color)
        {
            var mat=new Material(_solidTemplate){name=name};mat.SetTexture("_BaseMap",null);mat.SetColor("_BaseColor",color);_owned.Add(mat);return mat;
        }
        private void BuildWoodland()
        {
            Material bark=Solid("Warm cedar bark",new Color(.25f,.15f,.10f));
            for(int i=0;i<(_simpleCedars?32:0);i++)
            {
                float x=62+i%8*7.6f,z=-51-(i/8)*17.5f+Mathf.Sin(i*2.3f)*4f;
                // A broad central trail remains completely clear of tree colliders.
                if(Mathf.Abs(z+76)<8)continue;
                float snow=Merged3Rules.Snow(x,z);
                Color leaves=Color.Lerp(new Color(.20f,.43f,.30f),new Color(.88f,.95f,.98f),snow);
                Tree(new Vector3(x,Height(x,z),z),bark,Solid("Cedar canopy "+i,leaves),3.6f+(i%3)*.7f,true);
            }
            // Warm, mixed edge trees soften the grove's boundary with meadow and foothills.
            for(int i=0;i<(_amberEdgeTrees?20:0);i++)
            {
                float a=i*Mathf.PI*2/20f,x=-70+Mathf.Cos(a)*43,z=-59+Mathf.Sin(a)*53;
                if(new Vector2(x+72,z+84).sqrMagnitude<24*24||Height(x,z)>23)continue;
                Color leaf=Color.Lerp(new Color(.33f,.52f,.23f),new Color(.78f,.41f,.13f),.25f+(i%4)*.16f);
                Tree(new Vector3(x,Height(x,z),z),bark,Solid("Amber edge canopy "+i,leaf),3.2f+(i%3)*.6f,false);
            }
        }
        private void Tree(Vector3 position,Material bark,Material leaf,float height,bool conifer)
        {
            var root=new GameObject(conifer?"Frost transition cedar":"Mixed amber edge tree");root.transform.SetParent(transform,false);root.transform.position=position;
            Primitive(PrimitiveType.Cylinder,root.transform,new Vector3(0,height*.35f,0),new Vector3(.32f,height*.35f,.32f),bark,true);
            for(int j=0;j<3;j++)
            {
                float radius=conifer?1.7f-j*.34f:1.5f-j*.15f;
                if(conifer)Cone(root.transform,new Vector3(0,height*.52f+j*.8f,0),radius*.68f,2.2f,leaf);
                else Primitive(PrimitiveType.Sphere,root.transform,new Vector3(j==1?.4f:0,height*.65f+j*.6f,0),new Vector3(radius,1.5f,radius),leaf,false);
            }
        }
        private void Cone(Transform parent,Vector3 centre,float radius,float height,Material material)
        {
            var go=new GameObject("Faceted cedar needles");go.layer=Layers.Environment;go.transform.SetParent(parent,false);go.transform.localPosition=centre;
            var vertices=new List<Vector3>();var indices=new List<int>();
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/5,b=(i+1)*Mathf.PI/5;int start=vertices.Count;
                vertices.Add(new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));vertices.Add(Vector3.up*height);vertices.Add(new Vector3(Mathf.Cos(b)*radius,0,Mathf.Sin(b)*radius));
                indices.AddRange(new[]{start,start+1,start+2});
            }
            var mesh=new Mesh{name="Cedar crown"};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();_owned.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
        }
        private static void Primitive(PrimitiveType type,Transform parent,Vector3 p,Vector3 scale,Material material,bool solid)
        {
            var go=GameObject.CreatePrimitive(type);go.layer=Layers.Environment;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;
            go.GetComponent<Renderer>().sharedMaterial=material;
            if(!solid){go.GetComponent<Collider>().enabled=false;Destroy(go.GetComponent<Collider>());}
        }
        private void Update()
        {
            if(_motor==null||_player==null)return;
            bool nearGround=Mathf.Abs(_player.position.y-Height(_player.position.x,_player.position.z))<1.2f;
            _motor.GroundTraction=Merged3Rules.Traction(nearGround&&IsSlippery(_player.position),_motor.IsGrounded);
        }
        private void OnDestroy()
        {
            if(_motor!=null)_motor.GroundTraction=1;
            if(_terrain!=null){_terrain.terrainData=_original;_terrain.drawHeightmap=_drawOriginal;}
            if(_collider!=null)_collider.terrainData=_original;
            if(_data!=null)Destroy(_data);
            foreach(var item in _owned)if(item!=null)Destroy(item);
        }
    }
}
