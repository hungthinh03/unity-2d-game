using UnityEngine;

namespace NordicPlatformer.Core
{
    [CreateAssetMenu(menuName = "Woody/Chủ đề", fileName = "Theme")]
    public sealed class ThemeData : ScriptableObject
    {
        public string key;
        public Material mainMenuArtwork;
        public Texture2D uiTrimmings;
        [Tooltip("Để trống để sử dụng phong cảnh gốc của màn chơi.")]
        public Sprite sky;
        public Sprite mountains;
        public Sprite village;
        public Material snowGround;
        public bool coverPlatforms;
        public Sprite decoratedTree;
        public Sprite hat;
        [System.Serializable]
        public struct HatAnchor
        {
            public Sprite frame;
            public Vector2 crown;
            public bool facesLeft;
        }

        [Tooltip("Tâm vành mũ tính từ góc dưới trái của ảnh, theo tỉ lệ 0–1.")]
        public Vector2 brim = new Vector2(.35f, .21f);
        public float hatWidth = .94f;
        public HatAnchor[] hatAnchors = System.Array.Empty<HatAnchor>();
        public Color skyColor = Color.white;
        public Color lightColor = Color.white;
        public Material particleMaterial;
        public Color particleColor = Color.white;
        public AudioClip music;
    }
}
