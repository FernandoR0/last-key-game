using UnityEngine;
namespace LastKey {
// Entrance motion for menu elements: fades in and slides from an offset, staggered by Delay.
// Replays each time the object is re-enabled (sound popup). Unscaled time, so it also runs while paused.
[RequireComponent(typeof(RectTransform))]
public sealed class MenuReveal:MonoBehaviour {
 public float Delay,Duration=.45f,ScaleFrom=1;public Vector2 From=new Vector2(-28,0);
 CanvasGroup group;RectTransform rect;Vector2 home;bool homed,done;float start;
 void OnEnable(){
  rect=(RectTransform)transform;if(!TryGetComponent(out group))group=gameObject.AddComponent<CanvasGroup>();
  if(!homed){homed=true;home=rect.anchoredPosition;}
  start=Time.unscaledTime;done=false;Apply(0);
 }
 void OnDisable(){if(homed)Apply(1);}
 void Update(){
  if(done)return;float t=Mathf.Clamp01((Time.unscaledTime-start-Delay)/Mathf.Max(.01f,Duration));Apply(t);done=t>=1;
 }
 void Apply(float t){
  float e=1-Mathf.Pow(1-t,3);group.alpha=e;rect.anchoredPosition=home+From*(1-e);
  float s=Mathf.LerpUnclamped(ScaleFrom,1,e);rect.localScale=new Vector3(s,s,1);
 }
}}
