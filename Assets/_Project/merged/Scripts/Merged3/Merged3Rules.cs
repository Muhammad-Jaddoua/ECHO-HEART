using System;

namespace Echoheart.World
{
    /// <summary>Shared spatial rules for the biome, map, music and traction.</summary>
    public static class Merged3Rules
    {
        public static bool InSecret(float x,float z) => x>280f && x<365f && z>-30f && z<100f;
        public static float Snow(float x,float z)
        {
            float east=Smooth((x-74f)/44f);
            float south=Smooth((-z-5f)/25f)*Smooth((z+146f)/18f);
            return east*south;
        }
        public static float Autumn(float x,float z)
        {
            float dx=(x+70f)/53f,dz=(z+59f)/65f;
            return 1f-Smooth((float)Math.Sqrt(dx*dx+dz*dz));
        }
        public static int Region(float x,float y,float z)
        {
            if(InSecret(x,z))return 7;
            if(Snow(x,z)>.35f)return 5;
            float cx=x+72f,cz=z+84f;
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
