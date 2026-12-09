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
        private readonly List<Object> _owned=new List<Object>();
        private TerrainData _original,_data;
        private PlayerMotor _motor;
        private TerrainCollider _collider;
        private bool _drawOriginal;
        public static bool IsSlippery(Vector3 p)
        {
            return Ellipse(p,90,-83,6,3)||Ellipse(p,103,-68,7,3.5f)||Ellipse(p,113,-91,6,4);
        }
        private static bool Ellipse(Vector3 p,float x,float z,float rx,float rz)
        {float a=(p.x-x)/rx,b=(p.z-z)/rz;return a*a+b*b<1;}
        private void Awake()
        {
            if(_terrain==null||_blend==null||_solidTemplate==null){Debug.LogError("Merged3 biome references are missing.",this);enabled=false;return;}
            OpenMeadowBoundary();
            _motor=_player!=null?_player.GetComponent<PlayerMotor>():null;
            _original=_terrain.terrainData;_collider=_terrain.GetComponent<TerrainCollider>();
            _drawOriginal=_terrain.drawHeightmap;
            if(_collider!=null)_collider.enabled=false;
            Physics.SyncTransforms();
            const int n=129;var heights=new float[n,n];Vector3 size=_original.size,origin=_terrain.transform.position;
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
            _data.heightmapResolution=n;_data.SetHeights(0,0,heights);_terrain.terrainData=_data;
            if(_collider!=null){_collider.terrainData=_data;_collider.enabled=true;}
            // The color mesh uses exactly the same samples as the collision terrain.
            _terrain.drawHeightmap=false;
            Surface("Meadow to Frostveil",new Rect(origin.x,origin.z,size.x,size.z),128,true);
            Surface("Amber woodland feathered edge",new Rect(-119,-123,103,140),62,false);
            Physics.SyncTransforms();
            BuildRiver();
            BuildWoodland();
            Patch("Blue ice - west",90,-83,6,3);
            Patch("Blue ice - north",103,-68,7,3.5f);
            Patch("Blue ice - south",113,-91,6,4);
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
            if(_data!=null)
            {
                Vector3 p=_terrain.transform.position,s=_data.size;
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
                float h=Height(wx,wz);int i=z*n+x;vertices[i]=new Vector3(wx,h+.035f,wz);
                float grain=Mathf.PerlinNoise(wx*.22f,wz*.22f)*.08f;
                if(frost)
                {
                    float snow=Merged3Rules.Snow(wx,wz);
                    colors[i]=Color.Lerp(new Color(.28f+grain,.46f+grain,.20f+grain),new Color(.83f+grain,.91f+grain,.95f+grain),snow);
                }
                else
                {
                    float autumn=Merged3Rules.Autumn(wx,wz);
                    var c=Color.Lerp(new Color(.27f+grain,.43f+grain,.19f),new Color(.51f+grain,.33f+grain,.12f),autumn);
                    float edge=Mathf.Clamp01(Mathf.Min(Mathf.Min(x,cells-x),Mathf.Min(z,cells-z))/5f);
                    c.a=autumn*.82f*edge*Mathf.Clamp01((27-h)/7f);
                    if(new Vector2(wx+72,wz+84).sqrMagnitude<21*21)c.a=0;
                    colors[i]=c;
                }
            }
            int t=0;for(int z=0;z<cells;z++)for(int x=0;x<cells;x++)
            {int i=z*n+x;indices[t++]=i;indices[t++]=i+n;indices[t++]=i+1;indices[t++]=i+1;indices[t++]=i+n;indices[t++]=i+n+1;}
            Mesh(label,vertices,colors,indices);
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
            const int sides=40;var vertices=new Vector3[sides+1];var colors=new Color[sides+1];var tri=new int[sides*3];
            vertices[0]=new Vector3(x,Height(x,z)+.09f,z);colors[0]=new Color(.18f,.66f,.86f,.95f);
            for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.PI*2/sides,px=x+Mathf.Cos(angle)*rx,pz=z+Mathf.Sin(angle)*rz;
                vertices[i+1]=new Vector3(px,Height(px,pz)+.09f,pz);colors[i+1]=new Color(.62f,.89f,.98f,.72f);
                tri[i*3]=0;tri[i*3+1]=(i+1)%sides+1;tri[i*3+2]=i+1;
            }
            Mesh(label,vertices,colors,tri);
        }
        private void BuildRiver()
        {
            Vector2[] route={new Vector2(108,-55),new Vector2(98,-49),new Vector2(89,-43),new Vector2(80,-35),new Vector2(74,-25),new Vector2(67,-17)};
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
                Boundary(b,b.min.z,Mathf.Min(b.max.z,-137f));
                Boundary(b,Mathf.Max(b.min.z,-15f),b.max.z);
            }
            Boundary(new Bounds(new Vector3(183,30,-76),new Vector3(2,70,140)),-146,-6);
            Boundary(new Bounds(new Vector3(151,30,-6),new Vector3(64,70,2)),-7,-5);
            Boundary(new Bounds(new Vector3(127,30,-146),new Vector3(112,70,2)),-147,-145);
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
            for(int i=0;i<32;i++)
            {
                float x=62+i%8*7.6f,z=-51-(i/8)*17.5f+Mathf.Sin(i*2.3f)*4f;
                // A broad central trail remains completely clear of tree colliders.
                if(Mathf.Abs(z+76)<8)continue;
                float snow=Merged3Rules.Snow(x,z);
                Color leaves=Color.Lerp(new Color(.20f,.43f,.30f),new Color(.88f,.95f,.98f),snow);
                Tree(new Vector3(x,Height(x,z),z),bark,Solid("Cedar canopy "+i,leaves),3.6f+(i%3)*.7f,true);
            }
            // Warm, mixed edge trees soften the grove's boundary with meadow and foothills.
            for(int i=0;i<20;i++)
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
            bool nearGround=_data!=null&&Mathf.Abs(_player.position.y-Height(_player.position.x,_player.position.z))<1.2f;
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
