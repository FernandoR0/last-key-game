using UnityEngine;
using UnityEngine.UI;
namespace LastKey {
// Full-screen veil that dips to a given darkness and eases back out. Unscaled time so it also works while paused.
// Never blocks input (raycastTarget stays off).
[RequireComponent(typeof(Image))]
public sealed class ScreenFade:MonoBehaviour {
 Image veil;float strength,start=-10,length=.5f;
 void Awake(){veil=GetComponent<Image>();veil.raycastTarget=false;Apply(0);}
 public void Dip(float darkness,float duration){if(veil==null)Awake();strength=Mathf.Max(Mathf.Clamp01(darkness),Current());start=Time.unscaledTime;length=Mathf.Max(.05f,duration);Apply(strength);}
 float Current(){if(veil==null)return 0;return veil.color.a;}
 void Update(){
  float t=Mathf.Clamp01((Time.unscaledTime-start)/length);float e=1-(1-t)*(1-t)*(1-t);Apply(strength*(1-e));
 }
 void Apply(float alpha){var c=veil.color;c.a=alpha;veil.color=c;veil.enabled=alpha>.001f;}
}}
