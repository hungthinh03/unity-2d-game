using UnityEngine;

namespace NordicPlatformer.Environment
{
    [CreateAssetMenu(menuName="Nordic Platformer/Environment/Atmosphere Profile")]
    public sealed class LevelAtmosphereProfile : ScriptableObject
    {
        [Header("Wind — decorative visuals only")]
        [Range(0,5)] public float windDegrees=1.8f;
        [Range(.1f,3)] public float windFrequency=.55f;
        [Header("Camera-local particle budget")]
        [Range(0,64)] public int dustCount=26;
        [Range(0,32)] public int fireflyCount=12;
        public Color dustColor=new Color(1,.87f,.55f,.42f);
        public Color fireflyColor=new Color(.62f,1,.65f,.7f);
        [Header("Mist and light")]
        [Range(0,.3f)] public float mistOpacity=.07f;
        [Range(0,.2f)] public float rayOpacity=.035f;
        public Color mistColor=new Color(.56f,.79f,.8f,1);
        [Header("Background water")]
        [Range(0,.01f)] public float waterDistortion=.0014f;
        [Range(0,3)] public float waterSpeed=.7f;
        [Header("Optional cave region — world X")]
        public bool hasCave=true;
        public Vector2 caveRange=new Vector2(44,81);
        [Min(.1f)] public float caveFadeDistance=5;
        public float CaveBlend(float x)=>hasCave?Mathf.Clamp01((x-caveRange.x)/caveFadeDistance)*Mathf.Clamp01((caveRange.y-x)/caveFadeDistance):0;
    }
}
