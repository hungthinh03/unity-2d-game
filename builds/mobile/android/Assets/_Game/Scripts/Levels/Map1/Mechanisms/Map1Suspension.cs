using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    // Fixed world anchors stay attached while the platform moves. Only the rope length changes.
    [ExecuteAlways]
    public sealed class Map1Suspension : MonoBehaviour
    {
        public Transform platform;
        public SpriteRenderer[] ropes;
        public Vector3[] anchors;
        public Vector3[] attachments;
        void LateUpdate() => Refresh();
        public void Refresh()
        {
            if(platform==null||ropes==null||anchors==null||attachments==null)return;
            for(int i=0;i<ropes.Length&&i<anchors.Length&&i<attachments.Length;i++)
            {
                var rope=ropes[i];if(rope==null)continue;
                Vector3 bottom=platform.TransformPoint(attachments[i]);
                Vector3 delta=anchors[i]-bottom;
                var rotation=Quaternion.Euler(0,0,Mathf.Atan2(-delta.x,delta.y)*Mathf.Rad2Deg);
                var size=new Vector2(.13f,delta.magnitude);
                // Do not dirty a saved scene continuously in ExecuteAlways mode.
                if(rope.transform.position!=bottom)rope.transform.position=bottom;
                if(Quaternion.Angle(rope.transform.rotation,rotation)>.001f)rope.transform.rotation=rotation;
                if(rope.transform.localScale!=Vector3.one)rope.transform.localScale=Vector3.one;
                if(rope.drawMode!=SpriteDrawMode.Tiled)rope.drawMode=SpriteDrawMode.Tiled;
                if(rope.size!=size)rope.size=size;
            }
        }
    }
}
