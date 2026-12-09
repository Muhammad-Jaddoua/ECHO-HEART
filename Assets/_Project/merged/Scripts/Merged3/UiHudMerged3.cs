using Echoheart.Core;
using Echoheart.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Echoheart.UI
{
    public sealed class UiHudMerged3
    {
        private readonly RectTransform _root,_vitality,_progress,_mapWindow,_mapRect,_boss,_bossFill,_prompt,_objectivePanel,_hints,_crosshair;
        private readonly RectTransform[] _clusters;
        private readonly Text _healthText,_powerText,_powerHint,_relicText,_objective,_promptText,_pieces,_bossName,_bossText,_mapHint,_mapTitle,_zone;
        private readonly Text[] _bossStatus=new Text[4];
        private readonly Merged3Sigil _powerIcon;
        private readonly Merged3Hearts _hearts;
        private readonly Merged3Minimap _map;
        private readonly SessionFlowV13 _flow;
        private Merged3World _world;
        private bool _expanded,_ranged;
        private int _rows=1,_lastPieces=-1;
        private float _hudScale=1,_mapScale=1,_nextLabels;
        public UiHudMerged3(UiFactoryMerged3 ui,RectTransform parent,SessionFlowV13 flow)
        {
            _flow=flow;_root=ui.Rect("Merged3 HUD",parent,0,0,1600,900,new Vector2(.5f,.5f));
            _vitality=ui.Panel("Heart containers",_root,24,-24,338,104,UiFactoryMerged3.Forest);
            ui.Label(_vitality,"L I F E",18,-12,160,24,13,UiFactoryMerged3.Muted,true);
            _healthText=ui.Label(_vitality,"",210,-12,110,24,14,UiFactoryMerged3.Cream,true,TextAnchor.UpperRight);
            _hearts=ui.Rect("Life hearts",_vitality,12,-43,310,34).gameObject.AddComponent<Merged3Hearts>();_hearts.raycastTarget=false;
            _progress=ui.Panel("Guardian echoes",_root,24,-144,338,110,UiFactoryMerged3.Forest);
            _pieces=ui.Label(_progress,"ECHOES     0 / 4",18,-12,302,24,14,UiFactoryMerged3.Gold,true);
            string[] shortNames={"STONE","CINDER","FROST","STARS"};
            for(int i=0;i<4;i++)_bossStatus[i]=ui.Label(_progress,shortNames[i],16+i*79,-52,75,30,12,Merged3Minimap.BossColor(i),true,TextAnchor.MiddleCenter);
            var power=ui.Panel("Borrowed power",_root,24,24,338,92,UiFactoryMerged3.Forest,new Vector2(0,0));
            _powerIcon=ui.Sigil(power,Merged3Sigil.Mark.Ice,18,-22,43,UiFactoryMerged3.Muted);
            _powerText=ui.Label(power,"NO POWER",82,-14,240,28,22,UiFactoryMerged3.Cream,true);
            _powerHint=ui.Label(power,"Hold RMB to borrow a power",82,-50,240,26,13,UiFactoryMerged3.Muted);
            _mapWindow=ui.Panel("Living atlas",_root,-24,-24,306,306,UiFactoryMerged3.Forest,Vector2.one);
            _mapTitle=ui.Label(_mapWindow,"THE ISLAND",16,-12,242,24,14,UiFactoryMerged3.Gold,true);
            ui.Label(_mapWindow,"N ↑",257,-12,38,24,13,UiFactoryMerged3.Mint,true,TextAnchor.MiddleCenter);
            _mapRect=ui.Rect("Colored terrain",_mapWindow,12,-44,282,224);_mapRect.gameObject.AddComponent<RectMask2D>();
            _map=_mapRect.gameObject.AddComponent<Merged3Minimap>();_map.raycastTarget=false;
            _mapHint=ui.Label(_mapWindow,"M  EXPAND     ◆ GUARDIAN    ▲ YOU",14,-278,278,20,11,UiFactoryMerged3.Muted);
            _relicText=ui.Label(_root,"◇  0 / 16 RELICS",-24,30,280,28,17,UiFactoryMerged3.Gold,true,TextAnchor.MiddleRight);
            _relicText.rectTransform.anchorMin=_relicText.rectTransform.anchorMax=_relicText.rectTransform.pivot=new Vector2(1,0);
            _objectivePanel=ui.Panel("Current journey",_root,0,28,590,76,UiFactoryMerged3.Forest,new Vector2(.5f,0));
            _zone=ui.Label(_objectivePanel,"THE ISLAND AWAITS",18,-10,554,20,12,UiFactoryMerged3.Mint,true,TextAnchor.MiddleCenter);
            _objective=ui.Label(_objectivePanel,"Choose your own path.",18,-34,554,31,19,UiFactoryMerged3.Cream,true,TextAnchor.MiddleCenter);
            _hints=ui.Rect("Control hints",_root,0,5,760,18,new Vector2(.5f,0));
            ui.Label(_hints,"RMB  INHALE     LMB  POWER     SHIFT  RUN     CTRL  ROLL     SPACE  JUMP     E  INTERACT     M  MAP     ESC  PAUSE",0,0,760,18,11,UiFactoryMerged3.Muted,false,TextAnchor.MiddleCenter);
            _boss=ui.Panel("Guardian encounter",_root,0,-24,560,76,UiFactoryMerged3.Forest,new Vector2(.5f,1));
            _bossName=ui.Label(_boss,"",18,-12,390,25,17,UiFactoryMerged3.Cream,true);
            _bossText=ui.Label(_boss,"",410,-14,132,24,14,UiFactoryMerged3.Muted,false,TextAnchor.UpperRight);
            var track=ui.Panel("Guardian track",_boss,18,-53,524,7,new Color(.15f,.16f,.22f));
            _bossFill=ui.Panel("Guardian health",track,0,0,524,7,UiFactoryMerged3.Coral);
            _prompt=ui.Panel("Interaction",_root,0,124,620,52,UiFactoryMerged3.Forest,new Vector2(.5f,0));
            _promptText=ui.Label(_prompt,"",18,-4,584,44,19,UiFactoryMerged3.Cream,true,TextAnchor.MiddleCenter);
            _crosshair=ui.Rect("Aim reticle",_root,0,0,16,16,new Vector2(.5f,.5f));ui.Icon(_crosshair,UiGlyphKindV16.None,0,0,16,UiFactoryMerged3.Cream);
            _boss.gameObject.SetActive(false);_prompt.gameObject.SetActive(false);_crosshair.gameObject.SetActive(false);
            _clusters=new[]{_vitality,_progress,power,_mapWindow,_objectivePanel,_boss,_prompt};
        }
        public void State(GameState state,UiValuesV16 values){_root.gameObject.SetActive(state==GameState.Playing);if(state!=GameState.Playing)Expand(false);Apply(values);}
        public void Fit(float width,float height){var s=UiLayoutV19.Surface(width,height);_root.sizeDelta=new Vector2(s.Width,s.Height);_root.localScale=Vector3.one*s.Scale;}
        public void Apply(UiValuesV16 values)
        {
            _objectivePanel.gameObject.SetActive(values.Hints);_hints.gameObject.SetActive(values.Hints);_crosshair.gameObject.SetActive(values.Crosshair&&_ranged);
            _hudScale=values.HudScale;_mapScale=Merged3Options.Current!=null?Merged3Options.Current.MapScale:1;
            foreach(var rect in _clusters)rect.localScale=Vector3.one*(rect==_mapWindow?(_expanded?1:_hudScale*_mapScale):_hudScale);
            _progress.anchoredPosition=new Vector2(24,-(40+(70+_rows*34)*_hudScale));
        }
        public void Health(int current,int maximum)
        {
            _hearts.Observe(current,maximum);_healthText.text=current+" / "+maximum;
            _rows=Merged3Rules.HeartRows(maximum);_vitality.sizeDelta=new Vector2(338,70+_rows*34);
            _hearts.rectTransform.sizeDelta=new Vector2(310,_rows*34);
            _progress.anchoredPosition=new Vector2(24,-(40+(70+_rows*34)*_hudScale));
        }
        public void Power(AbilityDefinition ability)
        {
            var type=ability!=null?ability.Type:AbilityType.None;_ranged=type==AbilityType.Bow||type==AbilityType.Fire;
            _powerText.text=type==AbilityType.Bow?"ICE":type==AbilityType.None?"NO POWER":type.ToString().ToUpperInvariant();
            _powerHint.text=type==AbilityType.Bow?"LMB  Cast an icicle":type==AbilityType.Fire?"HOLD LMB  Flame breath":type==AbilityType.Sword?"LMB  Sweep your blade":"Hold RMB to borrow a power";
            _powerIcon.Kind=type==AbilityType.Sword?Merged3Sigil.Mark.Sword:type==AbilityType.Fire?Merged3Sigil.Mark.Fire:Merged3Sigil.Mark.Ice;
            _powerIcon.color=type==AbilityType.Bow?new Color(.47f,.85f,1):type==AbilityType.Fire?UiFactoryMerged3.Coral:type==AbilityType.Sword?UiFactoryMerged3.Gold:UiFactoryMerged3.Muted;_powerIcon.SetVerticesDirty();
        }
        public void Relics(int current,int maximum)=>_relicText.text="◇  "+current+" / "+maximum+" RELICS";
        public void Prompt(string text){_prompt.gameObject.SetActive(!string.IsNullOrWhiteSpace(text));_promptText.text=text??"";}
        public void Tick(UiValuesV16 values)
        {
            _hearts.Tick(values.ReduceMotion);
            if(_world==null){_world=Object.FindFirstObjectByType<Merged3World>();if(_world!=null)_map.Bind(_world);}
            bool map=(Keyboard.current!=null&&Keyboard.current.mKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.selectButton.wasPressedThisFrame);
            if(_flow.State==GameState.Playing&&map)Expand(!_expanded);
            float mapScale=Merged3Options.Current!=null?Merged3Options.Current.MapScale:1;
            if(!Mathf.Approximately(mapScale,_mapScale))Apply(values);
            if(_world==null||Time.unscaledTime<_nextLabels)return;_nextLabels=Time.unscaledTime+.1f;
            int active=_world.ActiveBoss;_boss.gameObject.SetActive(active>=0);
            if(active>=0)
            {var hp=_world.BossHealth(active);_bossName.text=Merged3World.BossNames[active].ToUpperInvariant();if(hp!=null){_bossText.text=hp.Current+" / "+hp.Max;_bossFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,524f*hp.Current/Mathf.Max(1,hp.Max));}}
            if(_lastPieces!=_world.Pieces)
            {
                _lastPieces=_world.Pieces;_pieces.text="ECHOES     "+_lastPieces+" / 4";string[] names={"STONE","CINDER","FROST","STARS"};
                for(int i=0;i<4;i++){_bossStatus[i].text=(_world.Defeated(i)?"✓ ":"◇ ")+names[i];_bossStatus[i].color=_world.Defeated(i)?UiFactoryMerged3.Muted:Merged3Minimap.BossColor(i);}
            }
            Vector3 p=_flow.Player.Player.position;int area=Merged3Rules.Region(p.x,p.y,p.z);
            string[] places={"MEADOW CLEARING","AMBER WOODLAND","HEART LAKE","ELDERWOOD","HIGH MEADOWS","FROSTVEIL","CELESTIAL CLEARING","SPRING GROTTO"};
            _zone.text=places[area]+(Merged3Biome.IsSlippery(p)&&area==5?"  ·  SLIPPERY ICE":"");
            _mapTitle.text=_world.InSecret?"GROTTO · LOCAL MAP":"THE ISLAND";
            _mapHint.text=_expanded?(_world.InSecret?"M  CLOSE     LOCAL CHART · SURFACE MAP RETURNS WHEN YOU LEAVE":"M  CLOSE     GREEN WOODLAND · AMBER GROVE · BLUE WATER · WHITE SNOW · ◆ GUARDIANS"):"M  EXPAND     ◆ GUARDIAN    ▲ YOU";
            _objective.text=_world.PortalReady?"The Heart is whole. Enter the lake portal.":active>=0?"Weakness: "+Merged3World.Weaknesses[active]:"Choose any guardian · "+_world.Pieces+" / 4 restored";
        }
        private void Expand(bool expanded)
        {
            _expanded=expanded;_mapWindow.anchorMin=_mapWindow.anchorMax=_mapWindow.pivot=expanded?new Vector2(.5f,.5f):Vector2.one;
            _mapWindow.anchoredPosition=expanded?Vector2.zero:new Vector2(-24,-24);_mapWindow.sizeDelta=expanded?new Vector2(870,730):new Vector2(306,306);
            _mapRect.sizeDelta=expanded?new Vector2(846,638):new Vector2(282,224);
            _mapHint.rectTransform.anchoredPosition=new Vector2(14,expanded?-694:-278);_mapHint.rectTransform.sizeDelta=new Vector2(expanded?842:278,24);
            _mapWindow.localScale=Vector3.one*(expanded?1:_hudScale*_mapScale);_mapWindow.SetAsLastSibling();
        }
    }
}
