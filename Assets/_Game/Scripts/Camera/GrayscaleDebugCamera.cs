using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace NordicPlatformer.CameraSystem
{
    [DefaultExecutionOrder(800)]
    public sealed class GrayscaleDebugCamera : MonoBehaviour
    {
        [SerializeField] private Camera source;
        [SerializeField] private Camera debugCamera;
        [SerializeField] private Volume grayscaleVolume;
        private bool sourceWasEnabled;
        private UniversalAdditionalCameraData sourceData,debugData;
        public bool GrayscaleEnabled {get;private set;}
        public Camera ActiveCamera=>GrayscaleEnabled?debugCamera:source;
        private void Awake()
        {sourceData=source.GetUniversalAdditionalCameraData();debugData=debugCamera.GetUniversalAdditionalCameraData();debugCamera.enabled=false;}
        private void Update(){if(Keyboard.current!=null && Keyboard.current.f9Key.wasPressedThisFrame)SetGrayscale(!GrayscaleEnabled);}
        public void SetGrayscale(bool value)
        {
            if(value==GrayscaleEnabled || source==null || debugCamera==null)return;
            if(value){sourceWasEnabled=source.enabled;GrayscaleEnabled=true;Sync();source.enabled=false;debugCamera.enabled=true;}
            else{GrayscaleEnabled=false;debugCamera.enabled=false;source.enabled=sourceWasEnabled;}
        }
        private void LateUpdate(){if(GrayscaleEnabled)Sync();}
        private void Sync()
        {
            debugCamera.CopyFrom(source);debugCamera.transform.SetPositionAndRotation(source.transform.position,source.transform.rotation);
            debugCamera.enabled=true;debugCamera.tag="MainCamera";
            debugData.renderPostProcessing=true;debugData.volumeLayerMask=sourceData.volumeLayerMask | (1<<grayscaleVolume.gameObject.layer);
            debugData.volumeTrigger=debugCamera.transform;
        }
        private void OnDisable(){if(GrayscaleEnabled)SetGrayscale(false);}
    }
}
