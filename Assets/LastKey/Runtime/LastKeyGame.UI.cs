using System;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using LastKey.Core;

namespace LastKey {
public sealed partial class LastKeyGame {
 readonly Color paper=new Color(.918f,.953f,.965f),softWhite=new Color(.75f,.83f,.88f),gold=new Color(.90f,.68f,.39f),coral=new Color(.93f,.53f,.57f);
 static readonly CultureInfo numberCulture=CultureInfo.GetCultureInfo("es-PE");
 GameObject chrome,soundPopup,echoActions;Sprite pill,lightWash,darkWash;TMP_Text clockText,scoreText,speedText,accuracyText,errorText,comboText,typingHint,totalText,chaosText;
 TMP_Text[] raceNames=new TMP_Text[4],racePoints=new TMP_Text[4];Image[] raceBars=new Image[4],roundMarks=new Image[5];
 Button acceptButton,ignoreButton;float comboPulseAt=-100,errorPulseUntil;bool soundPausedGame;TMP_Text masterPercent,musicPercent;
 // Animated HUD state: rows glide between ranks, numbers count toward their target, bars ease.
 readonly RectTransform[] raceRows=new RectTransform[4];readonly Image[] raceHeads=new Image[4];readonly float[] shownPoints=new float[4];
 Image dangerHead;ScreenFade fade;float shownRound,shownDanger;
 string Points(int value)=>value.ToString("N0",numberCulture);
 string ModeName(RoundMode mode)=>mode switch{RoundMode.Classic=>"Classic",RoundMode.Code=>"Code",RoundMode.Numbers=>"Numbers",RoundMode.Memory=>"Memory",RoundMode.SuddenDeath=>"Sudden Death",RoundMode.Chaos=>"Chaos",_=>"Classic"};
 string ChaosLine()=>Game.Chaos switch{
  ChaosModifier.Overload=>"CHAOS  //  SOBRECARGA  ·  cada error suma ×"+rules.chaosOverloadMultiplier+" Danger",
  ChaosModifier.Rush=>"CHAOS  //  PRISA  ·  ronda de "+Mathf.RoundToInt(Game.RoundDuration)+" s",
  ChaosModifier.EchoStorm=>"CHAOS  //  TORMENTA ECHO  ·  aparece antes y vale "+Game.EchoReward+" pts",
  ChaosModifier.SlowRecovery=>"CHAOS  //  LASTRE  ·  recuperación de Danger ×"+rules.chaosRecoveryScale,
  _=>""};
 TMP_Text Text(string name,string text,float x,float y,float w,float h,float size,Color color,Transform parent=null,TextAlignmentOptions align=TextAlignmentOptions.TopLeft){var label=Label(name,text,x,y,w,h,size,color,parent);label.alignment=align;label.margin=Vector4.zero;return label;}
 Sprite Gradient(bool light){var tex=new Texture2D(light?128:1,light?1:128,TextureFormat.RGBA32,false);tex.wrapMode=TextureWrapMode.Clamp;for(int i=0;i<128;i++){float t=i/127f;var c=light?paper:Color.black;c.a=light?1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.80f,t)):(t<.18f?Mathf.Lerp(.8f,.10f,t/.18f):t>.65f?Mathf.Lerp(.08f,.44f,(t-.65f)/.35f):.08f);if(light)tex.SetPixel(i,0,c);else tex.SetPixel(0,i,c);}tex.Apply();return Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f));}
 // Fully rounded, supersampled (crisp at any resolution); sliced for buttons, simple for icons and slider handles.
 Sprite Pill()=>MenuTheme.Rounded(30);
 Image Rule(string name,float x,float y,float w,Color color,Transform parent){return Panel(name,x,y,w,2,color,parent).GetComponent<Image>();}
 Button ActionButton(string text,float x,float y,float w,Action action,Transform parent=null,Color? background=null,bool quiet=false){var host=Panel(text,x,y,w,66,quiet?new Color(1,1,1,.001f):background??new Color(.17f,.35f,.41f),parent??menu);var image=host.GetComponent<Image>();image.raycastTarget=true;if(!quiet){image.sprite=pill;image.type=Image.Type.Sliced;}var button=host.AddComponent<Button>();var colors=button.colors;colors.highlightedColor=new Color(.85f,.95f,.96f);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(.60f,.8f,.82f);colors.disabledColor=new Color(.5f,.5f,.5f,.5f);button.colors=colors;
  var label=Text("Text",text,quiet?0:22,11,w-(quiet?0:44),44,25,quiet?ink:Color.white,host.transform,quiet?TextAlignmentOptions.Left:TextAlignmentOptions.Center);label.fontStyle=FontStyles.Normal;host.AddComponent<InterfaceFocusCue>().Label=label;
  button.onClick.AddListener(()=>{Sound.Cue("ui");action();});return button;
 }
 void Stroke(Transform parent,Vector2 a,Vector2 b,float width,Color color){var line=Panel("Icon stroke",a.x,a.y,Vector2.Distance(a,b),width,color,parent).GetComponent<RectTransform>();line.pivot=new Vector2(0,.5f);line.localRotation=Quaternion.Euler(0,0,-Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);}
 Button Icon(float x,Action action,bool volume){var root=Panel(volume?"Sound":"Pause",x,46,52,52,new Color(1,1,1,.08f),chrome.transform);root.GetComponent<Image>().sprite=pill;root.GetComponent<Image>().raycastTarget=true;var button=root.AddComponent<Button>();button.onClick.AddListener(()=>{Sound.Cue("ui");action();});Color c=Color.white;
  if(volume){var points=new[]{new Vector2(13,21),new Vector2(20,21),new Vector2(28,14),new Vector2(28,38),new Vector2(20,31),new Vector2(13,31),new Vector2(13,21)};for(int i=0;i<points.Length-1;i++)Stroke(root.transform,points[i],points[i+1],2,c);Stroke(root.transform,new Vector2(34,20),new Vector2(37,26),2,c);Stroke(root.transform,new Vector2(37,26),new Vector2(34,32),2,c);}else{Panel("Left",19,16,4,22,c,root.transform);Panel("Right",29,16,4,22,c,root.transform);}return button;
 }
 void CreateCanvas(){
  pill=Pill();lightWash=Gradient(true);darkWash=Gradient(false);
  var root=new GameObject("Minimal competition interface",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));Canvas=root.GetComponent<Canvas>();Canvas.renderMode=RenderMode.ScreenSpaceOverlay;var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
  if(EventSystem.current==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
  menu=Panel("Screen",0,0,1920,1080,Color.clear).transform;
  intro=Panel("Countdown",0,0,1920,1080,Color.clear);caption=Text("Countdown text","",660,390,600,220,96,Color.white,intro.transform,TextAlignmentOptions.Center);caption.font=Display;caption.fontStyle=FontStyles.Bold;caption.characterSpacing=8;MenuTheme.GlowText(caption,MenuTheme.Accent);
  hud=Panel("Gameplay HUD",0,0,1920,1080,Color.clear);var shade=Panel("Readability gradient",0,0,1920,1080,Color.white,hud.transform).GetComponent<Image>();shade.sprite=darkWash;
  // HUD clusters sit on rounded glass cards and ease in (staggered) whenever gameplay starts or resumes.
  Transform Cluster(string name,float delay,Vector2 from){var group=Panel("HUD "+name,0,0,1920,1080,Color.clear,hud.transform);Reveal(group,delay,from,.5f);return group.transform;}
  var roundGroup=Cluster("round",.04f,new Vector2(-18,0));var clockGroup=Cluster("clock",0,new Vector2(0,-14));var rankGroup=Cluster("ranking",.1f,new Vector2(22,0));
  var typeGroup=Cluster("typing",.08f,new Vector2(0,14));var statsGroup=Cluster("stats",.14f,new Vector2(0,18));var dangerGroup=Cluster("danger",.18f,new Vector2(0,18));
  GlassCard("Round card",48,100,452,88,roundGroup);
  top=Text("Round","",70,112,420,36,24,softWhite,roundGroup);top.font=Strong;top.characterSpacing=1;
  chaosText=Text("Chaos modifier","",70,194,1000,24,15,gold,roundGroup);
  for(int i=0;i<5;i++){roundMarks[i]=Panel("Round "+i,70+i*44,164,36,4,softWhite,roundGroup).GetComponent<Image>();roundMarks[i].sprite=MenuTheme.Rounded(2);roundMarks[i].type=Image.Type.Sliced;}
  GlassCard("Clock card",800,34,320,124,clockGroup);
  clockText=Text("Time","",810,44,300,65,46,Color.white,clockGroup,TextAlignmentOptions.Center);clockText.font=Display;clockText.characterSpacing=4;clockText.rectTransform.pivot=new Vector2(.5f,.5f);clockText.rectTransform.anchoredPosition=new Vector2(960,-76.5f);MenuTheme.GlowText(clockText,MenuTheme.Accent,.5f);
  Caption("Time label","Tiempo restante",810,114,300,15,clockGroup,TextAlignmentOptions.Center);
  GlassCard("Ranking card",1540,160,340,312,rankGroup);
  Caption("Rank header","Acumulado en vivo",1565,180,240,15,rankGroup);Caption("Score column","Puntos",1772,180,82,15,rankGroup,TextAlignmentOptions.Right);
  Panel("Rank divider",1565,208,289,1,Alpha(MenuTheme.Frame,.3f),rankGroup).GetComponent<Image>().sprite=MenuTheme.Ramp(true);
  for(int i=0;i<4;i++){
   // One row per participant (not per rank) so rows can glide to their new position when the order changes.
   var row=Panel("Rank row "+i,1565,222+i*63,289,56,Color.clear,rankGroup);raceRows[i]=row.GetComponent<RectTransform>();
   raceNames[i]=Text("Position "+i,"",0,0,205,35,24,Color.white,row.transform);raceNames[i].font=Strong;
   racePoints[i]=Text("Live score "+i,"",205,2,84,35,21,Color.white,row.transform,TextAlignmentOptions.Right);racePoints[i].font=Display;
   var track=Panel("Rank track "+i,35,43,252,4,new Color(1,1,1,.10f),row.transform).GetComponent<Image>();track.sprite=MenuTheme.Rounded(2);track.type=Image.Type.Sliced;
   raceBars[i]=Panel("Rank progress "+i,35,43,6,4,softWhite,row.transform).GetComponent<Image>();raceBars[i].sprite=MenuTheme.Bar();
   raceHeads[i]=GlowDot("Rank head "+i,35,45,12,softWhite,row.transform);
  }
  nullBacking=GlassCard("NULL directive",70,220,600,180,hud.transform,cyan,.78f);directive=Text("NULL message","",28,18,548,150,29,Color.white,nullBacking.transform);
  echoBacking=GlassCard("ECHO challenge",70,220,620,230,hud.transform,gold,.78f);echo=Text("ECHO message","",28,18,566,130,27,Color.white,echoBacking.transform);
  echoActions=Panel("ECHO choices",28,150,566,62,Color.clear,echoBacking.transform);acceptButton=ActionButton("Aceptar reto",0,0,230,()=>RespondEcho(true),echoActions.transform,cyan);ignoreButton=ActionButton("Seguir escribiendo",246,0,320,()=>RespondEcho(false),echoActions.transform,new Color(.19f,.31f,.37f));acceptButton.GetComponentInChildren<TMP_Text>().color=ink;
  GlassCard("Typing card",300,556,1320,224,typeGroup,null,.34f);
  typingHint=Caption("Prompt hint","Escribe la siguiente frase",370,572,1180,16,typeGroup,TextAlignmentOptions.Center);typingHint.color=softWhite;
  typing=Text("Typing target","",330,610,1260,154,54,Color.white,typeGroup,TextAlignmentOptions.Center);typing.textWrappingMode=TextWrappingModes.Normal;typing.enableAutoSizing=true;typing.fontSizeMin=36;typing.fontSizeMax=54;typing.lineSpacing=-6;
  comboText=Text("Combo","",700,785,520,58,32,gold,typeGroup,TextAlignmentOptions.Center);comboText.font=Strong;MenuTheme.GlowText(comboText,gold,.6f);comboText.rectTransform.pivot=new Vector2(.5f,.5f);comboText.rectTransform.anchoredPosition=new Vector2(960,-814);
  flash=Text("Feedback","",1228,770,200,46,28,gold,typeGroup);flash.font=Strong;
  GlassCard("Stats card",48,878,990,134,statsGroup);
  Caption("Score label","Puntos de la ronda",70,894,350,15,statsGroup);scoreText=Text("Round score","",70,922,350,72,44,Color.white,statsGroup);scoreText.font=Display;scoreText.characterSpacing=1;
  string[] names={"Velocidad","Precisión","Errores"};TMP_Text[] values=new TMP_Text[3];for(int i=0;i<3;i++){float x=445+i*190;Panel(names[i]+" divider",x-22,900,1,90,Alpha(MenuTheme.Frame,.22f),statsGroup);Caption(names[i]+" label",names[i],x,912,180,15,statsGroup);values[i]=Text(names[i],"",x,944,185,56,30,Color.white,statsGroup);values[i].font=Display;}speedText=values[0];accuracyText=values[1];errorText=values[2];
  totalText=Text("Total","",70,1024,1150,35,20,softWhite,statsGroup);
  GlassCard("Danger card",1528,920,344,96,dangerGroup);
  Caption("Danger caption","Danger",1550,938,150,15,dangerGroup);dangerLabel=Text("Danger label","",1700,930,150,38,24,softWhite,dangerGroup,TextAlignmentOptions.Right);dangerLabel.font=Display;
  var dangerTrack=Panel("Danger track",1550,982,300,6,new Color(1,1,1,.12f),dangerGroup).GetComponent<Image>();dangerTrack.sprite=MenuTheme.Rounded(3);dangerTrack.type=Image.Type.Sliced;
  danger=Panel("Danger fill",1550,982,1,6,cyan,dangerGroup).GetComponent<Image>();danger.sprite=MenuTheme.Bar();dangerHead=GlowDot("Danger head",1550,985,16,cyan,dangerGroup);
  for(int tick=1;tick<4;tick++)Panel("Danger tick",1550+tick*75,992,1,6,Alpha(MenuTheme.Frame,.35f),dangerGroup);
  Text("Controls","<size=17>Tab elegir    Enter confirmar    Esc pausa</size>",1400,1024,450,34,17,softWhite,dangerGroup,TextAlignmentOptions.Right);
  var notice=Panel("Transient notice",650,210,720,68,Color.clear,hud.transform);announceGroup=notice.AddComponent<CanvasGroup>();announcement=Text("Notice","",0,0,720,68,32,cyan,notice.transform,TextAlignmentOptions.Center);announcement.font=Display;announcement.characterSpacing=3;MenuTheme.GlowText(announcement,MenuTheme.Accent,.55f);announceGroup.alpha=0;
  chrome=Panel("Brand and controls",0,0,1920,1080,Color.clear);var brand=Text("Brand","LAST KEY",70,49,320,49,30,Color.white,chrome.transform);brand.font=Display;brand.fontStyle=FontStyles.Bold;brand.characterSpacing=6;Icon(1730,ToggleSound,true);Icon(1800,()=>{if(Flow==ExperienceState.Gameplay)Switch(ExperienceState.Paused);else if(Flow==ExperienceState.Paused)Switch(ExperienceState.Gameplay);},false);
  CreateSoundPopup();
  // Topmost: a short dark dip that softens every screen change (ScreenFade).
  var veilObject=Panel("Transition veil",0,0,1920,1080,new Color(.004f,.01f,.016f,0));fade=veilObject.AddComponent<ScreenFade>();
 }
 TMP_FontAsset Body=>MenuTheme.Body(font);TMP_FontAsset Strong=>MenuTheme.Body(font,true);
 // Small uppercase label with generous tracking: the quiet voice of the HUD.
 TMP_Text Caption(string name,string text,float x,float y,float w,float size,Transform parent,TextAlignmentOptions align=TextAlignmentOptions.TopLeft){var label=Text(name,text,x,y,w,size+14,size,MenuTheme.Dim,parent,align);label.font=Strong;label.fontStyle=FontStyles.UpperCase;label.characterSpacing=6;return label;}
 // Rounded glass: translucent fill, top sheen, hairline edge and an optional accent bar on the left.
 GameObject GlassCard(string name,float x,float y,float w,float h,Transform parent,Color? accent=null,float alpha=.62f){
  var card=Panel(name,x,y,w,h,Alpha(MenuTheme.Deep,alpha),parent);var image=card.GetComponent<Image>();image.sprite=MenuTheme.Rounded(14);image.type=Image.Type.Sliced;
  var sheen=Stretch(Panel("Card sheen",0,0,w,h,Alpha(MenuTheme.Glow,.045f),card.transform));sheen.GetComponent<Image>().sprite=MenuTheme.Sheen();sheen.offsetMin=new Vector2(12,0);sheen.offsetMax=new Vector2(-12,-1);
  var edge=Panel("Card edge",0,0,w,h,Alpha(MenuTheme.Frame,.34f),card.transform).GetComponent<Image>();edge.sprite=MenuTheme.Rounded(14,1.2f);edge.type=Image.Type.Sliced;Stretch(edge.gameObject);
  if(accent!=null){var bar=Panel("Card accent",0,20,3,h-40,accent.Value,card.transform).GetComponent<Image>();bar.sprite=MenuTheme.Rounded(1);bar.type=Image.Type.Sliced;}
  return card;
 }
 // Soft glowing dot centred on (x,y): the bright head of a progress bar.
 Image GlowDot(string name,float x,float y,float size,Color color,Transform parent){var dot=Panel(name,x,y,size,size,color,parent).GetComponent<Image>();dot.sprite=MenuTheme.Dot();var rect=dot.rectTransform;rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=new Vector2(x,-y);return dot;}
 void Switch(ExperienceState state){
  bool resume=Flow==ExperienceState.Paused&&state==ExperienceState.Gameplay;Flow=state;Music.SetFlow(state,resume);StateTime=0;
  // Screen changes dip through dark; the cinematic intro opens from near black. Gameplay/countdown cut in directly (HUD eases in).
  float dip=state==ExperienceState.Boot||state==ExperienceState.Countdown||state==ExperienceState.Gameplay?0:state==ExperienceState.RoundIntro?1:state==ExperienceState.Paused?.35f:.6f;
  if(dip>0&&fade!=null){fade.transform.SetAsLastSibling();fade.Dip(dip,state==ExperienceState.RoundIntro?1.1f:.5f);}
  soundPopup.SetActive(false);foreach(Transform child in menu){child.gameObject.SetActive(false);Destroy(child.gameObject);}hud.SetActive(state==ExperienceState.Gameplay);intro.SetActive(state==ExperienceState.RoundIntro||state==ExperienceState.Countdown);menu.gameObject.SetActive(!hud.activeSelf&&!intro.activeSelf);chrome.SetActive(state!=ExperienceState.RoundIntro&&state!=ExperienceState.Countdown);Sound.Menu(state!=ExperienceState.Gameplay);
  // Menus are dark now, so brand and corner icons stay white in every state.
  chrome.GetComponentInChildren<TMP_Text>().color=Color.white;foreach(var icon in chrome.GetComponentsInChildren<Button>(true)){icon.gameObject.SetActive(icon.name!="Pause"||state==ExperienceState.Gameplay||state==ExperienceState.Paused);var bg=icon.GetComponent<Image>();bg.color=new Color(1,1,1,.08f);foreach(var stroke in icon.GetComponentsInChildren<Image>())if(stroke!=bg)stroke.color=Color.white;}
  switch(state){
   case ExperienceState.Boot:MenuFrame("LAST KEY","Preparando la competencia",veil:1.3f);break;
   case ExperienceState.Loading:
    Cameras.Gameplay(true);MenuFrame("LAST KEY","Cargando personajes, arena y pruebas",veil:1.3f);MenuNote("Loading line","Cada tecla cuenta.",470,30,MenuTheme.Glow).font=Display;
    DisplayText("Loading label","SINCRONIZANDO ARENA",660,528,400,24,14,MenuTheme.Accent,menu,TextAlignmentOptions.Left,5);var percent=DisplayText("Loading percent","00%",1060,528,200,24,14,MenuTheme.Glow,menu,TextAlignmentOptions.Right,3);
    Panel("Loading track",660,560,600,4,Alpha(MenuTheme.Frame,.3f),menu);loading=Panel("Loading fill",660,560,600,4,MenuTheme.Accent,menu).GetComponent<Image>();loading.sprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),new Vector2(.5f,.5f));loading.type=Image.Type.Filled;loading.fillMethod=Image.FillMethod.Horizontal;loading.fillAmount=0;
    Diamond("Loading cap",660,562,8,MenuTheme.Accent,menu);Diamond("Loading cap",1260,562,8,Alpha(MenuTheme.Frame,.8f),menu);menuFx.Progress=loading;menuFx.ProgressText=percent;
    FrameRule(menuCx,menuW,630,false);break;
   case ExperienceState.MainMenu:{
    Cameras.Portrait(HumanIndex,true);var title=MenuFrame("LAST KEY","Tu próxima ronda  ·  Cuatro participantes  ·  "+rules.rounds+" rondas",titleSize:118);title.name="Main title";
    MenuOption("Modos de juego",350,OpenModeSelect);MenuOption("Sonido",412,ToggleSound);
#if !UNITY_WEBGL
    MenuOption("Salir",474,Application.Quit);MenuNote("Pitch","Gana quien acumule más puntos.",560,22,MenuTheme.Dim);MenuFooter(620,null);
#else
    MenuNote("Pitch","Gana quien acumule más puntos.",498,22,MenuTheme.Dim);MenuFooter(560,null);
#endif
    break;}
   case ExperienceState.ModeSelect:{
    Cameras.Portrait(HumanIndex,true);MenuFrame("MODOS DE JUEGO","Elige tu prueba  ·  Velocidad, precisión y caos");
    var descriptions=new[]{"Frases naturales. La experiencia principal.","Copia de código literal, sin examen de programación.","Secuencias numéricas y registros.","Observa, recuerda y escribe.","Los errores aumentan Danger cuatro veces más.","Modificadores aleatorios: más riesgo, menos tiempo o ECHO intenso."};
    var detail=MenuNote("Mode description","",742,22,MenuTheme.Accent,60);
    for(int i=0;i<6;i++){int selected=i;string beta=i==0?"":"  · Beta";MenuOption(ModeName((RoundMode)i),330+i*58,()=>{SelectedMode=(RoundMode)selected;OpenCharacterSelect();},ModeName((RoundMode)i)+"<size=60%><color=#8FA3AD>"+beta+"</color></size>",(RoundMode)i==SelectedMode,()=>detail.text=descriptions[selected]);}
    MenuOption("Volver",684,MainMenu);MenuFooter(820);break;}
   case ExperienceState.CharacterSelect:
    Arena.Arrange(HumanIndex);Cameras.Portrait(HumanIndex,true);MenuFrame("TU IDENTIDAD","Todos compiten con las mismas reglas.",620,820);
    for(int i=0;i<4;i++){int selected=i;MenuOption(Aliases[i]+" — "+Names[i],330+i*58,()=>ChooseCharacter(selected),null,i==HumanIndex);}
    MenuNote("Specialty",Specialties[HumanIndex],574,22,MenuTheme.Accent);MenuOption("Continuar con "+Aliases[HumanIndex],628,ConfirmCharacter);MenuOption("Volver",690,OpenModeSelect);MenuFooter(780);break;
   case ExperienceState.MatchSetup:
    Cameras.Portrait(HumanIndex,true);MenuFrame("TODO LISTO",Aliases[HumanIndex]+"  ·  "+ModeName(SelectedMode));
    MenuNote("Match rules",rules.rounds+" rondas de "+rules.roundSeconds+" segundos.\nSuma puntos con velocidad y precisión.\nDanger al 100% te elimina de esa ronda; vuelves en la siguiente con tus puntos intactos.\nNULL introduce directivas.  ECHO ofrece retos opcionales.",330,22,MenuTheme.Glow,220).lineSpacing=18;
    MenuOption("Comenzar competencia",585,BeginIntro);MenuOption("Volver",647,OpenCharacterSelect);MenuFooter(740);break;
   case ExperienceState.Countdown:Sound.Cue("round");break;
   case ExperienceState.RoundResult:DrawResults(false);Sound.Cue("round");break;
   case ExperienceState.FinalResult:DrawResults(true);Sound.Cue("victory");break;
   case ExperienceState.Paused:
    MenuFrame("PAUSA","La competencia está en pausa. El tiempo no avanza.");MenuOption("Continuar",340,()=>Switch(ExperienceState.Gameplay));MenuOption("Volumen",402,ToggleSound);MenuOption("Menú principal",464,MainMenu);MenuFooter(560,"Continuar");break;
  }
  FocusMenu(menu);
 }
 void DrawResults(bool final){
  var winner=Game.Winners()[0];Cameras.Results(Array.IndexOf(Game.Players,winner),final);
  MenuFrame(final?(Game.Winners().Length>1?"EMPATE · THE LAST KEY":"THE LAST KEY"):"RONDA "+Game.Round+" COMPLETADA",final?string.Join(" / ",Game.Winners().Select(p=>p.Name))+"  ·  Mayor puntuación acumulada":"Cada punto permanece  ·  Conservas tus puntos",960,1500);
  float[] columns={247,359,829,1144,1429};string[] labels={"Posición","Participante","Esta ronda","Total acumulado","Precisión"};for(int i=0;i<labels.Length;i++){var head=Text("Table heading",labels[i],columns[i],322,i==1?400:280,34,19,MenuTheme.Dim,menu);head.font=Display;head.characterSpacing=2;}
  // Each participant sits on a glass plate; the player's row is washed in accent and the leader gets an amber marker.
  var ranking=Game.Ranking();for(int i=0;i<ranking.Length;i++){
   var p=ranking[i];float y=380+i*76;Color color=p.Bot?MenuTheme.Glow:MenuTheme.Accent;
   var plate=Panel("Result row",245,y-14,1430,68,Alpha(MenuTheme.Deep,p.Bot?.55f:.9f),menu);var plateImage=plate.GetComponent<Image>();plateImage.sprite=MenuTheme.Chamfer(10);plateImage.type=Image.Type.Sliced;
   if(!p.Bot){var wash=Panel("Row highlight",0,0,1430,68,Alpha(MenuTheme.Accent,.14f),plate.transform).GetComponent<Image>();wash.sprite=MenuTheme.Ramp(false);Panel("Row marker",0,12,3,44,MenuTheme.Accent,plate.transform);}
   if(i==0)Panel("Leader marker",1427,12,3,44,MenuTheme.Amber,plate.transform);
   var cells=new[]{(i+1).ToString("00"),p.Name+(p.Bot?"":"  ·  Tú"),Points(p.RoundScore),Points(p.TotalScore),p.Accuracy.ToString("0.0")+"%"};
   for(int c=0;c<cells.Length;c++){var cell=Text("Result cell",cells[c],columns[c]-245,14,c==1?400:270,44,28,c==0&&i==0?MenuTheme.Amber:color,plate.transform);if(c==0||c==3)cell.font=Display;if(c==1)cell.font=Strong;
    // Scores tally up once the row has slid in.
    if(c==2||c==3){var count=cell.gameObject.AddComponent<CountUp>();count.Target=c==2?p.RoundScore:p.TotalScore;count.From=c==3?p.TotalScore-p.RoundScore:0;count.Delay=.35f+i*.07f;count.Format=Points;}}
   if(p.Eliminated)Text("Round elimination","Fuera solo de esta ronda",114,47,780,20,15,MenuTheme.Amber,plate.transform);
   Reveal(plate,.15f+i*.07f,new Vector2(-30,0));
  }
  MenuNote("Winner rule",final?"La puntuación acumulada decide el resultado.":"El ganador se decide al finalizar todas las rondas.",700,21,MenuTheme.Dim);
  MenuOption(final?"Volver a jugar":"Siguiente ronda",752,final?Rematch:(Action)BeginIntro,width:640);MenuOption("Menú principal",814,MainMenu,width:640);MenuFooter(900,null);
 }
 bool NavigateInterface(){
  if(soundPopup.activeSelf&&Input.GetKeyDown(KeyCode.Escape)){CloseSound();return true;}
  bool menuUp=menu.gameObject.activeSelf||soundPopup.activeSelf;if(!menuUp)return false;
  var scope=soundPopup.activeSelf?soundPopup.transform:menu;
  // Esc goes back on screens that offer "Volver"; pause keeps its own Esc handling in Update.
  if(!soundPopup.activeSelf&&Flow!=ExperienceState.Paused&&Input.GetKeyDown(KeyCode.Escape)){var back=menu.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Volver"&&b.IsInteractable());if(back!=null){back.onClick.Invoke();return true;}}
  var current=EventSystem.current.currentSelectedGameObject;bool lost=current==null||!current.activeInHierarchy||!current.transform.IsChildOf(scope);
  if(lost&&(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.Tab))){FocusMenu(scope);return false;}
  if(Input.GetKeyDown(KeyCode.Tab)){
   var selectables=scope.GetComponentsInChildren<Selectable>().Where(s=>s.gameObject.activeInHierarchy&&s.IsInteractable()).ToArray();if(selectables.Length==0)return false;int index=Array.FindIndex(selectables,s=>s.gameObject==current);int step=Input.GetKey(KeyCode.LeftShift)?-1:1;EventSystem.current.SetSelectedGameObject(selectables[(index+step+selectables.Length)%selectables.Length].gameObject);
  }
  return false;
 }
 void CreateSoundPopup(){
  soundPopup=Panel("Sound settings",0,0,1920,1080,new Color(0,.01f,.02f,.66f));soundPopup.GetComponent<Image>().raycastTarget=true;
  // Same glass language as the menu panel: cut corners, top sheen, thin edge and an accent notch.
  var card=Panel("Sound card",590,270,740,540,Alpha(MenuTheme.Deep,.97f),soundPopup.transform);var cardImage=card.GetComponent<Image>();cardImage.sprite=MenuTheme.Chamfer(22);cardImage.type=Image.Type.Sliced;
  var cardSheen=Panel("Card sheen",0,0,740,540,Alpha(MenuTheme.Glow,.07f),card.transform).GetComponent<Image>();cardSheen.sprite=MenuTheme.Sheen();Stretch(cardSheen.gameObject);
  var cardEdge=Panel("Card edge",0,0,740,540,Alpha(MenuTheme.Frame,.8f),card.transform).GetComponent<Image>();cardEdge.sprite=MenuTheme.Chamfer(22,1.5f);cardEdge.type=Image.Type.Sliced;Stretch(cardEdge.gameObject);
  Panel("Card notch",300,-1,140,3,MenuTheme.Accent,card.transform);
  DisplayText("Sound tag","AJUSTES  //  AUDIO",60,32,620,22,13,MenuTheme.Accent,card.transform,TextAlignmentOptions.Center,8);
  var divider=Panel("Card rule",60,134,620,1,Alpha(MenuTheme.Frame,.9f),card.transform).GetComponent<Image>();divider.sprite=MenuTheme.Ramp(true);
  Reveal(card,0,new Vector2(0,22),.4f);
  var heading=Text("Sound heading","SONIDO",60,56,620,70,46,MenuTheme.Glow,card.transform,TextAlignmentOptions.Center);heading.font=Display;heading.fontStyle=FontStyles.Bold;heading.characterSpacing=10;MenuTheme.GlowText(heading,MenuTheme.Accent);
  var master=VolumeSlider(card.transform,"Volumen general",60,155,620,AudioListener.volume,value=>{AudioListener.volume=value;PlayerPrefs.SetFloat("LAST_KEY_MASTER_VOLUME",value);masterPercent.text=Mathf.RoundToInt(value*100)+"%";},out masterPercent);
  var music=VolumeSlider(card.transform,"Música",60,280,620,Music.Volume,value=>{Music.SetVolume(value);musicPercent.text=Mathf.RoundToInt(value*100)+"%";},out musicPercent);
  var back=MenuOption("Volver",420,CloseSound,parent:card.transform,width:620,cx:370);LinkVertical(new Selectable[]{master,music,back});soundPopup.SetActive(false);
 }
 Slider VolumeSlider(Transform parent,string title,float x,float y,float width,float value,Action<float> changed,out TMP_Text percent){var root=Panel(title,x,y,width,95,Color.clear,parent);Text(title+" label",title,0,0,width-100,38,26,MenuTheme.Glow,root.transform);percent=Text(title+" percent",Mathf.RoundToInt(value*100)+"%",width-100,0,100,38,25,MenuTheme.Dim,root.transform,TextAlignmentOptions.Right);percent.font=Display;var slider=root.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;slider.direction=Slider.Direction.LeftToRight;var colors=slider.colors;colors.highlightedColor=colors.selectedColor=MenuTheme.Glow;colors.normalColor=MenuTheme.Accent;slider.colors=colors;Panel("Track",0,64,width,5,new Color(MenuTheme.Frame.r,MenuTheme.Frame.g,MenuTheme.Frame.b,.35f),root.transform);for(int tick=0;tick<=10;tick++)Panel("Tick",tick*(width-1)/10f,76,1,tick%5==0?8:4,Alpha(MenuTheme.Frame,tick%5==0?.6f:.3f),root.transform);var fillArea=Panel("Fill area",0,62,width,9,Color.clear,root.transform);var fill=Panel("Fill",0,0,width,9,MenuTheme.Accent,fillArea.transform).GetComponent<RectTransform>();fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;fill.offsetMin=fill.offsetMax=Vector2.zero;slider.fillRect=fill;var handleArea=Panel("Handle area",0,56,width,23,Color.clear,root.transform);var handle=Panel("Handle",0,0,23,23,Color.white,handleArea.transform);handle.GetComponent<Image>().sprite=pill;handle.GetComponent<Image>().raycastTarget=true;var rect=handle.GetComponent<RectTransform>();rect.pivot=new Vector2(.5f,.5f);rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=Vector2.zero;rect.sizeDelta=new Vector2(23,0);slider.handleRect=rect;slider.targetGraphic=handle.GetComponent<Image>();root.GetComponent<Image>().raycastTarget=true;slider.SetValueWithoutNotify(value);slider.onValueChanged.AddListener(v=>changed(v));return slider;}
 void ToggleSound(){if(soundPopup.activeSelf){CloseSound();return;}soundPausedGame=Flow==ExperienceState.Gameplay;if(soundPausedGame)Switch(ExperienceState.Paused);soundPopup.SetActive(true);soundPopup.transform.SetAsLastSibling();masterPercent.text=Mathf.RoundToInt(AudioListener.volume*100)+"%";musicPercent.text=Mathf.RoundToInt(Music.Volume*100)+"%";FocusMenu(soundPopup.transform);}
 void CloseSound(){soundPopup.SetActive(false);PlayerPrefs.Save();if(soundPausedGame){soundPausedGame=false;Switch(ExperienceState.Gameplay);}else FocusMenu(menu);}
 public void Refresh(){
  if(Game==null||top==null)return;var p=Game.Players[HumanIndex];var ranking=Game.Ranking();bool isRound=Flow==ExperienceState.Gameplay;
  float dt=Time.unscaledDeltaTime,ease=1-Mathf.Exp(-dt*9);float Approach(float shown,float value)=>Mathf.Abs(shown-value)<.75f?value:Mathf.Lerp(shown,value,ease);
  top.text=ModeName(SelectedMode)+"  <color=#5E7480>·</color>  Ronda "+Game.Round+" de "+rules.rounds;chaosText.text=Game.Mode==RoundMode.Chaos?ChaosLine():"";int remaining=Mathf.Max(0,Mathf.CeilToInt(Game.Remaining));clockText.text=(remaining/60).ToString("00")+":"+(remaining%60).ToString("00");
  // Last ten seconds: the clock warms to coral and breathes once per second.
  bool hurry=isRound&&remaining<=10&&Game.Phase==Phase.Running;float beat=hurry?Mathf.Pow(1-Mathf.Repeat(Game.Remaining,1),3):0;clockText.color=hurry?Color.Lerp(Color.white,coral,.55f+.45f*beat):Color.white;clockText.rectTransform.localScale=Vector3.one*(1+.05f*beat);
  for(int i=0;i<roundMarks.Length;i++){bool current=i==Game.Round-1;roundMarks[i].color=i<Game.Round-1?Alpha(cyan,.75f):current?Alpha(cyan,.75f+.25f*Mathf.Sin(Time.unscaledTime*3)):new Color(1,1,1,.16f);}
  shownRound=Approach(shownRound,p.RoundScore);scoreText.text=Points(Mathf.RoundToInt(shownRound))+"<size=20><color=#9FB3BE> pts</color></size>";speedText.text=p.Wpm.ToString("0")+"<size=17><color=#9FB3BE> WPM</color></size>";accuracyText.text=p.Accuracy.ToString("0.0")+"<size=17><color=#9FB3BE>%</color></size>";errorText.text=p.Errors.ToString();errorText.color=Time.time<errorPulseUntil?coral:Color.white;
  totalText.text=p.Name+"  <color=#5E7480>/</color>  Total acumulado  "+Points(p.TotalScore)+" pts";
  shownDanger=Approach(shownDanger,p.Danger);dangerLabel.text=shownDanger.ToString("0")+"<size=16>%</size>";Color dangerColor=p.Danger>=70?coral:p.Danger>=40?gold:cyan;
  float alarm=p.Danger>=70?.75f+.25f*Mathf.Sin(Time.unscaledTime*7):1;dangerLabel.color=dangerColor;danger.color=Alpha(dangerColor,alarm);dangerHead.color=Alpha(dangerColor,shownDanger>.5f?alarm:0);
  float dangerWidth=Mathf.Max(1,300*shownDanger/100);danger.rectTransform.sizeDelta=new Vector2(dangerWidth,6);dangerHead.rectTransform.anchoredPosition=new Vector2(1550+dangerWidth,-985);
  int leading=Mathf.Max(1,ranking[0].TotalScore+(Game.Phase==Phase.Running?ranking[0].RoundScore:0));
  for(int i=0;i<4;i++){
   var q=ranking[i];int id=Array.IndexOf(Game.Players,q);int value=q.TotalScore+(Game.Phase==Phase.Running?q.RoundScore:0);var color=q.Eliminated?coral:q.Bot?softWhite:cyan;
   shownPoints[id]=Approach(shownPoints[id],value);
   raceNames[id].text="<color=#7D919C>"+(i+1)+"</color>   "+q.Name+(q.Bot?"":" <size=15><color=#9FB3BE>TÚ</color></size>")+(q.Eliminated?" <size=14>FUERA</size>":"");
   raceNames[id].color=racePoints[id].color=color;raceBars[id].color=color;raceHeads[id].color=Alpha(color,.9f);racePoints[id].text=Points(Mathf.RoundToInt(shownPoints[id]));
   float width=Mathf.Max(6,252*Mathf.Clamp01(shownPoints[id]/leading));raceBars[id].rectTransform.sizeDelta=new Vector2(width,4);raceHeads[id].rectTransform.anchoredPosition=new Vector2(35+width,-45);
   var row=raceRows[id];float y=-(222+i*63);row.anchoredPosition=new Vector2(1565,Mathf.Lerp(row.anchoredPosition.y,y,ease));
  }
  bool hasNull=Game.ActiveDirective!=Directive.None;bool offered=Game.EchoOffered&&!p.EchoResolved;bool active=p.EchoAccepted&&!p.EchoResolved;nullBacking.SetActive(hasNull);echoBacking.SetActive(offered||active);echoActions.SetActive(offered&&!active);bool both=hasNull&&(offered||active);nullBacking.GetComponent<RectTransform>().anchoredPosition=new Vector2(70,-(both?205:220));echoBacking.GetComponent<RectTransform>().anchoredPosition=new Vector2(70,-(both?395:220));
  directive.text="<size=22><color=#BCE8E5>NULL</color></size>\n"+(Game.ActiveDirective==Directive.PrecisionProtocol?"Protocolo de precisión":Game.ActiveDirective==Directive.SpeedCheck?"Prueba de velocidad":"Racha limpia")+"\n<size=22>"+(Game.ActiveDirective==Directive.PrecisionProtocol?"Escribe "+rules.precisionTarget+" caracteres sin errores · +"+rules.directiveBonus+" pts · +"+Game.CurrentErrorDanger.ToString("0.#")+" Danger por error":Game.ActiveDirective==Directive.SpeedCheck?"Alcanza "+rules.speedTarget+" WPM en esta ventana · +"+rules.directiveBonus+" pts":"Encadena "+rules.cleanTarget+" aciertos sin error · +"+rules.directiveBonus+" pts")+"\n<color=#B8CDD8>"+Game.DirectiveRemaining.ToString("0")+" s restantes</color></size>";
  echo.text="<size=22><color=#E5AE63>ECHO</color></size>\n"+(active?"Reto en curso":"¿Aceptas el riesgo?")+"\n<size=22>+"+Game.EchoReward+" pts / −"+rules.echoRecovery+" Danger. Fallar añade "+rules.echoPenalty+".\n"+(active?p.EchoRemaining.ToString("0.0"):Game.EchoOfferRemaining.ToString("0"))+" s restantes</size>";acceptButton.GetComponent<Image>().color=echoChoice?cyan:new Color(.22f,.35f,.4f);ignoreButton.GetComponent<Image>().color=echoChoice?new Color(.19f,.31f,.37f):cyan;ignoreButton.GetComponentInChildren<TMP_Text>().color=echoChoice?Color.white:ink;
  string target=active?Competition.EchoText:p.Prompt;int cursor=active?p.EchoCursor:p.Cursor;cursor=Mathf.Clamp(cursor,0,Mathf.Max(0,target.Length-1));bool error=Time.time<errorPulseUntil;
  typingHint.text=p.Eliminated?"Fuera de esta ronda · vuelves en la siguiente":active?"Reto de ECHO · escribe el código":error?"Tecla incorrecta · continúa con el carácter subrayado":"Escribe la siguiente frase";typingHint.color=error?coral:softWhite;
  typing.text=p.Eliminated?"Tus puntos permanecen.":target.Length==0?"Prepárate para escribir.":!active&&Game.Mode==RoundMode.Memory&&Game.Elapsed>=p.MemoryRevealUntil?"Texto oculto · recuerda la frase\n<size=28>"+cursor+" / "+target.Length+" caracteres</size>":"<color=#BCE8E5>"+Escape(target.Substring(0,cursor))+"</color><color="+(error?"#ED8790":"#FFFFFF")+"><u>"+Escape(target.Substring(cursor,1))+"</u></color><color=#D9E4EA>"+Escape(target.Substring(cursor+1))+"</color>";
  // A wrong key nudges the line sideways for a moment, like a terminal refusing input.
  float jolt=Mathf.Clamp01((errorPulseUntil-Time.time)/.45f);typing.rectTransform.anchoredPosition=new Vector2(330+Mathf.Sin(Time.time*72)*6*jolt*jolt,-610);
  float combo=Mathf.Clamp01((Time.time-comboPulseAt)/.55f),pop=Mathf.Pow(1-combo,3);
  comboText.text=p.Combo>0?"×"+p.Combo+" <size=19><color=#C9A77A>RACHA PERFECTA</color></size>":"";comboText.rectTransform.localScale=Vector3.one*(1+.2f*pop);comboText.color=Color.Lerp(gold,new Color(1,.93f,.78f),pop);
  flash.alpha=Mathf.Clamp01((flashUntil-Time.time)/.15f);
  announceGroup.alpha=isRound?Mathf.Clamp01((announceUntil-Time.time)*2):0;announcement.rectTransform.localScale=Vector3.one*(1+Mathf.Clamp01((announceUntil-Time.time-2.7f)/.3f)*.04f);
 }
}}
