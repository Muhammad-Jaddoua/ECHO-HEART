using System;
using Vector2 = UnityEngine.Vector2;

namespace Echoheart.World
{
    /// <summary>Shared spatial rules for the biome, map, music and traction.</summary>
    public static class Merged3Rules
    {
        // Layout a scene may move (Merged4Layout). These defaults are the Merged3 layout.
        public static float AmberX,AmberZ,AmberRX,AmberRZ,SanctumX,SanctumZ;
        public static float SnowStart,SnowWidth,FrostCoreX,FrostCoreZ,FrostCoreR;
        public static float[] IcePatches; // x, z, half width, half depth per patch
        public static float[] MapRiver; // x, z pairs of the ice stream drawn on the minimap
        public static Vector2[] MapRim; // curved east edge of the ice area, north to south
        static Merged3Rules() => ResetLayout();
        public static void ResetLayout(){AmberX=-70f;AmberZ=-59f;AmberRX=53f;AmberRZ=65f;SanctumX=-72f;SanctumZ=-84f;
            SnowStart=74f;SnowWidth=44f;FrostCoreX=130f;FrostCoreZ=-76f;FrostCoreR=0f;
            IcePatches=new[]{90f,-83f,6f,3f,103f,-68f,7f,3.5f,113f,-91f,6f,4f};
            MapRim=null;
            MapRiver=new[]{108f,-55f,98f,-49f,89f,-43f,80f,-35f,74f,-25f,67f,-17f};}
        public static bool OutsideRim(float x,float z)
        {
            if(MapRim==null||MapRim.Length<2||x<=MapRim[0].x)return false;
            for(int i=0;i+1<MapRim.Length;i++)
            {
                Vector2 a=MapRim[i],b=MapRim[i+1];
                if(z<=a.y&&z>=b.y)return x>UnityEngine.Mathf.Lerp(a.x,b.x,(a.y-z)/(a.y-b.y));
            }
            return true;
        }
        public static bool InSecret(float x,float z) => x>280f && x<365f && z>-30f && z<100f;
        public static float Snow(float x,float z)
        {
            float east=Smooth((x-SnowStart)/SnowWidth);
            float south=Smooth((-z-5f)/25f)*Smooth((z+146f)/18f);
            return east*south;
        }
        public static float Autumn(float x,float z)
        {
            float dx=(x-AmberX)/AmberRX,dz=(z-AmberZ)/AmberRZ;
            return 1f-Smooth((float)Math.Sqrt(dx*dx+dz*dz));
        }
        public static int Region(float x,float y,float z)
        {
            if(InSecret(x,z))return 7;
            if(Snow(x,z)>.35f)return 5;
            float cx=x-SanctumX,cz=z-SanctumZ;
            if(cx*cx+cz*cz<24f*24f)return 6;
            if(y>26f)return 4;
            float dx=(x-52f)/40f,dz=(z+3f)/43f;
            if(dx*dx+dz*dz<1f)return 2;
            if(x<-35f && z<25f)return 1;
            if(z>32f)return 3;
            return 0;
        }
        public static float Smooth(float t) {t=Math.Max(0f,Math.Min(1f,t));return t*t*(3f-2f*t);}
        public static int HeartRows(int maximum) => Math.Max(1,(Math.Max(0,maximum)+9)/10);
        public static float Traction(bool onIce,bool grounded) => onIce&&grounded?.12f:1f;
    }

    /// <summary>Continuous equal-power mix weights; retargeting never discards a fade in progress.</summary>
    public sealed class Merged3MusicMix
    {
        private readonly float[] _weights=new float[12];
        private int _candidate;
        private float _held;
        public int Track { get; private set; }
        public Merged3MusicMix() {_weights[0]=1f;}
        public float Weight(int i)=>_weights[i];
        public void Step(int requested,float dt,float fadeSeconds,bool urgent)
        {
            if(requested<0||requested>=12||dt<=0||float.IsNaN(dt)||float.IsInfinity(dt))return;
            if(requested!=_candidate){_candidate=requested;_held=0;}
            _held+=dt;
            if(urgent||_held>=.7f)Track=requested;
            float keep=(float)Math.Exp(-dt/Math.Max(.1f,fadeSeconds/3f));
            for(int i=0;i<12;i++)_weights[i]=_weights[i]*keep+(i==Track?1f-keep:0f);
        }
    }
}
