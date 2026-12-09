using UnityEngine;

namespace Echoheart.UI
{
    [DefaultExecutionOrder(-1100)]
    public sealed class Merged3Options : MonoBehaviour
    {
        private const string Key="Echoheart.Merged3.Options.v1";
        public static Merged3Options Current {get;private set;}
        public float MapScale {get;private set;}=1f;
        public bool Landmarks {get;private set;}=true;
        public bool HeartPulse {get;private set;}=true;
        public int Fade {get;private set;}=1;
        public float FadeSeconds=>Fade==0?1.5f:Fade==1?3f:5f;
        [System.Serializable] private sealed class Saved {public float map=1;public bool marks=true,pulse=true;public int fade=1;}
        private void Awake()
        {
            Current=this;
            try
            {
                var s=JsonUtility.FromJson<Saved>(PlayerPrefs.GetString(Key,""));
                if(s!=null){MapScale=Mathf.Clamp(s.map,.8f,1.25f);Landmarks=s.marks;HeartPulse=s.pulse;Fade=Mathf.Clamp(s.fade,0,2);}
            }
            catch(System.ArgumentException){ResetDefaults();}
        }
        public void SetMapScale(float value){MapScale=Mathf.Clamp(value,.8f,1.25f);Save();}
        public void ToggleLandmarks(){Landmarks=!Landmarks;Save();}
        public void TogglePulse(){HeartPulse=!HeartPulse;Save();}
        public void CycleFade(){Fade=(Fade+1)%3;Save();}
        public void ResetDefaults(){MapScale=1;Landmarks=HeartPulse=true;Fade=1;Save();}
        private void Save(){PlayerPrefs.SetString(Key,JsonUtility.ToJson(new Saved{map=MapScale,marks=Landmarks,pulse=HeartPulse,fade=Fade}));PlayerPrefs.Save();}
        private void OnDestroy(){if(Current==this)Current=null;}
    }
}
