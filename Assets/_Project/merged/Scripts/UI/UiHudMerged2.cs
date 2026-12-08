using Echoheart.Core;
using Echoheart.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echoheart.UI
{
    public sealed class UiHudMerged2
    {
        private readonly RectTransform _root, _healthFill, _healthTrail, _boss, _bossFill, _prompt, _mapWindow, _mapRect;
        private readonly Text _healthText, _powerText, _powerHint, _relicText, _objective, _promptText, _pieces, _bossName, _bossText, _mapHint, _zone;
        private readonly Text[] _bossStatus = new Text[4];
        private readonly Merged2Sigil _powerIcon;
        private readonly Merged2Minimap _map;
        private readonly SessionFlowV13 _flow;
        private readonly HealthBarV115 _vital = new HealthBarV115();
        private readonly RectTransform _crosshair, _objectivePanel, _hints;
        private readonly RectTransform[] _clusters;
        private readonly RectTransform _progressPanel, _relicPanel;
        private Merged2World _world;
        private bool _expanded, _ranged;
        private float _nextLabels;
        private int _lastPieces = -1;
        private float _hudScale = 1f;
        private readonly Color _ice = new Color(.47f,.85f,1f);

        public UiHudMerged2(UiFactoryMerged2 ui, RectTransform parent, SessionFlowV13 flow)
        {
            _flow = flow;
            _root = ui.Rect("Merged2 HUD",parent,0,0,1600,900,new Vector2(.5f,.5f));
            var vit = ui.Panel("Vitality",_root,24,-24,338,96,UiFactoryMerged2.Forest);
            Mark(ui,vit,Merged2Sigil.Mark.EchoHeart,16,-20,54,Color.white);
            ui.Label(vit,"V I T A L I T Y",86,-15,160,23,13,UiFactoryMerged2.Muted,true);
            _healthText = ui.Label(vit,"",242,-12,76,28,22,UiFactoryMerged2.Cream,true,TextAnchor.UpperRight);
            var track = ui.Panel("Vitality track",vit,86,-58,230,10,new Color(.11f,.19f,.23f));
            _healthTrail = ui.Panel("Recent damage",track,0,0,230,10,UiFactoryMerged2.Gold);
            _healthFill = ui.Panel("Vitality fill",track,0,0,230,10,UiFactoryMerged2.Mint);

            var hearts = ui.Panel("Echo Heart progress",_root,24,-136,338,146,UiFactoryMerged2.Forest);
            _progressPanel = hearts;
            _pieces = ui.Label(hearts,"ECHO HEART     0 / 4",18,-14,300,26,17,UiFactoryMerged2.Gold,true);
            for (int i=0;i<4;i++)
                _bossStatus[i] = ui.Label(hearts,Merged2World.BossNames[i].ToUpperInvariant(),18,-49-i*22,300,22,13,Merged2Minimap.BossColor(i));

            var power = ui.Panel("Held power",_root,24,24,338,98,UiFactoryMerged2.Forest,new Vector2(0,0));
            _powerIcon = Mark(ui,power,Merged2Sigil.Mark.Ice,18,-21,48,UiFactoryMerged2.Muted);
            _powerText = ui.Label(power,"NO POWER",84,-15,240,30,23,UiFactoryMerged2.Cream,true);
            _powerHint = ui.Label(power,"Hold RMB to borrow a power",84,-53,240,30,14,UiFactoryMerged2.Muted);

            _mapWindow = ui.Panel("Island atlas",_root,-24,-24,292,268,UiFactoryMerged2.Forest,new Vector2(1,1));
            ui.Label(_mapWindow,"ISLAND ATLAS",15,-12,220,24,14,UiFactoryMerged2.Gold,true);
            ui.Label(_mapWindow,"N",251,-12,24,24,14,UiFactoryMerged2.Mint,true,TextAnchor.MiddleCenter);
            _mapRect = ui.Rect("Terrain atlas",_mapWindow,14,-44,264,188);
            _mapRect.gameObject.AddComponent<RectMask2D>();
            _map = _mapRect.gameObject.AddComponent<Merged2Minimap>(); _map.raycastTarget=false;
            _mapHint = ui.Label(_mapWindow,"M  EXPAND MAP   ·   ◇ GUARDIAN",15,-239,264,22,12,UiFactoryMerged2.Muted);
            var relic = ui.Panel("Relics",_root,-24,-308,292,64,UiFactoryMerged2.Forest,new Vector2(1,1));
            _relicPanel = relic;
            Mark(ui,relic,Merged2Sigil.Mark.Relic,15,-17,30,UiFactoryMerged2.Gold);
            _relicText = ui.Label(relic,"RELICS     0 / 16",60,-18,214,30,18,UiFactoryMerged2.Cream,true);

            _objectivePanel = ui.Panel("Adventure objective",_root,0,28,580,80,UiFactoryMerged2.Forest,new Vector2(.5f,0));
            _zone = ui.Label(_objectivePanel,"THE ISLAND AWAITS",20,-11,540,22,12,UiFactoryMerged2.Mint,true,TextAnchor.MiddleCenter);
            _objective = ui.Label(_objectivePanel,"Four guardians. Your own path.",18,-35,544,35,20,UiFactoryMerged2.Cream,true,TextAnchor.MiddleCenter);
            _hints = ui.Rect("Keyboard hints",_root,0,5,750,20,new Vector2(.5f,0));
            ui.Label(_hints,"RMB  INHALE     LMB  USE POWER     SHIFT  RUN     SPACE  JUMP     E  INTERACT     ESC  PAUSE",0,0,750,20,12,UiFactoryMerged2.Muted,false,TextAnchor.MiddleCenter);

            _boss = ui.Panel("Guardian encounter",_root,0,-24,560,80,UiFactoryMerged2.Forest,new Vector2(.5f,1));
            _bossName = ui.Label(_boss,"",18,-12,400,25,17,UiFactoryMerged2.Cream,true);
            _bossText = ui.Label(_boss,"",410,-13,130,24,15,UiFactoryMerged2.Muted,false,TextAnchor.UpperRight);
            var bossTrack = ui.Panel("Guardian track",_boss,18,-53,524,8,new Color(.15f,.15f,.23f));
            _bossFill = ui.Panel("Guardian fill",bossTrack,0,0,524,8,new Color(.72f,.58f,.98f));
            _prompt = ui.Panel("Interaction prompt",_root,0,126,620,54,UiFactoryMerged2.Forest,new Vector2(.5f,0));
            _promptText = ui.Label(_prompt,"",18,-4,584,46,20,UiFactoryMerged2.Cream,true,TextAnchor.MiddleCenter);
            _crosshair = ui.Rect("Aim reticle",_root,0,0,16,16,new Vector2(.5f,.5f));
            ui.Icon(_crosshair,UiGlyphKindV16.None,0,0,16,UiFactoryMerged2.Cream);
            _boss.gameObject.SetActive(false); _prompt.gameObject.SetActive(false); _crosshair.gameObject.SetActive(false);
            _clusters = new[]{vit,hearts,power,_mapWindow,relic,_objectivePanel,_boss,_prompt};
        }

        private static Merged2Sigil Mark(UiFactoryMerged2 ui,Transform parent,Merged2Sigil.Mark kind,float x,float y,float size,Color tint)
        {
            var rect=ui.Rect(kind+" sigil",parent,x,y,size,size);
            var icon=rect.gameObject.AddComponent<Merged2Sigil>(); icon.Kind=kind; icon.color=tint; icon.raycastTarget=false; return icon;
        }
        public void State(GameState state,UiValuesV16 values)
        { _vital.Snap(); _root.gameObject.SetActive(state==GameState.Playing); if(state!=GameState.Playing) Expand(false); Apply(values); }
        public void Fit(float width,float height)
        { UiSurfaceV19 s=UiLayoutV19.Surface(width,height); _root.sizeDelta=new Vector2(s.Width,s.Height); _root.localScale=Vector3.one*s.Scale; }
        public void Apply(UiValuesV16 values)
        {
            _objectivePanel.gameObject.SetActive(values.Hints); _hints.gameObject.SetActive(values.Hints); _crosshair.gameObject.SetActive(values.Crosshair&&_ranged);
            _hudScale=values.HudScale;
            foreach(RectTransform rect in _clusters) rect.localScale=Vector3.one*(rect==_mapWindow&&_expanded?1f:values.HudScale);
            _progressPanel.anchoredPosition=new Vector2(24,-(40+96*values.HudScale));
            _relicPanel.anchoredPosition=new Vector2(-24,-(40+268*values.HudScale));
        }
        public void Health(int current,int maximum)
        { _vital.Observe(current,maximum); _healthText.text=current+" / "+maximum; _healthText.color=_vital.Low?UiFactoryMerged2.Coral:UiFactoryMerged2.Cream; }
        public void Power(AbilityDefinition ability)
        {
            AbilityType type=ability!=null?ability.Type:AbilityType.None;
            _ranged=type==AbilityType.Bow||type==AbilityType.Fire;
            _powerText.text=type==AbilityType.Bow?"ICE":type==AbilityType.None?"NO POWER":type.ToString().ToUpperInvariant();
            _powerHint.text=type==AbilityType.Bow?"LMB  Cast an icicle":type==AbilityType.Fire?"HOLD LMB  Flame breath":type==AbilityType.Sword?"LMB  Sweep your blade":"Hold RMB to borrow a power";
            _powerIcon.Kind=type==AbilityType.Sword?Merged2Sigil.Mark.Sword:type==AbilityType.Fire?Merged2Sigil.Mark.Fire:Merged2Sigil.Mark.Ice;
            _powerIcon.color=type==AbilityType.Bow?_ice:type==AbilityType.Fire?UiFactoryMerged2.Coral:type==AbilityType.Sword?UiFactoryMerged2.Gold:UiFactoryMerged2.Muted;
            _powerIcon.SetVerticesDirty();
        }
        public void Relics(int current,int maximum) => _relicText.text="RELICS     "+current+" / "+maximum;
        public void Prompt(string text) { _prompt.gameObject.SetActive(!string.IsNullOrWhiteSpace(text)); _promptText.text=text??string.Empty; }

        public void Tick(UiValuesV16 values)
        {
            _vital.Tick(Time.unscaledDeltaTime,values.ReduceMotion);
            _healthFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,230*_vital.Fraction);
            _healthTrail.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,230*_vital.Trail);
            if (_world==null) { _world=Object.FindFirstObjectByType<Merged2World>(); if(_world!=null)_map.Bind(_world); }
            if (_flow.State==GameState.Playing&&Keyboard.current!=null&&Keyboard.current.mKey.wasPressedThisFrame) Expand(!_expanded);
            if (_world==null||Time.unscaledTime<_nextLabels) return;
            _nextLabels=Time.unscaledTime+.1f;
            int active=_world.ActiveBoss;
            _boss.gameObject.SetActive(active>=0);
            if(active>=0)
            {
                var health=_world.BossHealth(active);
                _bossName.text=Merged2World.BossNames[active].ToUpperInvariant();
                if(health!=null){_bossText.text=health.Current+" / "+health.Max;_bossFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,524f*health.Current/Mathf.Max(1,health.Max));}
            }
            if(_lastPieces!=_world.Pieces)
            {
                _lastPieces=_world.Pieces; _pieces.text="ECHO HEART     "+_lastPieces+" / 4";
                for(int i=0;i<4;i++) { _bossStatus[i].text=(_world.Defeated(i)?"✓  ":"◇  ")+Merged2World.BossNames[i].ToUpperInvariant(); _bossStatus[i].color=_world.Defeated(i)?UiFactoryMerged2.Muted:Merged2Minimap.BossColor(i); }
            }
            if (_world.Flow.Player.Player==null) return;
            Vector3 player=_world.Flow.Player.Player.position;
            _zone.text=player.x>275?"SPRING GROTTO":player.x>126?"FROSTVEIL":player.z>65?"ELDERWOOD":player.x<-40&&player.z<-30?"AMBER GROVE":"ISLAND CLEARING";
            _objective.text=_world.PortalReady?"The Heart is whole. Enter the lake portal.":active>=0?"Weakness: "+Merged2World.Weaknesses[active]:"Choose any guardian · "+_world.Pieces+" / 4 restored";
        }
        private void Expand(bool expanded)
        {
            _expanded=expanded;
            _mapWindow.anchorMin=_mapWindow.anchorMax=_mapWindow.pivot=expanded?new Vector2(.5f,.5f):Vector2.one;
            _mapWindow.anchoredPosition=expanded?Vector2.zero:new Vector2(-24,-24);
            _mapWindow.sizeDelta=expanded?new Vector2(880,690):new Vector2(292,268);
            _mapWindow.localScale=Vector3.one*(expanded?1f:_hudScale);
            _mapRect.sizeDelta=expanded?new Vector2(852,598):new Vector2(264,188);
            _mapHint.rectTransform.anchoredPosition=new Vector2(15,expanded?-653:-239);
            _mapHint.rectTransform.sizeDelta=new Vector2(expanded?840:264,24);
            _mapHint.text=expanded?"M  CLOSE MAP     ◇ GUARDIANS     WHITE ARROW  YOU     CYAN GATE  FROSTVEIL SHORTCUT":"M  EXPAND MAP   ·   ◇ GUARDIAN";
            _mapWindow.SetAsLastSibling();
        }
    }
}
