using NordicPlatformer.Player;
using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    public sealed class Map1CaveBackdrop : MonoBehaviour
    {
        public PlayerMovement player; public SpriteRenderer visual;
        void LateUpdate()
        {
            if(player==null||visual==null)return;
            float x=player.transform.position.x;
            float blend=Mathf.SmoothStep(0,1,(x-40)/7)*Mathf.SmoothStep(0,1,(87-x)/7);
            visual.color=new Color(1,1,1,blend);
        }
    }
}
