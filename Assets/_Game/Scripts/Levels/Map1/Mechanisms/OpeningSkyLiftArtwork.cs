using UnityEngine;

namespace NordicPlatformer.World.Map1
{
    /// <summary>Rope length, sheave rotation and counterweight are derived from the actual platform.</summary>
    [ExecuteAlways, DefaultExecutionOrder(170)]
    public sealed class OpeningSkyLiftArtwork : MonoBehaviour
    {
        public Transform platform, leftWheel, rightWheel, counterweight, controlLever;
        public SpriteRenderer leftRope, rightRope, weightRope;
        public SpriteRenderer[] gearPosts;
        public float upperY = 6.5f, axleY = 13f, halfWidth = 1.55f, ropeWidth = .12f;
        public float platformAttachmentHeight = .75f;
        public Vector2 counterweightAtTop = new Vector2(30.3f, 2.2f);
        public float wheelRadius = .65f;
        public float gearDriveRadius = .36f;
        public float smallGearRatio = -1.5f;

        static readonly int GearAngleId = Shader.PropertyToID("_GearAngle");
        static readonly int SmallGearAngleId = Shader.PropertyToID("_SmallGearAngle");
        MaterialPropertyBlock gearBlock;

        public void Refresh()
        {
            if (platform == null) return;
            float drop = upperY - platform.position.y;
            float angle = drop / Mathf.Max(.1f, wheelRadius) * Mathf.Rad2Deg;
            if (leftWheel != null) leftWheel.localRotation = Quaternion.Euler(0, 0, angle);
            if (rightWheel != null) rightWheel.localRotation = Quaternion.Euler(0, 0, angle);
            if (gearPosts != null && gearPosts.Length > 0)
            {
                gearBlock ??= new MaterialPropertyBlock();
                float bigGearAngle = drop / Mathf.Max(.05f, gearDriveRadius);
                float smallGearAngle = bigGearAngle * smallGearRatio;
                for (int i = 0; i < gearPosts.Length; i++)
                {
                    var post = gearPosts[i];
                    if (post == null) continue;
                    post.GetPropertyBlock(gearBlock);
                    gearBlock.SetFloat(GearAngleId, bigGearAngle);
                    gearBlock.SetFloat(SmallGearAngleId, smallGearAngle);
                    post.SetPropertyBlock(gearBlock);
                }
            }
            if (counterweight != null)
                counterweight.position = new Vector3(counterweightAtTop.x, counterweightAtTop.y + drop, 0);
            if (controlLever != null) controlLever.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(25, -25, Mathf.Clamp01(drop / .5f)));
            Rope(leftRope, platform.position.x - halfWidth, platform.position.y + platformAttachmentHeight, axleY);
            Rope(rightRope, platform.position.x + halfWidth, platform.position.y + platformAttachmentHeight, axleY);
            Rope(weightRope, counterweightAtTop.x, counterweightAtTop.y + drop + .65f, axleY);
        }
        private void Rope(SpriteRenderer sr, float x, float bottom, float top)
        {
            if (sr == null || sr.sprite == null) return;
            float length = Mathf.Max(.03f, top - bottom);
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = new Vector2(sr.sprite.bounds.size.x, length);
            sr.transform.localScale = new Vector3(ropeWidth / sr.sprite.bounds.size.x, 1, 1);
            float pivotX = sr.sprite.pivot.x / sr.sprite.rect.width;
            float pivotY = sr.sprite.pivot.y / sr.sprite.rect.height;
            sr.transform.position = new Vector3(x + (pivotX - .5f) * ropeWidth, bottom + pivotY * length, 0);
        }
        private void LateUpdate() => Refresh();
    }
}
