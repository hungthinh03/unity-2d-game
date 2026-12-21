using UnityEngine;
using UnityEngine.EventSystems;

namespace NordicPlatformer.UI
{
    public sealed class WorldMapNode : MonoBehaviour, ISelectHandler
    {
        public WorldMapUI menu;
        public int stage;
        public void OnSelect(BaseEventData data) { if(menu!=null) menu.SelectStage(stage); }
    }
}
