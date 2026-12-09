#if !UNITY_5_3_OR_NEWER
using System;
using Echoheart.World;

internal static class Merged3Tests
{
    private static int _checks;
    private static void Check(bool value,string message){_checks++;if(!value)throw new Exception(message);}
    public static void Run()
    {
        Check(Merged3Rules.InSecret(320,28),"Grotto must select local chart.");
        foreach(var p in new[]{(-28f,39f),(130f,-76f),(0f,0f),(-72f,-84f)})Check(!Merged3Rules.InSecret(p.Item1,p.Item2),"An island point leaked into secret context.");
        Check(Merged3Rules.Region(320,20,28)==7,"Secret music region missing.");
        Check(Merged3Rules.Region(130,8,-76)==5,"Relocated Ice boss must use frost music.");
        Check(Merged3Rules.Region(-72,3,-84)==6,"Celestial clearing region missing.");
        Check(Merged3Rules.Region(-65,8,-30)==1,"Autumn grove should retain its own region.");
        Check(Merged3Rules.Region(52,5,0)==2,"Lake region missing.");
        float previous=0;
        for(int x=60;x<140;x++)
        {float snow=Merged3Rules.Snow(x,-76);Check(snow>=previous&&snow>=0&&snow<=1,"Snow transition must be bounded and monotonic.");Check(snow-previous<.04f,"Visible snow discontinuity.");previous=snow;}
        Check(Merged3Rules.Snow(130,90)==0,"Frost must not extend into north woods.");
        Check(Merged3Rules.Autumn(-70,-59)>.99f&&Merged3Rules.Autumn(20,20)==0,"Autumn feathering does not fade to meadow.");
        foreach(int n in new[]{1,5,10,11,20,21})Check(Merged3Rules.HeartRows(n)==(n+9)/10,"Heart rows do not grow with max health.");
        Check(Merged3Rules.Traction(true,true)<.2f&&Merged3Rules.Traction(false,true)==1f&&Merged3Rules.Traction(true,false)==1f,"Ice grip leaked into ordinary movement or jumping.");
        var mix=new Merged3MusicMix();
        mix.Step(5,.3f,3,false);Check(mix.Track==0,"Region changed before hysteresis.");
        mix.Step(5,.4f,3,false);Check(mix.Track==5,"Region did not settle.");
        float[] old=new float[12];for(int i=0;i<12;i++)old[i]=mix.Weight(i);
        mix.Step(10,.016f,3,true);Check(mix.Track==10,"Boss cue did not override promptly.");
        for(int i=0;i<12;i++)Check(Math.Abs(old[i]-mix.Weight(i))<.025f,"Boss cue snapped a fade.");
        var random=new Random(402);
        for(int step=0;step<2000;step++)
        {
            int target=random.Next(12);mix.Step(target,.016f,step%3==0?1.5f:5,step%7==0);
            float sum=0;for(int i=0;i<12;i++){float w=mix.Weight(i);Check(w>=0&&w<=1,"Mix weight escaped bounds.");sum+=w;}
            Check(Math.Abs(sum-1)<.0001f,"Rapid crossings lost/gained mix power.");
        }
        int track=mix.Track;mix.Step(3,float.NaN,3,true);Check(mix.Track==track,"Invalid timing changed music.");
        for(int i=0;i<1200;i++)mix.Step(0,.016f,3,true);
        Check(mix.Weight(0)>.999f,"Battle music did not return to exploration.");
        // Walking from the meadow into the snow and the amber grove must never jump between tracks.
        var areas=new float[8];var before=new float[8];
        foreach(var walk in new[]{((0f,-76f),(130f,-76f)),((10f,-40f),(-72f,-84f)),((0f,0f),(0f,70f)),((0f,0f),(52f,0f))})
        {
            Merged3Rules.RegionWeights(walk.Item1.Item1,3,walk.Item1.Item2,before);
            for(int step=1;step<=400;step++)
            {
                float t=step/400f;
                Merged3Rules.RegionWeights(walk.Item1.Item1+(walk.Item2.Item1-walk.Item1.Item1)*t,3,walk.Item1.Item2+(walk.Item2.Item2-walk.Item1.Item2)*t,areas);
                float total=0;
                for(int i=0;i<8;i++){total+=areas[i];Check(areas[i]>=-.0001f&&areas[i]<=1.0001f,"Area weight out of bounds.");Check(Math.Abs(areas[i]-before[i])<.08f,"Area music jumps while walking.");before[i]=areas[i];}
                Check(Math.Abs(total-1)<.001f,"Area weights must add up to one.");
            }
        }
        var blend=new Merged3MusicMix();
        Merged3Rules.RegionWeights(130,8,-76,areas);
        for(int i=0;i<600;i++)blend.StepBlend(areas,.016f,3);
        Check(blend.Track==5&&blend.Weight(5)>.99f,"Blend did not settle on the frost track.");
        Console.WriteLine("PASS: "+_checks+" Merged3 assertions: biome/context/heart layout/traction and rapid audio retargeting.");
    }
}
#endif
