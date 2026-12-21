using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    internal sealed class LevelCompletionEffectGraphic : Graphic
    {
        internal LevelCompletionEffects owner;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if (owner != null) owner.Populate(mesh, rectTransform);
            else mesh.Clear();
        }
    }
}
