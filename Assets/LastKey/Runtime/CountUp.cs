using System;
using TMPro;
using UnityEngine;
namespace LastKey {
// Tallies a TMP number from From to Target after Delay with an ease-out, then holds the exact value.
[RequireComponent(typeof(TMP_Text))]
public sealed class CountUp:MonoBehaviour {
 public int From,Target;public float Delay,Duration=.9f;public Func<int,string> Format;
 TMP_Text label;float start;bool done;
 void OnEnable(){label=GetComponent<TMP_Text>();start=Time.unscaledTime;done=false;Show(From);}
 void Update(){
  if(done)return;float t=Mathf.Clamp01((Time.unscaledTime-start-Delay)/Mathf.Max(.01f,Duration));float e=1-Mathf.Pow(1-t,4);
  Show(Mathf.RoundToInt(Mathf.Lerp(From,Target,e)));done=t>=1;
 }
 void Show(int value){if(label!=null)label.text=Format!=null?Format(value):value.ToString();}
}}
