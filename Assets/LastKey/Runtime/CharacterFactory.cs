using System;using System.Linq;using UnityEngine;

namespace LastKey {

public static class CharacterFactory {

static readonly string[] Models={"rain","snow","snow","snow"};

public static Transform CreateStanding(Transform parent,int index,Color accent,out Animator animator){

var root=new GameObject(new[]{"CIPHER_Valeria_Rojas","UPLINK_Ethan_Cole","RELAY_Akira_Mori","VECTOR_Noah_Bennett"}[index]);root.transform.SetParent(parent,false);

var prefab=Resources.Load<GameObject>("VisualCharacters/"+Models[index]);if(prefab==null)throw new InvalidOperationException("Blender Studio visual asset missing "+Models[index]);var body=UnityEngine.Object.Instantiate(prefab,root.transform);body.name="Blender Studio imported modern outfit";

animator=body.GetComponentInChildren<Animator>();if(animator==null||animator.avatar==null||!animator.avatar.isValid||!animator.avatar.isHuman)throw new InvalidOperationException("Modular Humanoid avatar invalid: "+Models[index]);animator.enabled=false;





var renderers=body.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.enabled).ToArray();Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);

float scale=new[]{1.73f,1.81f,1.76f,1.85f}[index]/bounds.size.y;root.transform.localScale=Vector3.one*scale;

foreach(var r in renderers){r.updateWhenOffscreen=true;
 var mats=r.materials;
 foreach(var m in mats){m.SetColor("_ShadowMapColor",new Color(.43f,.48f,.60f));m.SetFloat("_OutlineWidth",.25f);string n=m.name.ToLowerInvariant();if(n.Contains("top")||n.Contains("shirt")||n.Contains("pants")||n.Contains("jeans"))m.SetShaderPassEnabled("Outline",false);
 if(n.Contains("top")||n.Contains("shirt"))m.SetColor("_BaseColor",accent*.7f);
 else if(!n.Contains("pant")&&!n.Contains("jean")&&!n.Contains("shoe")&&!n.Contains("eye")&&(n.Contains("body")||n.Contains("hands")||n.Contains("head")))m.SetColor("_BaseColor",new[]{new Color(.68f,.4f,.27f),new Color(.82f,.58f,.4f),new Color(.72f,.51f,.36f),new Color(.35f,.19f,.13f)}[index]);
 else if(n.Contains("hair"))m.SetColor("_BaseColor",new[]{new Color(.08f,.045f,.025f),new Color(.3f,.12f,.055f),new Color(.025f,.035f,.055f),new Color(.05f,.03f,.025f)}[index]);
 }
}
root.transform.localScale=new Vector3(scale*new[]{1f,1.03f,.94f,1.13f}[index],scale,scale);

var head=animator.GetBoneTransform(HumanBodyBones.Head);
if(index==1||index==2){foreach(var r in renderers)if(r.name.ToLowerInvariant().Contains("hair"))r.enabled=false;
 var hair=VisualProps.Fit(index==1?"Hair_SimpleParted":"Hair_Buzzed",head,head.InverseTransformPoint(head.position+Vector3.up*(index==1?.13f:.11f)),index==1?new Vector3(.285f,.26f,.295f):new Vector3(.275f,.22f,.285f),index==1?new Color(.27f,.12f,.055f):new Color(.025f,.035f,.055f));
 hair.name="Imported Quaternius hairstyle";}
if(index==3){var beard=VisualProps.Fit("Hair_Beard",head,head.InverseTransformPoint(head.position+Vector3.up*.055f+Vector3.forward*.085f),new Vector3(.20f,.12f,.15f),new Color(.035f,.02f,.016f));beard.name="Imported Quaternius beard";}
// Original free garments and hair meshes; no clothing modelled from scratch.

var hips=animator.GetBoneTransform(HumanBodyBones.Hips);root.transform.localPosition=new Vector3(0,-bounds.min.y*scale,0);

return root.transform;

}

public static Transform Create(Transform station,int index,Color accent,out Renderer collar){

var prefab=Resources.Load<GameObject>("MatchVisuals/ApprovedCharacter");
if(prefab==null)throw new InvalidOperationException("Approved visual prefab missing. Run ProductionVisualSetup.Prepare.");
// Private ActorCore/Mixamo sources are not in the public repo; without them the prefab has no humanoid avatar.
var prefabRig=prefab.GetComponentInChildren<Animator>(true);
if(prefabRig==null||prefabRig.avatar==null||!prefabRig.avatar.isValid||!prefabRig.avatar.isHuman)return StandIn(station,index,accent,out collar);
var body=UnityEngine.Object.Instantiate(prefab,station);body.name=LastKeyGame.Aliases[index]+" / approved character";
var rig=body.GetComponentInChildren<Animator>();var motion=body.AddComponent<ImportedMotionPilot>();motion.Initialize(rig,station,body.GetComponent<ImportedMotionLibrary>().Clips,index);
var visual=body.AddComponent<MatchCharacterVisual>();visual.Motion=motion;visual.Identity=index;motion.Sample(0,7,0);collar=motion.Collar;return body.transform;

}

// Simple seated figure used only when the private character sources are missing (see SETUP_COLABORADORES.md),
// so menus and gameplay can still be reviewed. Exposes a "Head" child for the cameras.
static Transform StandIn(Transform station,int index,Color accent,out Renderer collar){
if(index==0)Debug.LogWarning("LAST KEY: faltan los modelos privados ActorCore/Mixamo; se usan figuras provisionales. Ver SETUP_COLABORADORES.md.");
// Styled as an intentional "operator" mannequin: satin suit, glossy visor, emissive collar and badge in the player colour.
var root=new GameObject(LastKeyGame.Aliases[index]+" / stand-in");root.transform.SetParent(station,false);
var suit=VisualProps.EnvironmentSurface(new Color(.12f,.15f,.20f),false,.42f,.15f);
var skin=VisualProps.EnvironmentSurface(new[]{new Color(.68f,.4f,.27f),new Color(.82f,.58f,.4f),new Color(.72f,.51f,.36f),new Color(.35f,.19f,.13f)}[index],false,.3f,0f);
var visor=VisualProps.EnvironmentSurface(new Color(.012f,.018f,.026f),false,.95f,.6f);visor.EnableKeyword("_EMISSION");visor.SetColor("_EmissionColor",accent*.22f);
var glow=VisualProps.Emissive(accent,2.2f);
Renderer Part(string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material,Quaternion? rotation=null){
var part=GameObject.CreatePrimitive(type);part.name=name;UnityEngine.Object.Destroy(part.GetComponent<Collider>());
part.transform.SetParent(root.transform,false);part.transform.localPosition=position;part.transform.localScale=scale;part.transform.localRotation=rotation??Quaternion.identity;
var renderer=part.GetComponent<Renderer>();renderer.sharedMaterial=material;return renderer;
}
void Limb(string name,Vector3 a,Vector3 b,float width,Material material){Part(name,PrimitiveType.Capsule,(a+b)*.5f,new Vector3(width,Vector3.Distance(a,b)*.5f+width*.25f,width),material,Quaternion.FromToRotation(Vector3.up,b-a));}
Part("Pelvis",PrimitiveType.Sphere,new Vector3(0,.68f,-1.02f),new Vector3(.34f,.18f,.28f),suit);
Part("Torso",PrimitiveType.Capsule,new Vector3(0,.99f,-1.02f),new Vector3(.38f,.30f,.24f),suit);
Part("Shoulders",PrimitiveType.Capsule,new Vector3(0,1.23f,-1.0f),new Vector3(.15f,.24f,.15f),suit,Quaternion.Euler(0,0,90));
Part("Neck",PrimitiveType.Cylinder,new Vector3(0,1.34f,-1.0f),new Vector3(.09f,.05f,.09f),skin);
Part("Head",PrimitiveType.Sphere,new Vector3(0,1.48f,-.99f),new Vector3(.21f,.25f,.23f),skin);
Part("Head visor",PrimitiveType.Sphere,new Vector3(0,1.495f,-.905f),new Vector3(.19f,.075f,.09f),visor);
Part("Chest badge",PrimitiveType.Cube,new Vector3(-.09f,1.16f,-.897f),new Vector3(.07f,.016f,.006f),glow).shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
foreach(float side in new[]{-1f,1f}){
 Limb("Upper arm",new Vector3(side*.25f,1.22f,-1.0f),new Vector3(side*.29f,1.0f,-.84f),.085f,suit);
 Limb("Forearm",new Vector3(side*.29f,1.0f,-.84f),new Vector3(side*.17f,.995f,-.56f),.075f,suit);
 Part("Hand",PrimitiveType.Sphere,new Vector3(side*.16f,.995f,-.53f),new Vector3(.075f,.04f,.10f),skin);
 Limb("Thigh",new Vector3(side*.11f,.66f,-1.0f),new Vector3(side*.12f,.64f,-.64f),.13f,suit);
 Limb("Shin",new Vector3(side*.12f,.64f,-.64f),new Vector3(side*.12f,.24f,-.70f),.11f,suit);
 Part("Foot",PrimitiveType.Cube,new Vector3(side*.12f,.21f,-.66f),new Vector3(.09f,.05f,.18f),suit);
}
collar=Part("Collar",PrimitiveType.Cylinder,new Vector3(0,1.32f,-1.0f),new Vector3(.16f,.022f,.16f),new Material(glow));
collar.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
return root.transform;
}

public static Renderer AttachCollar(Transform root,Animator animator,Transform station,int index,Color accent){
var neckBone=animator.GetBoneTransform(HumanBodyBones.Neck)??animator.GetBoneTransform(HumanBodyBones.Head);
var hardware=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("VisualProps/collar"),station);
hardware.name="Imported tracking collar / Danger";
var renderers=hardware.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
// Fit the ring around the actual imported neck surface, not below the neck joint.
var headBone=animator.GetBoneTransform(HumanBodyBones.Head);
var neckCenter=Vector3.Lerp(neckBone.position,headBone.position,index==0?.38f:.50f);
var skinBounds=new Bounds(neckCenter,Vector3.zero);bool foundSkin=false;
foreach(var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>()){
 if(!skin.enabled||skin.sharedMesh==null||!skin.sharedMesh.isReadable)continue;
 var mesh=skin.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;var binds=mesh.bindposes;var bones=skin.bones;
 for(int n=0;n<vertices.Length;n++){var w=weights[n];var v=vertices[n];
  var world=(bones[w.boneIndex0].localToWorldMatrix*binds[w.boneIndex0]).MultiplyPoint3x4(v)*w.weight0;
  if(w.weight1>0)world+=(bones[w.boneIndex1].localToWorldMatrix*binds[w.boneIndex1]).MultiplyPoint3x4(v)*w.weight1;
  if(w.weight2>0)world+=(bones[w.boneIndex2].localToWorldMatrix*binds[w.boneIndex2]).MultiplyPoint3x4(v)*w.weight2;
  if(w.weight3>0)world+=(bones[w.boneIndex3].localToWorldMatrix*binds[w.boneIndex3]).MultiplyPoint3x4(v)*w.weight3;
  var offset=world-neckCenter;
  if(Mathf.Abs(offset.y)<.012f&&new Vector2(offset.x,offset.z).magnitude<.105f){if(!foundSkin){skinBounds=new Bounds(world,Vector3.zero);foundSkin=true;}else skinBounds.Encapsulate(world);}
 }
}
var ring=renderers.First(r=>r.name.EndsWith("_0"));
// The source light sat above the antenna housing. Mount it flush on the band.
foreach(var part in renderers)if(part.name.EndsWith("_2")){var local=part.transform.localPosition;local.y=ring.transform.localPosition.y;part.transform.localPosition=local;}
var fitCenter=foundSkin?new Vector3(skinBounds.center.x,neckCenter.y,skinBounds.center.z):neckCenter;
var diameter=foundSkin?new Vector3(Mathf.Clamp(skinBounds.size.x+.010f,.10f,new[]{.115f,.16f,.15f,.175f}[index]),.024f,Mathf.Clamp(skinBounds.size.z+.010f,.10f,new[]{.115f,.145f,.14f,.15f}[index])):new Vector3(index==0?.12f:.135f,.024f,index==0?.12f:.135f);
// Imported torus has an inner diameter ~83% of its outer diameter.
hardware.transform.localScale=Vector3.Scale(hardware.transform.localScale,new Vector3(diameter.x/ .83f/ring.bounds.size.x,diameter.y/ring.bounds.size.y,diameter.z/ .83f/ring.bounds.size.z));
hardware.transform.position+=fitCenter-ring.bounds.center;
// This source part includes a protruding antenna; omit it to keep the jaw clear.
foreach(var part in renderers)if(part.name.EndsWith("_1"))part.enabled=false;
Debug.Log("LAST_KEY_COLLAR_FIT "+index+" neck="+fitCenter+" measured="+foundSkin+" inner="+diameter);
hardware.transform.SetParent(neckBone,true);
Material indicator=null;
foreach(var r in renderers){var mats=r.sharedMaterials;for(int j=0;j<mats.Length;j++){
 var source=mats[j];Color color=source==null?Color.gray:source.color;
 bool light=(source!=null&&source.name.ToLowerInvariant().Contains("glow"))||(color.g>.45f&&color.b>.35f&&color.r<color.g*.75f);
 mats[j]=VisualProps.Surface(light?accent:new Color(.09f,.12f,.16f),light);
 if(light)indicator=mats[j];
}r.sharedMaterials=mats;}
if(indicator==null){indicator=renderers[renderers.Length-1].material;indicator.SetFloat("_UseEmission",1);}
var collarVisual=hardware.AddComponent<CollarVisual>();collarVisual.Initialize(indicator);return ring;


}

static Material Material(Color tint,bool glow=false){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.color=tint;m.SetFloat("_Smoothness",.22f);if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",tint*1.2f);}return m;}

}}


