using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace LastKey {
// Ambient motion for menu screens: drifting grid and scanlines, floating motes, a live clock,
// and a hologram title that settles in on entry and glitches with chromatic ghosts now and then.
public sealed class MenuFx:MonoBehaviour {
 public RawImage Scan,Grid;public Image Sweep;public TMP_Text Title,Clock,ProgressText;public TMP_Text[] Ghosts;public Image[] Motes;public Image Progress;
 float born,nextGlitch,glitchUntil,baseSpacing;bool anchored;Vector2 titleHome;
 void OnEnable(){born=Time.unscaledTime;nextGlitch=born+1.6f;}
 void Update(){
  float t=Time.unscaledTime,age=t-born;
  if(Scan!=null){var r=Scan.uvRect;r.y=-(t*.6f)%1f;Scan.uvRect=r;}
  if(Grid!=null){var r=Grid.uvRect;r.x=(t*.010f)%1f;r.y=(t*.018f)%1f;Grid.uvRect=r;}
  if(Sweep!=null)Sweep.rectTransform.anchoredPosition=new Vector2(0,-Mathf.Repeat(t*140,1400)+160);
  if(Clock!=null)Clock.text="SYS  "+System.DateTime.Now.ToString("HH:mm:ss");
  if(Progress!=null&&ProgressText!=null)ProgressText.text=Mathf.RoundToInt(Progress.fillAmount*100).ToString("00")+"%";
  if(Motes!=null)for(int i=0;i<Motes.Length;i++){
   float seed=i*7.31f,speed=9+(i%5)*5,rise=Mathf.Repeat(seed*53+t*speed,1180);
   Motes[i].rectTransform.anchoredPosition=new Vector2(Mathf.Repeat(seed*263,1920)+Mathf.Sin(t*.35f+seed)*22,-(1120-rise));
   float edge=Mathf.Clamp01(rise/160)*Mathf.Clamp01((1180-rise)/220);var c=Motes[i].color;c.a=edge*(.22f+.18f*Mathf.Sin(t*1.7f+seed));Motes[i].color=c;
  }
  if(Title==null)return;
  if(!anchored){anchored=true;titleHome=Title.rectTransform.anchoredPosition;baseSpacing=Title.characterSpacing;}
  // Entry: letters close in from wide spacing while fading up.
  float intro=Mathf.Clamp01(age/.95f),settle=1-Mathf.Pow(1-intro,3);
  Title.characterSpacing=Mathf.Lerp(baseSpacing+26,baseSpacing,settle);
  if(t>nextGlitch){glitchUntil=t+Random.Range(.05f,.13f);nextGlitch=t+Random.Range(3f,6.5f);}
  bool glitch=t<glitchUntil;float jitter=glitch?Random.Range(-5f,5f):0;
  var color=Title.color;color.a=settle*(glitch?Random.Range(.55f,.85f):.94f+.06f*Mathf.Sin(t*2.1f));Title.color=color;
  Title.rectTransform.anchoredPosition=titleHome+new Vector2(jitter,0);
  if(Ghosts==null)return;
  for(int i=0;i<Ghosts.Length;i++){
   var ghost=Ghosts[i];if(ghost==null)continue;float side=i==0?-1:1;
   float split=glitch?Random.Range(6f,14f):2.2f+(1-settle)*10;
   ghost.characterSpacing=Title.characterSpacing;ghost.rectTransform.anchoredPosition=titleHome+new Vector2(side*split+jitter,glitch?Random.Range(-2f,2f):0);
   var g=ghost.color;g.a=settle*(glitch?.6f:.18f)+(1-settle)*.35f*intro;ghost.color=g;
  }
 }
}}
