using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using NordicPlatformer.World.Map1;

namespace NordicPlatformer.Environment
{
    /// <summary>Applies a VolumeProfile only to explicit background sprites, never the whole camera.</summary>
    [DefaultExecutionOrder(350)]
    public sealed class BackgroundLayerGrade : MonoBehaviour
    {
        [SerializeField] private VolumeProfile profile;
        [SerializeField] private SpriteRenderer[] targets;
        [SerializeField] private Map1AtmosphereTransition transition;
        private MaterialPropertyBlock block;
        public VolumeProfile Profile => profile;
        public void Configure(VolumeProfile value, SpriteRenderer[] renderers, Map1AtmosphereTransition zone)
        { profile=value; targets=renderers; transition=zone; }
        private void OnEnable() { block=new MaterialPropertyBlock(); }
        private void LateUpdate()
        {
            if(profile==null || !profile.TryGet<ColorAdjustments>(out var grade) || !grade.active || targets==null) return;
            float cave=transition!=null?transition.Blend:0;
            foreach(var sr in targets)
            {
                if(sr==null) continue;
                sr.GetPropertyBlock(block);
                block.SetFloat("_Saturation",Mathf.Lerp(1+grade.saturation.value/100,.65f,cave));
                block.SetFloat("_Contrast",Mathf.Lerp(1+grade.contrast.value/100,.80f,cave));
                block.SetFloat("_Brightness",Mathf.Lerp((Mathf.Pow(2,grade.postExposure.value)-1)*.25f,-.07f,cave));
                block.SetColor("_DepthColorFilter",grade.colorFilter.value);
                sr.SetPropertyBlock(block);
            }
        }
        private void OnDisable()
        {
            if(block==null || targets==null) return;
            foreach(var sr in targets)
            {
                if(sr==null || sr.sharedMaterial==null) continue;
                sr.GetPropertyBlock(block);
                foreach(var key in new[]{"_Saturation","_Contrast","_Brightness"})
                    if(sr.sharedMaterial.HasProperty(key)) block.SetFloat(key,sr.sharedMaterial.GetFloat(key));
                block.SetColor("_DepthColorFilter",Color.white);sr.SetPropertyBlock(block);
            }
        }
    }
}
