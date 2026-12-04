using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace LastKey {
// Sci-fi menu palette, display font and procedural sprites shared by every non-gameplay screen. No image assets.
public static class MenuTheme {
 public static readonly Color Glow=new Color(.93f,.98f,1f),Dim=new Color(.62f,.72f,.78f,.78f),Accent=new Color(.36f,.88f,.86f),Amber=new Color(.93f,.74f,.42f),Veil=new Color(.012f,.03f,.045f,.72f),Frame=new Color(.55f,.85f,.9f,.55f);
 // Glass surface behind menu content and the faint chromatic tint used by the title ghosts.
 public static readonly Color Deep=new Color(.012f,.04f,.058f,.78f),Ghost=new Color(1f,.32f,.42f);
 static TMP_FontAsset display;static bool loaded;static Texture2D scanlines,grid;static Sprite vignette,sweep,sheen,dot;
 static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();

 // Orbitron is loaded at runtime as a dynamic TMP asset; the body font stays as fallback for accents and ñ.
 public static TMP_FontAsset Display(TMP_FontAsset fallback){
  if(!loaded){loaded=true;var source=Resources.Load<Font>("Fonts/Orbitron");if(source!=null){display=TMP_FontAsset.CreateFontAsset(source);if(display!=null){display.name="Orbitron SDF (runtime)";var chain=new List<TMP_FontAsset>();var bodyFace=Body(fallback);if(bodyFace!=null&&bodyFace!=fallback)chain.Add(bodyFace);if(fallback!=null)chain.Add(fallback);display.fallbackFontAssetTable=chain;}}}
  return display??fallback;
 }
 // Rajdhani (OFL) for body copy and labels: narrow, technical and calmer than the display face. Liberation stays as fallback
 // for glyphs Rajdhani lacks (arrows, minus sign). SemiBold is used for names and emphasis.
 static TMP_FontAsset body,bodyStrong;static bool bodyLoaded;
 public static TMP_FontAsset Body(TMP_FontAsset fallback,bool strong=false){
  if(!bodyLoaded){bodyLoaded=true;body=Runtime("Fonts/Rajdhani-Medium","Rajdhani Medium SDF (runtime)",fallback);bodyStrong=Runtime("Fonts/Rajdhani-SemiBold","Rajdhani SemiBold SDF (runtime)",fallback);}
  return (strong?bodyStrong??body:body)??fallback;
 }
 static TMP_FontAsset Runtime(string resource,string name,TMP_FontAsset fallback){
  var source=Resources.Load<Font>(resource);if(source==null)return null;var asset=TMP_FontAsset.CreateFontAsset(source);if(asset==null)return null;
  asset.name=name;if(fallback!=null)asset.fallbackFontAssetTable=new List<TMP_FontAsset>{fallback};return asset;
 }
 // Procedural UI sprites are rendered at 2x and imported at 200 PPU: same layout size, crisp edges at 1440p/4K.
 const int Supersample=2;

 static Texture2D NewTexture(int w,int h,TextureWrapMode wrap){return new Texture2D(w,h,TextureFormat.RGBA32,false){wrapMode=wrap,filterMode=FilterMode.Bilinear};}

 // Tiled with RawImage.uvRect so it can scroll; 4 px period at the 1080p reference.
 public static Texture2D Scanlines(){
  if(scanlines!=null)return scanlines;var tex=NewTexture(2,4,TextureWrapMode.Repeat);
  for(int y=0;y<4;y++)for(int x=0;x<2;x++)tex.SetPixel(x,y,new Color(0,0,0,y==0?.30f:y==1?.16f:0));tex.Apply();
  return scanlines=tex;
 }
 // 64 px floor grid with brighter crossings; tiled and drifted by MenuFx.
 public static Texture2D Grid(){
  if(grid!=null)return grid;var tex=NewTexture(64,64,TextureWrapMode.Repeat);
  for(int y=0;y<64;y++)for(int x=0;x<64;x++){bool line=x==0||y==0;bool cross=(x<3||x>61)&&(y<3||y>61);tex.SetPixel(x,y,new Color(1,1,1,cross?.55f:line?.16f:0));}
  tex.Apply();return grid=tex;
 }
 // Soft horizontal light band that travels down the screen.
 public static Sprite Sweep(){
  if(sweep!=null)return sweep;var tex=NewTexture(1,64,TextureWrapMode.Clamp);
  for(int y=0;y<64;y++){float t=y/63f;tex.SetPixel(0,y,new Color(1,1,1,Mathf.Pow(Mathf.Sin(t*Mathf.PI),3)*.05f));}tex.Apply();
  return sweep=Sprite.Create(tex,new Rect(0,0,1,64),new Vector2(.5f,.5f));
 }
 public static Sprite Vignette(){
  if(vignette!=null)return vignette;const int size=256;var tex=NewTexture(size,size,TextureWrapMode.Clamp);
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){float dx=(x+.5f)/size*2-1,dy=(y+.5f)/size*2-1;float d=Mathf.Sqrt(dx*dx*.8f+dy*dy);tex.SetPixel(x,y,new Color(0,0,0,Mathf.SmoothStep(0,.92f,Mathf.InverseLerp(.45f,1.35f,d))));}
  tex.Apply();return vignette=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f));
 }
 // Top-lit glass sheen: bright at the top edge, clear by the middle.
 public static Sprite Sheen(){
  if(sheen!=null)return sheen;var tex=NewTexture(1,64,TextureWrapMode.Clamp);
  for(int y=0;y<64;y++){float t=Mathf.Clamp01((y/63f-.55f)/.45f);tex.SetPixel(0,y,new Color(1,1,1,t*t));}tex.Apply();
  return sheen=Sprite.Create(tex,new Rect(0,0,1,64),new Vector2(.5f,.5f));
 }
 // Soft round glow used for floating motes.
 public static Sprite Dot(){
  if(dot!=null)return dot;const int size=32;var tex=NewTexture(size,size,TextureWrapMode.Clamp);
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(size/2f,size/2f))/(size/2f);float a=Mathf.Clamp01(1-d);tex.SetPixel(x,y,new Color(1,1,1,a*a));}
  tex.Apply();return dot=Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f));
 }
 // Horizontal ramp. centre: peaks mid-width (selection band, rules). Otherwise bright on the left and fading right.
 public static Sprite Ramp(bool centre){
  string key=centre?"ramp-c":"ramp-l";if(cache.TryGetValue(key,out var cached))return cached;var tex=NewTexture(128,1,TextureWrapMode.Clamp);
  for(int x=0;x<128;x++){float t=x/127f;float a=centre?Mathf.Pow(Mathf.Sin(t*Mathf.PI),1.4f):Mathf.Pow(1-t,1.6f);tex.SetPixel(x,0,new Color(1,1,1,a));}tex.Apply();
  return cache[key]=Sprite.Create(tex,new Rect(0,0,128,1),new Vector2(.5f,.5f));
 }
 // Cut-corner shape for 9-sliced Images. edge<=0 gives a solid fill; edge>0 gives an anti-aliased outline that wide.
 public static Sprite Chamfer(int cut,float edge=0){
  string key="chamfer-"+cut+"-"+edge;if(cache.TryGetValue(key,out var cached))return cached;
  const int s=Supersample;int size=cut*2+8,border=cut+3;var tex=NewTexture(size*s,size*s,TextureWrapMode.Clamp);
  for(int y=0;y<size*s;y++)for(int x=0;x<size*s;x++){
   float px=(x+.5f)/s,py=(y+.5f)/s,rx=size-px,ry=size-py;
   float d=Mathf.Min(Mathf.Min(px,py),Mathf.Min(rx,ry));
   d=Mathf.Min(d,Mathf.Min((px+py-cut)*.7071f,(rx+py-cut)*.7071f));d=Mathf.Min(d,Mathf.Min((px+ry-cut)*.7071f,(rx+ry-cut)*.7071f));
   float inside=Mathf.Clamp01(d*s+.5f);float a=edge<=0?inside:inside*Mathf.Clamp01((edge-d)*s+.5f);
   tex.SetPixel(x,y,new Color(1,1,1,a));
  }
  tex.Apply();
  return cache[key]=Sprite.Create(tex,new Rect(0,0,size*s,size*s),new Vector2(.5f,.5f),100*s,0,SpriteMeshType.FullRect,new Vector4(border*s,border*s,border*s,border*s));
 }
 // Rounded rectangle for 9-sliced Images (HUD glass, pills, bars). edge>0 gives an anti-aliased outline that wide.
 public static Sprite Rounded(int radius,float edge=0){
  string key="round-"+radius+"-"+edge;if(cache.TryGetValue(key,out var cached))return cached;
  const int s=Supersample;int size=radius*2+4;float half=size/2f;var tex=NewTexture(size*s,size*s,TextureWrapMode.Clamp);
  for(int y=0;y<size*s;y++)for(int x=0;x<size*s;x++){
   float qx=Mathf.Abs((x+.5f)/s-half)-(half-radius),qy=Mathf.Abs((y+.5f)/s-half)-(half-radius);
   float outside=new Vector2(Mathf.Max(qx,0),Mathf.Max(qy,0)).magnitude+Mathf.Min(Mathf.Max(qx,qy),0)-radius;float d=-outside;
   float inside=Mathf.Clamp01(d*s+.5f);float a=edge<=0?inside:inside*Mathf.Clamp01((edge-d)*s+.5f);
   tex.SetPixel(x,y,new Color(1,1,1,a));
  }
  tex.Apply();int border=(radius+1)*s;
  return cache[key]=Sprite.Create(tex,new Rect(0,0,size*s,size*s),new Vector2(.5f,.5f),100*s,0,SpriteMeshType.FullRect,new Vector4(border,border,border,border));
 }
 // Progress fill: dim tail rising to a bright head on the right, with rounded ends.
 public static Sprite Bar(){
  const string key="bar";if(cache.TryGetValue(key,out var cached))return cached;
  const int w=256,h=16;var tex=NewTexture(w,h,TextureWrapMode.Clamp);
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   float t=x/(w-1f);float body=Mathf.Lerp(.28f,1f,Mathf.Pow(t,1.6f));float dy=Mathf.Abs((y+.5f)-h/2f)/(h/2f);float edge=Mathf.Clamp01((1-dy)*h/2f);
   float ends=Mathf.Clamp01(Mathf.Min(x+.5f,w-x-.5f)/(h/2f)*1.4f);tex.SetPixel(x,y,new Color(1,1,1,body*edge*Mathf.Min(1,ends+.35f)));
  }
  tex.Apply();return cache[key]=Sprite.Create(tex,new Rect(0,0,w,h),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(8,0,8,0));
 }
 // Adds a soft glow to a TMP label without extra assets (per-instance material).
 public static void GlowText(TMP_Text label,Color glow,float power=.35f){
  label.fontMaterial.EnableKeyword(ShaderUtilities.Keyword_Underlay);label.fontMaterial.SetColor(ShaderUtilities.ID_UnderlayColor,new Color(glow.r,glow.g,glow.b,.55f));label.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlaySoftness,power);label.fontMaterial.SetFloat(ShaderUtilities.ID_UnderlayDilate,.25f);
 }
}}
