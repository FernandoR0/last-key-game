using UnityEngine;
namespace LastKey
{
    // Role cameras are invisible pose holders; the single arena camera eases between them.
    // Cuts between roles become eased moves, the per-frame roles (first person, wide, events, intro) keep a soft follow,
    // static shots (results, portraits) settle exactly and then release the camera so capture tools can drive it.
    public sealed class CameraDirector
    {
        readonly ArenaFactory arena;
        readonly Camera[] roles=new Camera[6];
        readonly float[] focus=new float[6];
        public string Role {get;private set;}
        public VisualPolish Polish;
        int active=-1;bool owned;
        float moveStart=-10,moveLength;Vector3 fromPosition,position,goalPosition;Quaternion fromRotation,rotation,goalRotation=Quaternion.identity;float fromFov,fov;
        float shakeUntil,shakeLength,shakeAmplitude;
        public CameraDirector(ArenaFactory value)
        {
            arena=value;var names=new[]{"GameplayPlayerCamera","ArenaWideCamera","RivalEventCamera","EliminationCamera","RoundResultCamera","WinnerCamera"};
            for(int i=0;i<roles.Length;i++){var obj=new GameObject(names[i],typeof(Camera));obj.transform.SetParent(arena.Root.transform);roles[i]=obj.GetComponent<Camera>();roles[i].enabled=false;roles[i].fieldOfView=i==0?58:48;}
        }
        void Pose(int role,Vector3 position,Vector3 target,float fov,float focusDistance=0)
        {
            roles[role].transform.position=position;roles[role].transform.LookAt(target);roles[role].fieldOfView=fov;focus[role]=focusDistance;
        }
        // Humanoid head bone, or the "Head" child of a stand-in figure when private character sources are missing.
        Transform Head()
        {
            var character=arena.Characters[arena.HumanIndex];var animator=character.GetComponentInChildren<Animator>();
            var bone=animator!=null&&animator.avatar!=null&&animator.avatar.isHuman?animator.GetBoneTransform(HumanBodyBones.Head):null;
            if(bone!=null)return bone;var standIn=character.Find("Head");return standIn!=null?standIn:character;
        }
        public void Gameplay(bool wide=false)
        {
            var station=arena.Stations[arena.HumanIndex];
            var head=Head();
            Vector3 eye=head.position+station.TransformVector(new Vector3(0,.045f,.18f));
            Pose(0,eye,eye+station.forward*2.0f-station.up*1.8f,94);
            Pose(1,new Vector3(0,5.4f,-7.8f),new Vector3(0,1,1.0f),54);Use(wide?1:0);
        }
        public void Portrait(int index,bool selection=false)
        {
            var station=arena.Stations[index];
            var position=station.TransformPoint(new Vector3(2.1f,1.6f,-.2f));var target=station.TransformPoint(new Vector3(0,1.1f,-1));
            float subject=Vector3.Distance(position,station.TransformPoint(new Vector3(0,1.3f,-1)));
            if(selection)target-=Quaternion.LookRotation(target-position)*Vector3.right*.65f;
            Pose(5,position,target,selection?43:44,subject);Use(5);
        }
        public void Intro(float progress)
        {
            var s=arena.Stations[arena.HumanIndex];float seconds=progress*MusicManager.IntroSeconds;
            var head=Head();
            float pull=Mathf.SmoothStep(0,1,Mathf.InverseLerp(8,29,seconds));
            var close=head.position+s.TransformVector(new Vector3(.34f,-.14f,.72f));
            var wide=s.TransformPoint(new Vector3(.85f,1.60f,.05f));
            var target=Vector3.Lerp(head.position+s.up*.045f,s.TransformPoint(new Vector3(0,1.38f,-.80f)),pull);
            Pose(3,Vector3.Lerp(close,wide,pull),target,Mathf.Lerp(31,42,pull));Use(3);
        }
        public void SnapIntro(){Intro(0);Snap(3);}
        public void Event(int index,bool human)
        {
            var s=arena.Stations[index];int r=human?3:2;
            Pose(r,s.TransformPoint(new Vector3(1.1f,1.9f,.95f)),s.TransformPoint(new Vector3(0,1.03f,-.82f)),48);Use(r);
        }
        public void Results(int winner,bool final)
        {
            if(final){var station=arena.Stations[winner];var position=station.TransformPoint(new Vector3(2.9f,1.9f,0));var target=station.TransformPoint(new Vector3(0,1.40f,-1));float subject=Vector3.Distance(position,target);target-=Quaternion.LookRotation(target-position)*Vector3.right*.95f;Pose(5,position,target,48,subject);Use(5);return;}
            Pose(4,new Vector3(0,4.2f,-7.4f),new Vector3(0,1,1),55);Use(4);
        }
        // Brief, decaying positional and angular jitter (errors). Amplitude in metres.
        public void Shake(float amplitude,float duration){shakeAmplitude=Mathf.Max(amplitude,Time.unscaledTime<shakeUntil?shakeAmplitude:0);shakeLength=duration;shakeUntil=Time.unscaledTime+duration;}
        static float Length(int from,int to)
        {
            if(from<0)return 0;
            if(from==3&&to==0)return 1.1f;              // intro close-up into first person
            if((from==0&&to==1)||(from==1&&to==0))return .7f; // F3 wide toggle
            if(to==5||to==4||from==5||from==4)return 1.25f;   // menus, results and winner
            return .85f;
        }
        void Use(int role)
        {
            Role=roles[role].name;
            for(int i=0;i<4;i++)foreach(var renderer in arena.Characters[i].GetComponentsInChildren<Renderer>())
            {
                string name=renderer.name.ToLowerInvariant();
                bool face=name.Contains("beard")||name.Contains("hairstyle")||name.Contains("head")||name.Contains("hair")||name.Contains("eye")||name.Contains("gums")||name.Contains("teeth")||name.Contains("tongue");
                renderer.shadowCastingMode=role==0&&i==arena.HumanIndex&&face?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:UnityEngine.Rendering.ShadowCastingMode.On;
            }
            if(!Application.isPlaying){Snap(role);return;}
            // Static roles are reused for different shots (winner -> menu portrait), so a changed pose also eases.
            bool reframed=role==active&&role>=4&&(Vector3.Distance(goalPosition,roles[role].transform.position)>.05f||Quaternion.Angle(goalRotation,roles[role].transform.rotation)>1);
            goalPosition=roles[role].transform.position;goalRotation=roles[role].transform.rotation;
            if(role!=active||reframed)
            {
                var cam=arena.Camera.transform;bool tracked=active>=0;
                fromPosition=tracked?position:cam.position;fromRotation=tracked?rotation:cam.rotation;fromFov=tracked?fov:arena.Camera.fieldOfView;
                moveLength=reframed?1.25f:Length(active,role);moveStart=Time.unscaledTime;active=role;
                if(moveLength<=0){position=roles[role].transform.position;rotation=roles[role].transform.rotation;fov=roles[role].fieldOfView;}
            }
            owned=true;
        }
        void Snap(int role)
        {
            active=role;Role=roles[role].name;moveLength=0;goalPosition=roles[role].transform.position;goalRotation=roles[role].transform.rotation;
            position=roles[role].transform.position;rotation=roles[role].transform.rotation;fov=roles[role].fieldOfView;owned=true;Apply();
        }
        // Called from LateUpdate, after animation and every Use of the frame.
        public void Tick()
        {
            if(active<0||!owned)return;
            var target=roles[active].transform;float targetFov=roles[active].fieldOfView;
            float t=moveLength<=0?1:Mathf.Clamp01((Time.unscaledTime-moveStart)/moveLength);
            if(t<1)
            {
                float e=t<.5f?4*t*t*t:1-Mathf.Pow(-2*t+2,3)/2;
                position=Vector3.Lerp(fromPosition,target.position,e);rotation=Quaternion.Slerp(fromRotation,target.rotation,e);fov=Mathf.Lerp(fromFov,targetFov,e);
            }
            else if(active<4)
            {
                float k=1-Mathf.Exp(-Time.deltaTime*7);
                position=Vector3.Lerp(position,target.position,k);rotation=Quaternion.Slerp(rotation,target.rotation,k);fov=Mathf.Lerp(fov,targetFov,k);
            }
            else{position=target.position;rotation=target.rotation;fov=targetFov;}
            Apply();
            // Static shots release the camera once settled; per-frame roles re-claim it on their next Use.
            if(t>=1&&Time.unscaledTime>=shakeUntil)owned=false;
        }
        void Apply()
        {
            Vector3 p=position;Quaternion r=rotation;
            if(Time.unscaledTime<shakeUntil&&shakeLength>0)
            {
                float k=(shakeUntil-Time.unscaledTime)/shakeLength;k*=k;float s=Time.unscaledTime*34;
                p+=rotation*new Vector3(Mathf.PerlinNoise(s,.3f)-.5f,Mathf.PerlinNoise(.7f,s)-.5f,0)*(2*shakeAmplitude*k);
                r*=Quaternion.Euler((Mathf.PerlinNoise(s,5.1f)-.5f)*1.1f*k,(Mathf.PerlinNoise(5.1f,s)-.5f)*1.1f*k,0);
            }
            arena.Camera.transform.SetPositionAndRotation(p,r);arena.Camera.fieldOfView=fov;
            if(Polish!=null)Polish.Focus(active==5?focus[5]:0);
        }
    }
}
