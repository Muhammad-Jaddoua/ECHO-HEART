using Echoheart.Core;
using Echoheart.UI;
using Echoheart.World;
using UnityEngine;

namespace Echoheart.Audio
{
    [DefaultExecutionOrder(-160)]
    public sealed class Merged3Music : MonoBehaviour
    {
        [SerializeField] private Merged3World _world;
        [SerializeField] private MenuAudioV13 _volumes;
        [SerializeField] private WorldAudioV15 _legacy;
        [SerializeField] private AudioClip[] _tracks;
        private readonly AudioSource[] _sources=new AudioSource[12];
        private readonly Merged3MusicMix _mix=new Merged3MusicMix();
        private int _previousBoss=-1;
        private float _duck=1f,_battle;
        private AtmosphereAmbience _ambience;
        private void Awake()
        {
            if(_legacy!=null)_legacy.ExternalMusic=true;
            for(int i=0;i<_sources.Length;i++)
            {
                var go=new GameObject("Merged3 music - "+i);go.transform.SetParent(transform,false);
                var source=go.AddComponent<AudioSource>();_sources[i]=source;
                source.playOnAwake=false;source.loop=true;source.spatialBlend=0;source.volume=0;
                source.clip=_tracks!=null&&i<_tracks.Length?_tracks[i]:null;
                if(source.clip==null)Debug.LogError("Merged3 music track "+i+" is not assigned.",this);
            }
        }
        private void Update()
        {
            if(_world==null||_world.Flow.Player.Player==null)return;
            var state=_world.Flow.State;Vector3 p=_world.Flow.Player.Player.position;
            int boss=state==GameState.Playing?_world.ActiveBoss:-1;
            int region=state==GameState.Title||state==GameState.Complete?0:Merged3Rules.Region(p.x,p.y,p.z);
            // Pausing holds the battle selection; death/retry and leaving a fight release it.
            int target=state==GameState.Paused?_mix.Track:boss>=0?8+boss:region;
            float fade=Merged3Options.Current!=null?Merged3Options.Current.FadeSeconds:3f;
            _mix.Step(target,Time.unscaledDeltaTime,fade,boss>=0||_previousBoss!=boss);
            _previousBoss=boss;
            float duck=state==GameState.Paused?.25f:state==GameState.Dead?.18f:state==GameState.Complete?.6f:1f;
            _duck=Mathf.MoveTowards(_duck,duck,Time.unscaledDeltaTime*2f);
            // During a fight the battle track has to stay in front of the area loops.
            _battle=Mathf.MoveTowards(_battle,boss>=0?1f:0f,Time.unscaledDeltaTime);
            if(_ambience==null)_ambience=FindFirstObjectByType<AtmosphereAmbience>();
            if(_ambience!=null)_ambience.Duck=Mathf.Lerp(1f,.3f,_battle);
            float volume=(_volumes!=null?_volumes.MusicVolume:.65f)*Mathf.Lerp(.48f,.9f,_battle)*_duck;
            for(int i=0;i<_sources.Length;i++)
            {
                var source=_sources[i];if(source.clip==null)continue;
                float weight=_mix.Weight(i);source.volume=volume*Mathf.Sqrt(weight);
                if(weight>.0005f&&!source.isPlaying)
                {
                    source.time=i>=8?0f:(float)(AudioSettings.dspTime%source.clip.length);
                    source.Play();
                }
                else if(weight<=.0005f&&source.isPlaying)source.Stop();
            }
        }
        private void OnDisable(){foreach(var source in _sources)if(source!=null)source.Stop();if(_legacy!=null)_legacy.ExternalMusic=false;}
    }
}
