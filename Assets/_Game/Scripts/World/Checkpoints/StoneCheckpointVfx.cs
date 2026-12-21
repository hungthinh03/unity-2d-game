using UnityEngine;

namespace NordicPlatformer.World.Checkpoints
{
    [DisallowMultipleComponent]
    public sealed class StoneCheckpointVfx : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer dormant, awakened, runeCircle;
        [SerializeField] private SpriteRenderer lightColumn;
        [SerializeField, Range(.1f, 2f)] private float effectScale = 1;
        [SerializeField] private Transform[] fragments = new Transform[0];
        [SerializeField] private Vector3[] floatingPositions = new Vector3[0];
        [SerializeField, Min(.8f)] private float revealDuration = 1.4f;
        private Vector3 stoneRest;
        private Vector3[] fragmentRest, fragmentScale;
        private Quaternion[] fragmentRotation;
        private MaterialPropertyBlock properties;
        private MaterialPropertyBlock columnProperties;
        private static readonly int Open = Shader.PropertyToID("_Open");
        private static readonly int Reveal = Shader.PropertyToID("_Reveal");
        private static readonly int EffectTime = Shader.PropertyToID("_EffectTime");

        public bool Activated { get; private set; }
        public float Elapsed { get; private set; }
        public float Duration => revealDuration;
        public int FragmentCount => fragments.Length;
        public SpriteRenderer Dormant => dormant;
        public SpriteRenderer Awakened => awakened;
        public SpriteRenderer RuneCircle => runeCircle;
        public SpriteRenderer LightColumn => lightColumn;
        public bool Ready => dormant != null && awakened != null && runeCircle != null && fragments.Length == floatingPositions.Length;
        public Transform Fragment(int index) => fragments[index];

        private void Awake()
        {
            if (!Ready) return;
            properties = new MaterialPropertyBlock();
            columnProperties = new MaterialPropertyBlock();
            stoneRest = dormant.transform.localPosition;
            dormant.enabled = true; dormant.color = Color.white;
            awakened.gameObject.SetActive(false); runeCircle.gameObject.SetActive(false);
            if (lightColumn != null) lightColumn.gameObject.SetActive(false);
            fragmentRest = new Vector3[fragments.Length]; fragmentScale = new Vector3[fragments.Length];
            fragmentRotation = new Quaternion[fragments.Length];
            for (int i = 0; i < fragments.Length; i++)
            {
                fragmentRest[i] = fragments[i].localPosition;
                fragmentScale[i] = fragments[i].localScale;
                fragmentRotation[i] = fragments[i].localRotation;
            }
        }

        public void Begin()
        {
            if (Activated || !Ready) return;
            Activated = true; Elapsed = 0;
            awakened.gameObject.SetActive(true);
            Render();
        }

        private void Update()
        {
            if (!Activated) return;
            Elapsed += Time.deltaTime; // Pause freezes this world effect together with gameplay.
            Render();
        }

        private void Render()
        {
            float progress = Elapsed / revealDuration;
            float crack = Mathf.SmoothStep(0, 1, Mathf.Clamp01((progress - .08f) / .5f));
            float shake = effectScale * .025f * Mathf.Sin(Elapsed * 65) * (1 - Mathf.Clamp01(progress / .3f));
            var offset = Vector3.right * shake;
            dormant.transform.localPosition = awakened.transform.localPosition = stoneRest + offset;
            if (properties == null) properties = new MaterialPropertyBlock();
            awakened.GetPropertyBlock(properties); properties.SetFloat(Open, crack); awakened.SetPropertyBlock(properties);
            dormant.enabled = crack < 1;

            float ring = Mathf.SmoothStep(0, 1, Mathf.Clamp01((progress - .35f) / .65f));
            runeCircle.gameObject.SetActive(ring > 0);
            runeCircle.color = new Color(1, 1, 1, ring * (.70f + .06f * Mathf.Sin(Elapsed * 2)));
            runeCircle.transform.localScale = Vector3.one * Mathf.Lerp(.55f, 1, ring);
            runeCircle.transform.localRotation = Quaternion.Euler(0, 0, -Elapsed * 12);

            if (lightColumn != null)
            {
                float column = Mathf.SmoothStep(0, 1, Mathf.Clamp01((progress - .45f) / .65f));
                lightColumn.gameObject.SetActive(column > 0);
                lightColumn.GetPropertyBlock(columnProperties);
                columnProperties.SetFloat(Reveal, column);
                columnProperties.SetFloat(EffectTime, Elapsed);
                lightColumn.SetPropertyBlock(columnProperties);
            }

            float lift = Mathf.SmoothStep(0, 1, Mathf.Clamp01((progress - .18f) / .7f));
            for (int i = 0; i < fragments.Length; i++)
            {
                float phase = i * 1.73f;
                var drift = new Vector3(.045f * Mathf.Sin(Elapsed * .8f + phase), .09f * Mathf.Sin(Elapsed * 1.8f + phase), 0);
                fragments[i].localPosition = Vector3.Lerp(fragmentRest[i], floatingPositions[i], lift) + drift * lift * effectScale;
                fragments[i].localRotation = fragmentRotation[i] * Quaternion.Euler(0, 0, lift * 14 * Mathf.Sin(Elapsed + phase));
                fragments[i].localScale = fragmentScale[i];
            }
        }
    }
}
