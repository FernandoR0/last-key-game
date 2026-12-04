using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LastKey
{
    // Cinematic finish for the arena camera, built at runtime (no profile assets):
    // ACES grade, restrained bloom for HDR emissives, cool shadows, vignette, fine grain,
    // SMAA, a box-projected reflection probe, portrait depth of field and short event pulses.
    // Requires PostProcessData on LastKeyRenderer (ProjectBuilder assigns it).
    public sealed class VisualPolish:MonoBehaviour
    {
        public enum PulseKind {Error,Combo,Elimination}
        ArenaFactory arena;Volume volume;ReflectionProbe probe;
        Bloom bloom;Vignette vignette;ChromaticAberration aberration;DepthOfField depth;ColorAdjustments grade;
        float focusDistance,focusWeight,errorPulse,comboPulse,eliminationPulse;bool probeQueued;
        const float BloomBase=.55f,VignetteBase=.30f,AberrationBase=.035f;
        static readonly Color VignetteRest=new Color(0,.008f,.016f),VignetteAlarm=new Color(.42f,0,.04f);

        public void Initialize(ArenaFactory value)
        {
            arena=value;
            var profile=ScriptableObject.CreateInstance<VolumeProfile>();profile.name="LAST KEY runtime grade";
            var tone=profile.Add<Tonemapping>(true);tone.mode.Override(TonemappingMode.ACES);
            grade=profile.Add<ColorAdjustments>(true);grade.postExposure.Override(.55f);grade.contrast.Override(12);grade.saturation.Override(-6);
            var balance=profile.Add<WhiteBalance>(true);balance.temperature.Override(-7);balance.tint.Override(2);
            // Teal-steel shadows, neutral mids, faintly warm highlights: keeps skin and amber accents readable.
            var split=profile.Add<ShadowsMidtonesHighlights>(true);split.shadows.Override(new Vector4(.90f,.98f,1.10f,0));split.highlights.Override(new Vector4(1.04f,1.01f,.97f,0));
            bloom=profile.Add<Bloom>(true);bloom.threshold.Override(1.0f);bloom.intensity.Override(BloomBase);bloom.scatter.Override(.62f);bloom.tint.Override(new Color(.88f,.97f,1f));bloom.highQualityFiltering.Override(true);
            vignette=profile.Add<Vignette>(true);vignette.intensity.Override(VignetteBase);vignette.smoothness.Override(.42f);vignette.color.Override(VignetteRest);
            var grain=profile.Add<FilmGrain>(true);grain.type.Override(FilmGrainLookup.Thin1);grain.intensity.Override(.12f);grain.response.Override(.85f);
            aberration=profile.Add<ChromaticAberration>(true);aberration.intensity.Override(AberrationBase);
            // Gaussian far-field blur: only the background softens behind portraits, the subject stays crisp.
            depth=profile.Add<DepthOfField>(true);depth.mode.Override(DepthOfFieldMode.Gaussian);depth.gaussianStart.Override(80);depth.gaussianEnd.Override(120);depth.gaussianMaxRadius.Override(1.2f);depth.highQualitySampling.Override(true);
            var host=new GameObject("Post FX volume");host.transform.SetParent(arena.Root.transform,false);
            volume=host.AddComponent<Volume>();volume.isGlobal=true;volume.priority=10;volume.sharedProfile=profile;

            arena.Camera.allowHDR=true;
            var data=arena.Camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;data.antialiasingQuality=AntialiasingQuality.High;data.stopNaN=true;

            // Box-projected probe so glossy floor, desks and bezels reflect the room instead of a default sky.
            QualitySettings.realtimeReflectionProbes=true;RenderSettings.skybox=null;
            var probeHost=new GameObject("Arena reflections");probeHost.transform.SetParent(arena.Root.transform,false);probeHost.transform.localPosition=new Vector3(0,1.6f,0);
            probe=probeHost.AddComponent<ReflectionProbe>();probe.mode=ReflectionProbeMode.Realtime;probe.refreshMode=ReflectionProbeRefreshMode.ViaScripting;probe.timeSlicingMode=ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size=new Vector3(13.2f,4.6f,10.2f);probe.center=new Vector3(0,.55f,0);probe.boxProjection=true;probe.resolution=256;probe.hdr=true;probe.clearFlags=ReflectionProbeClearFlags.SolidColor;probe.backgroundColor=RenderSettings.fogColor;probe.intensity=.9f;probe.nearClipPlane=.1f;probe.farClipPlane=30;
            probeQueued=true;
        }
        // Re-captures reflections after stations move (character choice rearranges the arena).
        public void RefreshReflections(){probeQueued=true;}
        // distance<=0 releases focus. Only portraits and the winner shot use it.
        public void Focus(float distance){if(distance>0)focusDistance=distance;targetFocus=distance>0;}
        bool targetFocus;
        public void Pulse(PulseKind kind)
        {
            if(kind==PulseKind.Error)errorPulse=1;else if(kind==PulseKind.Combo)comboPulse=1;else eliminationPulse=1;
        }
        void LateUpdate()
        {
            if(volume==null)return;float dt=Time.unscaledDeltaTime;
            if(probeQueued&&Time.frameCount>2){probeQueued=false;probe.RenderProbe();}
            errorPulse=Mathf.MoveTowards(errorPulse,0,dt/.38f);comboPulse=Mathf.MoveTowards(comboPulse,0,dt/.7f);eliminationPulse=Mathf.MoveTowards(eliminationPulse,0,dt/.6f);
            float e=errorPulse*errorPulse,c=comboPulse*comboPulse,x=eliminationPulse*eliminationPulse;
            vignette.intensity.value=VignetteBase+.14f*e+.06f*x;vignette.color.value=Color.Lerp(VignetteRest,VignetteAlarm,Mathf.Max(e,x*.7f));
            bloom.intensity.value=BloomBase+.55f*c+.35f*x;aberration.intensity.value=AberrationBase+.22f*e+.45f*x;
            focusWeight=Mathf.MoveTowards(focusWeight,targetFocus?1:0,dt*1.6f);float w=focusWeight*focusWeight*(3-2*focusWeight);
            depth.active=w>.001f;depth.gaussianStart.value=Mathf.Lerp(60,focusDistance+.55f,w);depth.gaussianEnd.value=Mathf.Lerp(90,focusDistance+4.8f,w);
        }
    }
}
