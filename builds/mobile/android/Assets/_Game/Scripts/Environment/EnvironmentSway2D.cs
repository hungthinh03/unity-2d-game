using UnityEngine;
namespace NordicPlatformer.Environment
{
    /// <summary>Rotate only an art child about its authored base, never its collider.</summary>
    public sealed class EnvironmentSway2D : MonoBehaviour
    {
        public LevelAtmosphereProfile profile;
        public float phase, strength=1;
        Quaternion rest;
        void Awake()=>rest=transform.localRotation;
        void LateUpdate()
        {
            if(profile==null||Time.timeScale==0)return;
            float t=Time.time*profile.windFrequency+phase;
            transform.localRotation=rest*Quaternion.Euler(0,0,(Mathf.Sin(t)+.28f*Mathf.Sin(t*2.17f))*profile.windDegrees*strength);
        }
    }
}
