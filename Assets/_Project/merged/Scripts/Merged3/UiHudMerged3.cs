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
        private bool _hintsOn=true;
        private readonly Text _bossWeak;
        private readonly Text _powerText,_powerHint,_relicText,_objective,_promptText,_bossName,_bossText,_mapHint,_mapTitle,_zone;
        private readonly Merged4EchoHeart _echo;
        private readonly Text _north;
        private readonly RectTransform _relics;
        private readonly Graphic[] _mapChrome;
        private int _lastRelics;
        private float _relicChanged=-9;
        private readonly Merged3Sigil _powerIcon;
        private readonly Merged3Hearts _hearts;
        private readonly Merged3Minimap _map;
        private readonly SessionFlowV13 _flow;
        private Merged3World _world;
        private bool _expanded,_ranged;
        private int _rows=1;
        private float _hudScale=1,_mapScale=1,_nextLabels;
        public UiHudMerged3(UiFactoryMerged3 ui,RectTransform parent,SessionFlowV13 flow)
        {
            _flow=flow;_root=ui.Rect("Merged3 HUD",parent,0,0,1600,900,new Vector2(.5f,.5f));
            // Hearts and the Island Heart float on the screen itself, with no panel behind them.
            _vitality=ui.Rect("Heart containers",_root,24,-22,620,HeartRow);
            _hearts=ui.Rect("Life hearts",_vitality,0,0,620,HeartRow).gameObject.AddComponent<Merged3Hearts>();_hearts.raycastTarget=false;
            _progress=ui.Rect("Island Heart",_root,24,-96,400,256);
            _echo=new Merged4EchoHeart(ui,_progress);
            var power=ui.Panel("Borrowed power",_root,24,24,338,92,UiFactoryMerged3.Forest,new Vector2(0,0));
            _powerIcon=ui.Sigil(power,Merged3Sigil.Mark.Ice,18,-22,43,UiFactoryMerged3.Muted);
            _powerText=ui.Label(power,"NO POWER",82,-14,240,28,22,UiFactoryMerged3.Cream,true);
            _powerHint=ui.Label(power,"Hold RMB to borrow a power",82,-50,240,26,13,UiFactoryMerged3.Muted);
            _mapWindow=ui.Panel("Living atlas",_root,-24,-24,264,264,UiFactoryMerged3.Forest,Vector2.one);
            _mapTitle=ui.Label(_mapWindow,"THE ISLAND",16,-12,242,24,14,UiFactoryMerged3.Gold,true);
            _mapRect=ui.Rect("Colored terrain",_mapWindow,0,0,264,264);_mapRect.gameObject.AddComponent<RectMask2D>();
            _map=_mapRect.gameObject.AddComponent<Merged3Minimap>();_map.raycastTarget=false;
            _mapHint=ui.Label(_mapWindow,"M  CLOSE",14,-694,842,24,11,UiFactoryMerged3.Muted);
            _north=ui.Label(_mapWindow,"N",0,0,30,30,20,UiFactoryMerged3.Gold,true,TextAnchor.MiddleCenter);
            Edge(_north);
            _north.rectTransform.anchorMin=_north.rectTransform.anchorMax=_north.rectTransform.pivot=new Vector2(.5f,.5f);
            // The relic counter: a gem and a large count, popping each time one is found.
            _relics=ui.Rect("Relic counter",_root,-28,30,250,72,new Vector2(1,0));
            var gem=ui.Rect("Gem",_relics,0,0,40,40,new Vector2(0,.5f));gem.pivot=new Vector2(.5f,.5f);gem.anchoredPosition=new Vector2(34,0);gem.localRotation=Quaternion.Euler(0,0,45);
            ui.Paint(gem,new Color(.08f,.05f,.02f),6);
            var gemFace=ui.Rect("Gem face",gem,0,0,32,32,new Vector2(.5f,.5f));ui.Paint(gemFace,new Color(.98f,.72f,.22f),4);
            var gemShine=ui.Rect("Gem shine",gem,-4,4,15,15,new Vector2(.5f,.5f));ui.Paint(gemShine,new Color(1,.94f,.62f),3);
            _relicText=ui.Label(_relics,"0 / 16",70,0,180,48,40,UiFactoryMerged3.Cream,true,TextAnchor.MiddleLeft);Edge(_relicText);
            Edge(ui.Label(_relics,"R E L I C S",72,-46,180,22,15,UiFactoryMerged3.Gold,true));
            _mapChrome=_mapWindow.GetComponentsInChildren<UiRoundedV16>(true);
            _objectivePanel=ui.Panel("Current journey",_root,0,28,590,76,UiFactoryMerged3.Forest,new Vector2(.5f,0));
            _zone=ui.Label(_objectivePanel,"THE ISLAND AWAITS",18,-10,554,20,12,UiFactoryMerged3.Mint,true,TextAnchor.MiddleCenter);
            _objective=ui.Label(_objectivePanel,"Choose your own path.",18,-34,554,31,19,UiFactoryMerged3.Cream,true,TextAnchor.MiddleCenter);
            _hints=ui.Rect("Control hints",_root,0,5,760,18,new Vector2(.5f,0));
            ui.Label(_hints,"RMB  INHALE     LMB  POWER     SHIFT  RUN     CTRL  ROLL     SPACE  JUMP     E  INTERACT     M  MAP     ESC  PAUSE",0,0,760,18,11,UiFactoryMerged3.Muted,false,TextAnchor.MiddleCenter);
            // Slim on purpose: just the name, the weakness and the health, so the fight stays in view.
            _boss=ui.Panel("Guardian encounter",_root,0,-24,560,42,UiFactoryMerged3.Forest,new Vector2(.5f,1));
            _bossName=ui.Label(_boss,"",18,-6,260,20,15,UiFactoryMerged3.Cream,true);
            _bossWeak=ui.Label(_boss,"",250,-8,200,18,12,UiFactoryMerged3.Mint,true,TextAnchor.UpperCenter);
            _bossText=ui.Label(_boss,"",424,-8,118,18,13,UiFactoryMerged3.Muted,false,TextAnchor.UpperRight);
            var track=ui.Panel("Guardian track",_boss,18,-31,524,5,new Color(.15f,.16f,.22f));
            _bossFill=ui.Panel("Guardian health",track,0,0,524,5,UiFactoryMerged3.Coral);
            _prompt=ui.Panel("Interaction",_root,0,124,620,52,UiFactoryMerged3.Forest,new Vector2(.5f,0));
            _promptText=ui.Label(_prompt,"",18,-4,584,44,19,UiFactoryMerged3.Cream,true,TextAnchor.MiddleCenter);
            _crosshair=ui.Rect("Aim reticle",_root,0,0,16,16,new Vector2(.5f,.5f));ui.Icon(_crosshair,UiGlyphKindV16.None,0,0,16,UiFactoryMerged3.Cream);
            _boss.gameObject.SetActive(false);_prompt.gameObject.SetActive(false);_crosshair.gameObject.SetActive(false);
            _clusters=new[]{_vitality,_progress,power,_mapWindow,_objectivePanel,_boss,_prompt,_relics};
            Expand(false);
        }
        private const float HeartRow=62;
        private static void Edge(Text text)
        {var outline=text.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.02f,.03f,.05f,.95f);outline.effectDistance=new Vector2(1.8f,-1.8f);}
        private void PlaceEchoes()=>_progress.anchoredPosition=new Vector2(24,-(30+_rows*HeartRow*_hudScale));
        public void State(GameState state,UiValuesV16 values){_root.gameObject.SetActive(state==GameState.Playing);if(state!=GameState.Playing)Expand(false);Apply(values);}
        public void Fit(float width,float height){var s=UiLayoutV19.Surface(width,height);_root.sizeDelta=new Vector2(s.Width,s.Height);_root.localScale=Vector3.one*s.Scale;}
        public void Apply(UiValuesV16 values)
        {
            _hintsOn=values.Hints;_objectivePanel.gameObject.SetActive(values.Hints&&_world!=null&&_world.PortalReady);_hints.gameObject.SetActive(values.Hints);_crosshair.gameObject.SetActive(values.Crosshair&&_ranged);
            _hudScale=values.HudScale;_mapScale=Merged3Options.Current!=null?Merged3Options.Current.MapScale:1;
            foreach(var rect in _clusters)rect.localScale=Vector3.one*(rect==_mapWindow?(_expanded?1:_hudScale*_mapScale):_hudScale);
            PlaceEchoes();
        }
        public void Health(int current,int maximum)
        {
            _hearts.Observe(current,maximum);
            _rows=Merged3Rules.HeartRows(maximum);_vitality.sizeDelta=new Vector2(620,_rows*HeartRow);
            _hearts.rectTransform.sizeDelta=new Vector2(620,_rows*HeartRow);
            PlaceEchoes();
        }
        public void Power(AbilityDefinition ability)
        {
            var type=ability!=null?ability.Type:AbilityType.None;_ranged=type==AbilityType.Bow||type==AbilityType.Fire;
            _powerText.text=type==AbilityType.Bow?"ICE":type==AbilityType.None?"NO POWER":type.ToString().ToUpperInvariant();
            _powerHint.text=type==AbilityType.Bow?"LMB  Cast an icicle":type==AbilityType.Fire?"HOLD LMB  Flame breath":type==AbilityType.Sword?"LMB  Sweep your blade":"Hold RMB to borrow a power";
            _powerIcon.Kind=type==AbilityType.Sword?Merged3Sigil.Mark.Sword:type==AbilityType.Fire?Merged3Sigil.Mark.Fire:Merged3Sigil.Mark.Ice;
            _powerIcon.color=type==AbilityType.Bow?new Color(.47f,.85f,1):type==AbilityType.Fire?UiFactoryMerged3.Coral:type==AbilityType.Sword?UiFactoryMerged3.Gold:UiFactoryMerged3.Muted;_powerIcon.SetVerticesDirty();
        }
        public void Relics(int current,int maximum)
        {
            _relicText.text=current+" / "+maximum;
            if(current>_lastRelics)_relicChanged=Time.unscaledTime;
            _lastRelics=current;
        }
        public void Prompt(string text){_prompt.gameObject.SetActive(!string.IsNullOrWhiteSpace(text));_promptText.text=text??"";}
        public void Tick(UiValuesV16 values)
        {
            _hearts.Tick(values.ReduceMotion);
            _echo.Tick(values.ReduceMotion);
            float found=Time.unscaledTime-_relicChanged;
            _relics.localScale=Vector3.one*(_hudScale*(1+(!values.ReduceMotion&&found<.6f?Mathf.Sin(found/.6f*Mathf.PI)*.3f:0)));
            if(!_expanded&&Camera.main!=null)
            {
                // North rides around the rim as the map turns.
                float yaw=Camera.main.transform.eulerAngles.y*Mathf.Deg2Rad;
                _north.rectTransform.anchoredPosition=new Vector2(-Mathf.Sin(yaw),Mathf.Cos(yaw))*124f;
            }
            if(_world==null){_world=Object.FindFirstObjectByType<Merged3World>();if(_world!=null)_map.Bind(_world);}
            bool map=(Keyboard.current!=null&&Keyboard.current.mKey.wasPressedThisFrame)||(Gamepad.current!=null&&Gamepad.current.selectButton.wasPressedThisFrame);
            if(_flow.State==GameState.Playing&&map)Expand(!_expanded);
            float mapScale=Merged3Options.Current!=null?Merged3Options.Current.MapScale:1;
            if(!Mathf.Approximately(mapScale,_mapScale))Apply(values);
            if(_world==null||Time.unscaledTime<_nextLabels)return;_nextLabels=Time.unscaledTime+.1f;
            int active=_world.ActiveBoss;_boss.gameObject.SetActive(active>=0);
            // The journey panel only speaks once the echoes are collected; before that it was just noise.
            _objectivePanel.gameObject.SetActive(_hintsOn&&_world.PortalReady&&!Merged4Tunnel.Inside);
            if(active>=0)
            {var hp=_world.BossHealth(active);_bossWeak.text=active==3?"NO WEAKNESS":"WEAK TO "+Merged3World.Weaknesses[active];_bossName.text=Merged3World.BossNames[active].ToUpperInvariant();if(hp!=null){_bossText.text=hp.Current+" / "+hp.Max;_bossFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,524f*hp.Current/Mathf.Max(1,hp.Max));}}
            for(int i=0;i<4;i++)_echo.Set(i,_world.Placed(i)?Merged4EchoHeart.Piece.Restored:_world.Defeated(i)?Merged4EchoHeart.Piece.Collected:Merged4EchoHeart.Piece.Empty);
            Vector3 p=_flow.Player.Player.position;int area=Merged3Rules.Region(p.x,p.y,p.z);
            string[] places={"MEADOW CLEARING","AMBER WOODLAND","HEART LAKE","ELDERWOOD","HIGH MEADOWS","FROSTVEIL","CELESTIAL CLEARING","SPRING GROTTO"};
            _zone.text=places[area]+(Merged3Biome.IsSlippery(p)&&area==5?"  ·  SLIPPERY ICE":"");
            _mapTitle.text=_world.InSecret?"GROTTO · LOCAL MAP":"THE ISLAND";
            _mapHint.text=_world.InSecret?"M  CLOSE     LOCAL CHART · SURFACE MAP RETURNS WHEN YOU LEAVE":"M  CLOSE     GREEN WOODLAND · AMBER GROVE · BLUE WATER · WHITE SNOW · ◆ GUARDIANS";
            _objective.text=_world.HasGate&&_world.PortalOpen?"The portal is open. Step through.":_world.PortalReady?(_world.HasGate?"Set the echoes into the gate on the lake.":"The Heart is whole. Enter the lake portal."):string.Empty;
        }
        private void Expand(bool expanded)
        {
            _expanded=expanded;_mapWindow.anchorMin=_mapWindow.anchorMax=_mapWindow.pivot=expanded?new Vector2(.5f,.5f):Vector2.one;
            _mapWindow.anchoredPosition=expanded?Vector2.zero:new Vector2(-24,-24);_mapWindow.sizeDelta=expanded?new Vector2(870,730):new Vector2(264,264);
            _mapRect.anchoredPosition=expanded?new Vector2(12,-44):Vector2.zero;
            _mapRect.sizeDelta=expanded?new Vector2(846,638):new Vector2(264,264);
            // Collapsed it is a bare round dial; opened it is the full north-up chart in a panel.
            foreach(var graphic in _mapChrome)graphic.enabled=expanded;
            _mapTitle.enabled=_mapHint.enabled=expanded;_north.enabled=!expanded;
            _map.Round=!expanded;
            _mapWindow.localScale=Vector3.one*(expanded?1:_hudScale*_mapScale);_mapWindow.SetAsLastSibling();
        }
    }
}
