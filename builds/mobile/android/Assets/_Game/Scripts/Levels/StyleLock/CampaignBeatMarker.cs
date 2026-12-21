using UnityEngine;

namespace NordicPlatformer.Levels.StyleLock
{
    /// <summary>Source-plan metadata kept on each authored route beat.</summary>
    public sealed class CampaignBeatMarker : MonoBehaviour
    {
        public string beatId, title;
        public float xStart, xEnd, yStart, yEnd;
        [TextArea] public string geometry, action, encounter, clue, failure, mechanism;
    }
}
