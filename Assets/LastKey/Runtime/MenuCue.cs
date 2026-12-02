using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace LastKey {
// Selection look for sci-fi menu rows. Eases between rest and focus: the label brightens and grows, a centred light
// band and hairlines fade in, and corner brackets close in around the row with a soft pulse.
public sealed class MenuCue:MonoBehaviour,ISelectHandler,IDeselectHandler,IPointerEnterHandler {
 public TMP_Text Label,Index;public Image Band;public Image[] Edges;public GameObject Brackets;public bool Marked;public Action Selected;public Action Moved;
 public static bool Silent;
 bool selected;float focus;Image[] bracketImages;RectTransform bracketRect;
 void OnEnable(){selected=EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject==gameObject;focus=selected?1:0;Render();}
 public void OnSelect(BaseEventData data){selected=true;Selected?.Invoke();if(!Silent)Moved?.Invoke();}
 public void OnDeselect(BaseEventData data){selected=false;}
 public void OnPointerEnter(PointerEventData data){if(EventSystem.current!=null&&EventSystem.current.currentSelectedGameObject!=gameObject&&GetComponent<Selectable>().IsInteractable())EventSystem.current.SetSelectedGameObject(gameObject);}
 void Update(){focus=Mathf.MoveTowards(focus,selected?1:0,Time.unscaledDeltaTime*(selected?8:5));Render();}
 void Render(){
  float e=focus*focus*(3-2*focus);Color rest=Marked?MenuTheme.Accent:MenuTheme.Dim,accent=MenuTheme.Accent;
  if(Label!=null){Label.color=Color.Lerp(rest,MenuTheme.Glow,e);Label.rectTransform.localScale=Vector3.one*(1+.045f*e);}
  if(Index!=null)Index.color=Color.Lerp(new Color(rest.r,rest.g,rest.b,.42f),accent,e);
  if(Band!=null)Band.color=new Color(accent.r,accent.g,accent.b,.17f*e+(Marked?.05f:0));
  if(Edges!=null)foreach(var edge in Edges)if(edge!=null)edge.color=new Color(accent.r,accent.g,accent.b,.65f*e+(Marked?.12f:0));
  if(Brackets==null)return;bool on=e>.01f;if(Brackets.activeSelf!=on)Brackets.SetActive(on);if(!on)return;
  if(bracketRect==null)bracketRect=(RectTransform)Brackets.transform;if(bracketImages==null)bracketImages=Brackets.GetComponentsInChildren<Image>(true);
  bracketRect.localScale=new Vector3(Mathf.Lerp(1.06f,1,e),Mathf.Lerp(1.25f,1,e),1);
  float pulse=.72f+.28f*Mathf.Sin(Time.unscaledTime*4.2f);foreach(var image in bracketImages)image.color=new Color(MenuTheme.Glow.r,MenuTheme.Glow.g,MenuTheme.Glow.b,e*pulse);
 }
}}
