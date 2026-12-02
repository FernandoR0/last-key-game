using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LastKey {
// Sci-fi console look for every non-gameplay screen. Button GameObject names are a QA contract: keep them stable.
public sealed partial class LastKeyGame {
 const float MenuTop=300;
 TMP_FontAsset display;float menuCx=960,menuW=760;readonly List<Selectable> menuOrder=new List<Selectable>();Selectable preferredFocus;
 RectTransform menuGlass;MenuFx menuFx;int revealOrder;
 TMP_FontAsset Display=>display??(display=MenuTheme.Display(font));

 static Color Alpha(Color color,float alpha)=>new Color(color.r,color.g,color.b,alpha);
 static RectTransform Stretch(GameObject target){var rect=target.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,.5f);rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;}
 TMP_Text DisplayText(string name,string text,float x,float y,float w,float h,float size,Color color,Transform parent,TextAlignmentOptions align,float spacing){
  var label=Text(name,text,x,y,w,h,size,color,parent,align);label.font=Display;label.characterSpacing=spacing;label.textWrappingMode=TextWrappingModes.NoWrap;return label;
 }
 Image Diamond(string name,float x,float y,float size,Color color,Transform parent){
  var shape=Panel(name,x,y,size,size,color,parent).GetComponent<RectTransform>();shape.pivot=new Vector2(.5f,.5f);shape.anchoredPosition=new Vector2(x,-y);shape.localRotation=Quaternion.Euler(0,0,45);return shape.GetComponent<Image>();
 }
 static void Reveal(GameObject target,float delay,Vector2 from,float duration=.45f){var reveal=target.AddComponent<MenuReveal>();reveal.Delay=delay;reveal.From=from;reveal.Duration=duration;}

 // Layered backdrop: veil, drifting grid, vignette, floating motes, scanlines, light sweep and HUD corner marks.
 void SciFiBackdrop(Transform parent,float veil=1){
  var dark=Panel("Menu veil",0,0,1920,1080,Alpha(MenuTheme.Veil,Mathf.Clamp01(MenuTheme.Veil.a*veil)),parent);
  var gridObject=new GameObject("Menu grid",typeof(RectTransform),typeof(RawImage));Rect(gridObject,parent,0,0,1920,1080);var grid=gridObject.GetComponent<RawImage>();grid.texture=MenuTheme.Grid();grid.uvRect=new Rect(0,0,1920/64f,1080/64f);grid.color=Alpha(MenuTheme.Accent,.2f);grid.raycastTarget=false;
  var vignette=Panel("Menu vignette",0,0,1920,1080,Color.white,parent).GetComponent<Image>();vignette.sprite=MenuTheme.Vignette();
  var moteHost=Panel("Menu motes",0,0,1920,1080,Color.clear,parent);var motes=new Image[28];
  for(int i=0;i<motes.Length;i++){float size=4+(i*37%5)*2;motes[i]=Panel("Mote",0,0,size,size,Alpha(MenuTheme.Accent,0),moteHost.transform).GetComponent<Image>();motes[i].sprite=MenuTheme.Dot();}
  var scanObject=new GameObject("Menu scanlines",typeof(RectTransform),typeof(RawImage));Rect(scanObject,parent,0,0,1920,1080);var scan=scanObject.GetComponent<RawImage>();scan.texture=MenuTheme.Scanlines();scan.uvRect=new Rect(0,0,1920/2f,1080/4f);scan.raycastTarget=false;
  var sweepHost=Panel("Menu sweep",0,0,1920,1080,Color.clear,parent);var sweep=Panel("Sweep band",0,0,1920,220,Color.white,sweepHost.transform).GetComponent<Image>();sweep.sprite=MenuTheme.Sweep();
  foreach(bool left in new[]{true,false})foreach(bool top in new[]{true,false}){
   float hx=left?28:1822,vx=left?28:1890,hy=top?28:1050,vy=top?28:982;
   Panel("HUD corner",hx,hy,70,2,Alpha(MenuTheme.Frame,.5f),parent);Panel("HUD corner",vx,vy,2,70,Alpha(MenuTheme.Frame,.5f),parent);
   Panel("HUD corner dot",left?24:1890,top?24:1050,6,6,MenuTheme.Accent,parent);
  }
  DisplayText("Menu telemetry","LK-OS 2.6    //    ARENA 04    //    ENLACE ESTABLE",56,1012,900,24,13,Alpha(MenuTheme.Dim,.55f),parent,TextAlignmentOptions.Left,4);
  var clock=DisplayText("Menu clock","",1464,1012,400,24,13,Alpha(MenuTheme.Dim,.55f),parent,TextAlignmentOptions.Right,4);
  menuFx=dark.AddComponent<MenuFx>();menuFx.Scan=scan;menuFx.Grid=grid;menuFx.Sweep=sweep;menuFx.Motes=motes;menuFx.Clock=clock;
 }

 // Tag line, hologram title with chromatic ghosts, subtitle and the glass panel the options sit on.
 // Returns the title so callers can rename it (QA reads "Main title").
 TMP_Text MenuFrame(string title,string subtitle,float cx=960,float width=760,float titleSize=84,float veil=1,string tag="LAST KEY  //  PROTOCOLO DE COMPETENCIA"){
  menuCx=cx;menuW=width;menuOrder.Clear();preferredFocus=null;revealOrder=0;SciFiBackdrop(menu,veil);
  var tagLabel=DisplayText("Page tag",tag,cx-560,72,1120,26,15,MenuTheme.Accent,menu,TextAlignmentOptions.Center,9);
  float tagHalf=Mathf.Min(540,tagLabel.GetPreferredValues(tag).x/2+26);
  foreach(float side in new[]{-1f,1f}){Diamond("Tag mark",cx+side*tagHalf,85,7,MenuTheme.Accent,menu);Panel("Tag rule",side<0?cx-tagHalf-74:cx+tagHalf+14,84,60,1,Alpha(MenuTheme.Frame,.6f),menu);}
  TMP_Text TitleLayer(string name,Color color){
   var layer=Text(name,title,cx-820,110,1640,130,titleSize,color,menu,TextAlignmentOptions.Center);layer.font=Display;layer.fontStyle=FontStyles.Bold;layer.characterSpacing=10;
   layer.textWrappingMode=TextWrappingModes.NoWrap;layer.enableAutoSizing=true;layer.fontSizeMin=40;layer.fontSizeMax=titleSize;return layer;
  }
  var ghosts=new[]{TitleLayer("Title ghost",Alpha(MenuTheme.Accent,0)),TitleLayer("Title ghost",Alpha(MenuTheme.Ghost,0))};
  var heading=TitleLayer("Page title",MenuTheme.Glow);MenuTheme.GlowText(heading,MenuTheme.Accent,.45f);
  menuFx.Title=heading;menuFx.Ghosts=ghosts;
  if(!string.IsNullOrEmpty(subtitle)){var sub=Text("Page subtitle",subtitle,cx-820,246,1640,36,22,MenuTheme.Dim,menu,TextAlignmentOptions.Center);sub.characterSpacing=2;Reveal(sub.gameObject,.15f,new Vector2(0,8));}
  var glass=Panel("Menu glass",cx-width/2,MenuTop,width,360,MenuTheme.Deep,menu);var surface=glass.GetComponent<Image>();surface.sprite=MenuTheme.Chamfer(18);surface.type=Image.Type.Sliced;
  var sheen=Panel("Glass sheen",0,0,width,360,Alpha(MenuTheme.Glow,.06f),glass.transform).GetComponent<Image>();sheen.sprite=MenuTheme.Sheen();Stretch(sheen.gameObject);
  var edge=Panel("Glass edge",0,0,width,360,Alpha(MenuTheme.Frame,.75f),glass.transform).GetComponent<Image>();edge.sprite=MenuTheme.Chamfer(18,1.5f);edge.type=Image.Type.Sliced;Stretch(edge.gameObject);
  Panel("Glass notch",width/2-70,-1,140,3,MenuTheme.Accent,glass.transform);
  foreach(bool left in new[]{true,false})Panel("Glass tick",left?30:width-66,14,36,2,Alpha(MenuTheme.Accent,.6f),glass.transform);
  menuGlass=glass.GetComponent<RectTransform>();Reveal(glass,.02f,new Vector2(0,18),.55f);
  return heading;
 }
 // Decorative divider: a rule that fades at both ends with a bright centre notch.
 void FrameRule(float cx,float width,float y,bool top){
  var rule=Panel(top?"Frame top":"Frame bottom",cx-width/2,y,width,1,Alpha(MenuTheme.Frame,.9f),menu).GetComponent<Image>();rule.sprite=MenuTheme.Ramp(true);
  Panel("Frame notch",cx-30,top?y+3:y-4,60,2,MenuTheme.Accent,menu);
 }
 // Closes the glass panel at y and draws the key legend as keycaps: [FLECHAS] Navegar  [ENTER] Seleccionar  [ESC] Volver.
 void MenuFooter(float y,string escape="Volver"){
  if(menuGlass!=null)menuGlass.sizeDelta=new Vector2(menuGlass.sizeDelta.x,Mathf.Max(80,y-MenuTop));
  var keys=new List<(string key,string action)>{("FLECHAS","Navegar"),("ENTER","Seleccionar")};if(escape!=null)keys.Add(("ESC",escape));
  var legend=Panel("Menu controls",menuCx-600,y+24,1200,32,Color.clear,menu);
  var parts=new List<(TMP_Text cap,TMP_Text action,float capW,float actionW)>();float total=0;
  foreach(var (key,action) in keys){
   var cap=DisplayText("Key",key,0,6,10,20,13,MenuTheme.Accent,legend.transform,TextAlignmentOptions.Center,3);var label=DisplayText("Key action",action,0,5,10,22,16,MenuTheme.Dim,legend.transform,TextAlignmentOptions.Left,2);
   float capW=cap.GetPreferredValues(key).x+26,actionW=label.GetPreferredValues(action).x+6;parts.Add((cap,label,capW,actionW));total+=capW+12+actionW;
  }
  total+=(parts.Count-1)*44;float x=600-total/2;
  foreach(var part in parts){
   var cap=Panel("Keycap",x,0,part.capW,32,Alpha(MenuTheme.Frame,.85f),legend.transform).GetComponent<Image>();cap.sprite=MenuTheme.Chamfer(5,1.2f);cap.type=Image.Type.Sliced;
   part.cap.transform.SetParent(cap.transform,false);part.cap.rectTransform.anchoredPosition=new Vector2(0,-6);part.cap.rectTransform.sizeDelta=new Vector2(part.capW,20);
   part.action.rectTransform.anchoredPosition=new Vector2(x+part.capW+12,-5);part.action.rectTransform.sizeDelta=new Vector2(part.actionW,22);
   x+=part.capW+12+part.actionW+44;
  }
  Reveal(legend,.25f+revealOrder*.045f,new Vector2(0,10));
  LinkMenu();
 }
 // One selectable row: index, centred label, light band with hairlines and corner brackets driven by MenuCue.
 Button MenuOption(string name,float y,Action action,string label=null,bool marked=false,Action selected=null,Transform parent=null,float? width=null,float? cx=null){
  const float h=56;float w=(width??menuW-80),x=(cx??menuCx)-w/2;bool inMenu=parent==null||parent==menu;
  var host=Panel(name,x,y,w,h,new Color(1,1,1,.001f),parent??menu);host.GetComponent<Image>().raycastTarget=true;
  var band=Panel("Selection band",0,0,w,h,Color.clear,host.transform).GetComponent<Image>();band.sprite=MenuTheme.Ramp(true);
  var edges=new[]{Panel("Band edge",0,0,w,1,Color.clear,host.transform).GetComponent<Image>(),Panel("Band edge",0,h-1,w,1,Color.clear,host.transform).GetComponent<Image>()};foreach(var edge in edges)edge.sprite=MenuTheme.Ramp(true);
  TMP_Text index=null;
  if(inMenu){index=DisplayText("Index",(menuOrder.Count+1).ToString("00"),26,18,40,22,14,MenuTheme.Dim,host.transform,TextAlignmentOptions.Left,2);Panel("Index rule",64,28,16,1,Alpha(MenuTheme.Frame,.5f),host.transform);}
  var text=Text("Text",label??name,0,8,w,40,27,marked?MenuTheme.Accent:MenuTheme.Dim,host.transform,TextAlignmentOptions.Center);text.font=Display;text.characterSpacing=4;text.rectTransform.pivot=new Vector2(.5f,.5f);text.rectTransform.anchoredPosition=new Vector2(w/2,-h/2);
  // Stretch to the row so bracket offsets are measured from the row's top-left, like the band and label.
  var brackets=new GameObject("Brackets",typeof(RectTransform));brackets.transform.SetParent(host.transform,false);Stretch(brackets);
  foreach(bool left in new[]{true,false})foreach(bool top in new[]{true,false}){
   Panel("Bracket tick",left?0:w-18,top?0:h-2,18,2,MenuTheme.Glow,brackets.transform);Panel("Bracket tick",left?0:w-2,top?0:h-14,2,14,MenuTheme.Glow,brackets.transform);
  }
  brackets.SetActive(false);
  var button=host.AddComponent<Button>();button.transition=Selectable.Transition.None;
  var cue=host.AddComponent<MenuCue>();cue.Label=text;cue.Index=index;cue.Band=band;cue.Edges=edges;cue.Brackets=brackets;cue.Marked=marked;cue.Selected=selected;cue.Moved=()=>Sound.Cue("typing");
  button.onClick.AddListener(()=>{Sound.Cue("ui");action();});
  Reveal(host,inMenu?.12f+revealOrder++*.05f:.12f,new Vector2(-26,0));
  if(inMenu)menuOrder.Add(button);if(marked)preferredFocus=button;return button;
 }
 TMP_Text MenuNote(string name,string text,float y,float size,Color color,float height=40){var note=Text(name,text,menuCx-menuW/2,y,menuW,height,size,color,menu,TextAlignmentOptions.Center);Reveal(note.gameObject,.12f+revealOrder*.05f,new Vector2(0,8));return note;}
 // Explicit up/down links with wrap-around, so arrows never escape to the corner icons.
 static void LinkVertical(IList<Selectable> items){
  for(int i=0;i<items.Count;i++){var nav=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=items[(i-1+items.Count)%items.Count],selectOnDown=items[(i+1)%items.Count]};if(!(items[i] is Slider)){nav.selectOnLeft=nav.selectOnUp;nav.selectOnRight=nav.selectOnDown;}items[i].navigation=nav;}
 }
 void LinkMenu(){if(menuOrder.Count>0)LinkVertical(menuOrder);}
 void FocusMenu(Transform parent){
  MenuCue.Silent=true;try{
   var target=parent==menu&&preferredFocus!=null&&preferredFocus.gameObject.activeInHierarchy?preferredFocus:parent.GetComponentsInChildren<Selectable>().FirstOrDefault(s=>s.gameObject.activeInHierarchy&&s.IsInteractable());
   EventSystem.current.SetSelectedGameObject(null);EventSystem.current.SetSelectedGameObject(target==null?null:target.gameObject);
  }finally{MenuCue.Silent=false;}
 }
}}
