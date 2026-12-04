using UnityEngine;
using TMPro;

namespace LastKey
{
    public sealed class ArenaFactory
    {
        public GameObject Root;
        public Transform[] Characters = new Transform[4];
        public Renderer[] Collars = new Renderer[4];
        public Camera Camera;
        public TMP_Text Board;
        public Transform[] Stations=new Transform[4];
        public TMP_Text[] Screens=new TMP_Text[4];
        public Renderer[] Displays=new Renderer[4];
        public TouchKeyboardVisual[] TouchKeys=new TouchKeyboardVisual[4];
        readonly int[] priorErrors=new int[4],priorCombos=new int[4];
        readonly float[] errorUntil=new float[4],comboUntil=new float[4];
        public int HumanIndex;
        readonly Color metal = new Color(.11f,.14f,.17f);
        readonly Color cyan = new Color(.1f,.7f,.72f);
        public readonly Color[] Colors = {new Color(.20f,.84f,.81f),new Color(.30f,.55f,1f),new Color(.71f,.55f,1f),new Color(.96f,.71f,.33f)};
        // Single restrained palette: steel blues for the room, one cyan accent, player colours only on their own station.
        static readonly Color StripCyan=new Color(.30f,.78f,.86f),AmberSoft=new Color(.95f,.62f,.36f),IdleDisplay=new Color(.012f,.05f,.068f);
        Material Mat(Color c, bool glow=false)
        {
            return glow?VisualProps.Emissive(c,1.8f):VisualProps.EnvironmentSurface(c);
        }
        void Strip(string n,Transform t,Vector3 p,Vector3 s,Color c,float intensity=2.2f){VisualProps.Strip(n,t,p,s,c,intensity);}
        // Hairline outline on the floor around a station footprint, in the player's colour.
        void FloorFrame(Transform station,Color c)
        {
            const float y=.052f,w=.022f,h=.004f,x0=-1.12f,x1=1.12f,z0=-1.62f,z1=.52f;
            Strip("Station floor frame",station,new Vector3(0,y,z0),new Vector3(x1-x0,h,w),c,1.5f);
            Strip("Station floor frame",station,new Vector3(0,y,z1),new Vector3(x1-x0,h,w),c,1.5f);
            Strip("Station floor frame",station,new Vector3(x0,y,(z0+z1)*.5f),new Vector3(w,h,z1-z0),c,1.5f);
            Strip("Station floor frame",station,new Vector3(x1,y,(z0+z1)*.5f),new Vector3(w,h,z1-z0),c,1.5f);
            foreach(float x in new[]{x0,x1})foreach(float z in new[]{z0,z1})Strip("Station frame corner",station,new Vector3(x,y+.001f,z),new Vector3(.07f,h,.07f),c,2.6f);
        }
        void Lamp(string n,Transform parent,Vector3 position,Color color,float intensity,float range)
        {
            var obj=new GameObject(n,typeof(Light));obj.transform.SetParent(parent,false);obj.transform.localPosition=position;
            var light=obj.GetComponent<Light>();light.type=LightType.Point;light.color=color;light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
        }
        GameObject Shape(string name, PrimitiveType type, Transform parent, Vector3 p, Vector3 scale, Color c, bool glow=false)
        {
            var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=p;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=Mat(c,glow);return g;
        }
        GameObject Box(string n,Transform t,Vector3 p,Vector3 s,Color c,bool glow=false){return Shape(n,PrimitiveType.Cube,t,p,s,c,glow);}
        Transform Group(string n, Transform t){var g=new GameObject(n);g.transform.SetParent(t,false);return g.transform;}
        void Limb(string n,Transform t,Vector3 a,Vector3 b,float width,Color c)
        {
            var g=Shape(n,PrimitiveType.Cylinder,t,(a+b)*.5f,new Vector3(width,Vector3.Distance(a,b)*.5f,width),c);
            g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
        }
        public void Create(TMP_FontAsset font)
        {
            Root=new GameObject("Arena");var env=Group("Environment",Root.transform);
            var floor=Box("Floor",env,new Vector3(0,-.13f,0),new Vector3(13,.25f,10),metal);
            for(int x=-5;x<=5;x+=2)for(int z=-4;z<=4;z+=2)
                VisualProps.Fit("kenney-floor-panel",env,new Vector3(x,.022f,z),new Vector3(1.98f,.045f,1.98f),new Color(.12f,.155f,.21f),.62f,.18f);
            Box("Rear wall",env,new Vector3(0,2.1f,4.8f),new Vector3(13,4.3f,.2f),metal);
            Box("Left wall",env,new Vector3(-6.5f,2,0),new Vector3(.2f,4.2f,10),metal);
            Box("Right wall",env,new Vector3(6.5f,2,0),new Vector3(.2f,4.2f,10),metal);
            for(int x=-5;x<=5;x+=2)
                VisualProps.Fit(x==-1||x==1?"kenney-wall-detail":"kenney-wall",env,new Vector3(x,2.1f,4.62f),new Vector3(1.98f,4.2f,.22f),new Color(.30f,.36f,.44f),.42f,.1f);
            var door=VisualProps.Fit("kenney-door-double-closed",env,new Vector3(5.35f,1.45f,4.36f),new Vector3(1.5f,2.9f,.18f),new Color(.40f,.46f,.53f),.5f,.25f);
            for(int side=-1;side<=1;side+=2)for(int z=-3;z<=3;z+=2)
            {
                var wall=VisualProps.Fit("kenney-wall-detail",env,new Vector3(side*6.36f,2,z),new Vector3(1.98f,4,.22f),new Color(.25f,.32f,.40f),.42f,.1f);
                wall.transform.RotateAround(new Vector3(side*6.36f,2,z),Vector3.up,side*90);
            }
            VisualProps.Fit("Pipes",env,new Vector3(-4.6f,2.5f,4.48f),new Vector3(2.6f,2.2f,.18f),new Color(.22f,.29f,.35f));
            for(int side=-1;side<=1;side+=2)
            {
                VisualProps.Fit("Props_Shelf_Tall",env,new Vector3(side*5.25f,1.3f,3.9f),new Vector3(.9f,2.6f,.75f),new Color(.065f,.1f,.15f));
                VisualProps.Fit("Column_Slim",env,new Vector3(side*6.2f,2,3.9f),new Vector3(.32f,4,.35f),new Color(.16f,.22f,.29f));
                // Emergency lights kept as a quiet warm counterpoint, not a competing accent.
                Box("Emergency light housing",env,new Vector3(side*5.2f,3,4.5f),new Vector3(.62f,.09f,.05f),new Color(.05f,.06f,.07f));
                Strip("Emergency light",env,new Vector3(side*5.2f,3,4.47f),new Vector3(.5f,.035f,.02f),AmberSoft,1.6f);
            }
            // Architectural light lines: baseboards and a high cornice band frame the room without lighting it flatly.
            Strip("Rear baseboard light",env,new Vector3(0,.07f,4.47f),new Vector3(9.1f,.016f,.02f),StripCyan,1.7f);
            Strip("Rear cornice light",env,new Vector3(0,3.86f,4.47f),new Vector3(12.2f,.012f,.02f),StripCyan,1.3f);
            for(int side=-1;side<=1;side+=2)
            {
                Strip("Side baseboard light",env,new Vector3(side*6.2f,.07f,-.7f),new Vector3(.02f,.016f,8.2f),StripCyan,1.7f);
                Strip("Side cornice light",env,new Vector3(side*6.2f,3.86f,-.65f),new Vector3(.02f,.012f,8.4f),StripCyan,1.3f);
            }
            var stations=Group("Stations",Root.transform);
            for(int i=0;i<4;i++)
            {
                var station=Group("Station_P"+(i+1),stations);Stations[i]=station;
                VisualProps.Fit("SM_Desk",station,new Vector3(0,.56f,-.13f),new Vector3(2.05f,.84f,1.1f),new Color(.42f,.49f,.56f),.58f,.3f);
                // The player's display and input surface are built into the desktop.
                // No upright monitor, stand, separate keyboard or tower obstructs rivals.
                var terminal=Group("Integrated touch terminal",station);
                terminal.localPosition=new Vector3(0,.980f,-.33f);
                var bezel=Box("Touchscreen bezel",terminal,Vector3.zero,new Vector3(1.53f,.008f,.72f),new Color(.02f,.028f,.04f));
                bezel.GetComponent<Renderer>().sharedMaterial=VisualProps.EnvironmentSurface(new Color(.02f,.028f,.04f),false,.9f,.1f);
                var glass=Box("Integrated display glass",terminal,new Vector3(0,.004f,0),new Vector3(1.45f,.002f,.70f),IdleDisplay);
                Displays[i]=glass.GetComponent<Renderer>(); var displayMaterial=new Material(Shader.Find("Universal Render Pipeline/Unlit"));displayMaterial.color=IdleDisplay;Displays[i].sharedMaterial=displayMaterial;
                // Hairline edge light on the far side of the bezel, in the player's colour.
                Strip("Terminal edge light",terminal,new Vector3(0,.0045f,.357f),new Vector3(1.40f,.002f,.006f),Colors[i],1.6f);
                var screenText=new GameObject("Live touchscreen text",typeof(TextMeshPro));
                screenText.transform.SetParent(terminal,false);screenText.transform.localPosition=new Vector3(0,.007f,.145f);screenText.transform.localRotation=Quaternion.Euler(90,0,0);
                Screens[i]=screenText.GetComponent<TextMeshPro>();Screens[i].font=font;Screens[i].richText=false;Screens[i].fontSize=.55f;Screens[i].enableAutoSizing=true;Screens[i].fontSizeMin=.22f;Screens[i].fontSizeMax=.55f;Screens[i].textWrappingMode=TextWrappingModes.Normal;Screens[i].overflowMode=TextOverflowModes.Truncate;Screens[i].color=new Color(.8f,1,1);Screens[i].alignment=TextAlignmentOptions.Center;Screens[i].rectTransform.sizeDelta=new Vector2(1.32f,.28f);Screens[i].text="LAST KEY\nESTACIÓN LISTA";
                TouchKeys[i]=terminal.gameObject.AddComponent<TouchKeyboardVisual>();TouchKeys[i].Create(font,Colors[i]);
                Screens[i].fontSize=.60f;Screens[i].fontSizeMin=.35f;Screens[i].fontSizeMax=.60f;
                Screens[i].rectTransform.sizeDelta=new Vector2(1.32f,.39f);
                VisualProps.Fit("SM_Chair",station,new Vector3(0,.60f,-1.08f),new Vector3(.72f,1.20f,.72f),new Color(.16f,.21f,.28f),.36f,.08f);
                FloorFrame(station,Colors[i]);
                Box("Chair footrest",station,new Vector3(0,.18f,-.72f),new Vector3(.56f,.045f,.30f),metal);
                VisualProps.Restraint(station,new Vector3(0,.74f,-.99f),new Vector3(.46f,.065f,.30f));
                VisualProps.Restraint(station,new Vector3(0,.41f,-.80f),new Vector3(.47f,.045f,.21f));
                Characters[i]=CharacterFactory.Create(station,i,Colors[i],out Collars[i]);
            }
            var frame=Box("Scoreboard frame",env,new Vector3(0,2.55f,4.43f),new Vector3(4.5f,1.18f,.12f),new Color(.015f,.027f,.037f));
            frame.GetComponent<Renderer>().sharedMaterial=VisualProps.EnvironmentSurface(new Color(.015f,.027f,.037f),false,.88f,.2f);
            Strip("Scoreboard top light",env,new Vector3(0,3.13f,4.365f),new Vector3(4.3f,.008f,.01f),StripCyan,1.8f);
            Strip("Scoreboard bottom light",env,new Vector3(0,1.97f,4.365f),new Vector3(4.3f,.008f,.01f),StripCyan,1.1f);
            var board=new GameObject("Scoreboard",typeof(TextMeshPro));board.transform.SetParent(env,false);board.transform.localPosition=new Vector3(0,2.55f,4.34f);board.transform.localRotation=Quaternion.identity;
            Board=board.GetComponent<TextMeshPro>();Board.font=font;Board.fontSize=2.3f;Board.alignment=TextAlignmentOptions.Center;Board.color=cyan;Board.rectTransform.sizeDelta=new Vector2(4.3f,1.1f);Board.text="LAST KEY\n4 PARTICIPANTES · 5 RONDAS";
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.33f,.40f,.52f);RenderSettings.ambientEquatorColor=new Color(.20f,.26f,.35f);RenderSettings.ambientGroundColor=new Color(.10f,.13f,.18f);RenderSettings.ambientLight=new Color(.22f,.29f,.38f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Exponential;RenderSettings.fogColor=new Color(.026f,.042f,.062f);RenderSettings.fogDensity=.03f;
            // Key (cool, shadowed) + warm face fill + low wall washers so no surface falls to flat black.
            var lighting=Group("Lighting",Root.transform);var lightObj=new GameObject("Main",typeof(Light));lightObj.transform.SetParent(lighting);lightObj.transform.rotation=Quaternion.Euler(48,-25,0);var light=lightObj.GetComponent<Light>();light.type=LightType.Directional;light.intensity=1.05f;light.color=new Color(.86f,.92f,1);light.shadowBias=.035f;light.shadowNormalBias=.35f;light.shadows=LightShadows.Soft;light.shadowStrength=.85f;
            var fillObj=new GameObject("Face fill",typeof(Light));fillObj.transform.SetParent(lighting);fillObj.transform.rotation=Quaternion.Euler(30,180,0);var fill=fillObj.GetComponent<Light>();fill.type=LightType.Directional;fill.intensity=.34f;fill.color=new Color(1,.9f,.8f);
            var washColor=new Color(.42f,.70f,.82f);
            Lamp("Wall wash left",lighting,new Vector3(-5.5f,3.3f,-.8f),washColor,2.6f,6.5f);Lamp("Wall wash right",lighting,new Vector3(5.5f,3.3f,-.8f),washColor,2.6f,6.5f);
            Lamp("Rear wash left",lighting,new Vector3(-3.1f,3.4f,3.9f),washColor,2.2f,5.5f);Lamp("Rear wash right",lighting,new Vector3(3.1f,3.4f,3.9f),washColor,2.2f,5.5f);
            for(int i=0;i<4;i++)
            {
                var spot=new GameObject("Station practical light",typeof(Light));spot.transform.SetParent(Stations[i],false);spot.transform.localPosition=new Vector3(0,3,-.7f);spot.transform.localRotation=Quaternion.Euler(82,0,0);
                var lamp=spot.GetComponent<Light>();lamp.type=LightType.Spot;lamp.range=6;lamp.spotAngle=75;lamp.innerSpotAngle=38;lamp.intensity=2.1f;lamp.color=Color.Lerp(Color.white,Colors[i],.22f);
                // Coloured rim from behind the chair separates each participant from the dark room.
                Lamp("Station rim light",Stations[i],new Vector3(0,1.8f,-1.95f),Color.Lerp(Colors[i],Color.white,.15f),2.4f,2.4f);
                Strip("Desk accent inset",Stations[i],new Vector3(0,.87f,-.687f),new Vector3(1.65f,.012f,.005f),Colors[i],1.9f);
            }
            var cameraObj=new GameObject("Cam_Main",typeof(Camera),typeof(AudioListener));cameraObj.transform.SetParent(Root.transform);Camera=cameraObj.GetComponent<Camera>();Camera.fieldOfView=49;Camera.clearFlags=CameraClearFlags.SolidColor;Camera.backgroundColor=RenderSettings.fogColor;Camera.nearClipPlane=.05f;SetCamera(0);
            Arrange(0);
        }
        public void Arrange(int human)
        {
            HumanIndex=human;var positions=new[]{new Vector3(-1.0f,0,-2.3f),new Vector3(-3.5f,0,1.0f),new Vector3(0,0,3.0f),new Vector3(3.5f,0,1.0f)};
            var angles=new[]{0f,105f,135f,255f};int slot=1;
            for(int i=0;i<4;i++){int s=i==human?0:slot++;Stations[i].localPosition=positions[s];Stations[i].localRotation=Quaternion.Euler(0,angles[s],0);}
        }
        public void SetCamera(int view)
        {
            if(view==0) {Camera.transform.position=new Vector3(0,6.7f,-9.0f);Camera.transform.LookAt(new Vector3(0,.7f,1.4f));}
            else if(view==1) {Camera.transform.position=new Vector3(-4.3f,2.3f,-2.6f);Camera.transform.LookAt(new Vector3(-3.8f,1.2f,.7f));}
            else {int i=view-2;float x=(i-1.5f)*2.55f;Camera.transform.position=new Vector3(x+1.05f,1.75f,.3f);Camera.transform.LookAt(new Vector3(x,1.3f,-.94f));}
        }
        public void ShowOpening(float seconds)
        {
            string text=seconds<34?"":"[ NULL ]";
            for(int i=0;i<4;i++){
                TouchKeys[i].Power(seconds>=36);Screens[i].text=text;Screens[i].color=new Color(.72f,.95f,1);
                Displays[i].material.SetColor("_BaseColor",seconds<34?new Color(.006f,.008f,.012f):new Color(.015f,.06f,.09f));
            }
            Board.text=seconds<34?"":"[ NULL ]";
        }
        public void Animate(float time, LastKey.Core.Competition game)
        {
            for(int i=0;i<4;i++)
            {
                var p=game.Players[i];TouchKeys[i].Power(true);
                if(p.Errors>priorErrors[i])errorUntil[i]=time+.32f;
                if(p.Combo/20>priorCombos[i]/20)comboUntil[i]=time+.7f;
                priorErrors[i]=p.Errors;priorCombos[i]=p.Combo;
                // Flashes decay instead of switching off: a short HDR bloom on error, a softer glow on combo.
                float errorK=Mathf.Clamp01((errorUntil[i]-time)/.32f),comboK=Mathf.Clamp01((comboUntil[i]-time)/.7f);
                Color surface=Color.Lerp(IdleDisplay,Colors[i]*.35f,comboK*comboK);surface=Color.Lerp(surface,new Color(.9f,.06f,.12f),errorK*errorK);surface.a=1;
                Displays[i].material.SetColor("_BaseColor",surface);
                Color color=p.Danger>=80?new Color(.9f,.07f,.08f):p.Danger>=50?new Color(1,.55f,.06f):cyan;
                var spaceCollar=Collars[i].GetComponentInParent<ImportedSpaceCollar>();if(spaceCollar!=null)spaceCollar.SetDanger(color);else{var glow=color*(p.Danger>=80?2.6f+.8f*Mathf.Sin(time*9):2.2f);glow.a=1;Collars[i].material.SetColor("_BaseColor",glow);}

                var target=p.EchoAccepted&&!p.EchoResolved?Core.Competition.EchoText:game.Target(i);
                int cursor=p.EchoAccepted&&!p.EchoResolved?p.EchoCursor:p.Cursor;
                Screens[i].text=p.Name+"  "+(p.Eliminated?"FUERA DE RONDA":p.Wpm.ToString("0")+" WPM")+"\n"+(target.Length==0?"LISTO":game.Mode==Core.RoundMode.Memory&&game.Elapsed>=p.MemoryRevealUntil?"MEMORIA / TEXTO OCULTO":target.Substring(Mathf.Min(cursor,target.Length-1),Mathf.Min(72,target.Length-Mathf.Min(cursor,target.Length-1))))+"\n"+cursor+" / "+target.Length+"   "+p.RoundScore+" PTS";
                Screens[i].color=p.Eliminated||time<errorUntil[i]?new Color(1,.65f,.65f):time<comboUntil[i]?Color.white:new Color(.75f,1,1);
            }
            Board.text=game.Round==0?"LAST KEY\n4 PARTICIPANTES · 5 RONDAS":"LAST KEY / RONDA "+game.Round+"\n"+game.Players[0].Name+" "+(game.Players[0].TotalScore+(game.Phase==Core.Phase.Running?game.Players[0].RoundScore:0))+"   "+game.Players[1].Name+" "+(game.Players[1].TotalScore+(game.Phase==Core.Phase.Running?game.Players[1].RoundScore:0))+"\n"+game.Players[2].Name+" "+(game.Players[2].TotalScore+(game.Phase==Core.Phase.Running?game.Players[2].RoundScore:0))+"   "+game.Players[3].Name+" "+(game.Players[3].TotalScore+(game.Phase==Core.Phase.Running?game.Players[3].RoundScore:0));
            if(game.Phase==Core.Phase.Finished){var winner=game.Winners()[0];Board.text="THE LAST KEY\n"+winner.Name+" / "+winner.TotalScore+" PUNTOS";}
        }
    }
}
