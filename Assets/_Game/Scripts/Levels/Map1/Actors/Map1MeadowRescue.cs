using NordicPlatformer.Core;
using NordicPlatformer.Enemies;
using NordicPlatformer.Input;
using NordicPlatformer.Player;
using NordicPlatformer.UI;
using NordicPlatformer.World.Checkpoints;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.World.Map1
{
    public sealed class Map1MeadowRescue : MonoBehaviour
    {
        public RespawnController hero;
        public Map1Enemy pursuer;
        public SpriteRenderer[] sheep;
        public GameObject coinPrefab;

        public SpriteRenderer goldSheep, crab;
        public Sprite[] crabEmerge, crabAttack;
        public Sprite heart;

        enum Beat { Chase, CrabJump, MushroomJump, GoldTouch, Fountain }
        Beat beat;
        PlayerMovement movement;
        PlayerInputReader input;
        Collider2D feet, cap, shell;
        Rigidbody2D enemyBody;
        Vector3 capScale;
        Vector3[] grazing;
        Quaternion[] grazingRotation;
        bool[] originalFacing;
        SpriteRenderer[] reactions;
        readonly SpriteRenderer[] glints = new SpriteRenderer[3];
        Sprite star;
        Texture2D starTexture;
        RectTransform top, bottom;
        float elapsed, beatAt;
        bool running, finished, reduced;
        public bool IsPlaying => running;

        float Floor(float x)
        {
            var hit = Physics2D.Raycast(new Vector2(x, transform.position.y + 5), Vector2.down, 14, movement.GroundMask);
            return hit.collider ? hit.point.y : transform.position.y;
        }

        void Start()
        {
            if (!goldSheep || !crab || sheep.Length != 4) { enabled = false; return; }
            shell = crab.GetComponent<Collider2D>();
            movement = hero.GetComponent<PlayerMovement>();
            input = hero.Session.Input;
            feet = hero.GetComponent<CapsuleCollider2D>();
            cap = pursuer.GetComponent<Collider2D>();
            enemyBody = pursuer.GetComponent<Rigidbody2D>();
            capScale = pursuer.visual.transform.localScale;
            grazing = new Vector3[sheep.Length];
            grazingRotation = new Quaternion[sheep.Length];
            originalFacing = new bool[sheep.Length];
            for (int i = 0; i < sheep.Length; i++)
            {
                grazing[i] = sheep[i].transform.position;
                grazingRotation[i] = sheep[i].transform.rotation;
                originalFacing[i] = sheep[i].flipX;
            }
            reactions = new SpriteRenderer[sheep.Length];
            for (int i = 0; i < reactions.Length; i++)
            {
                reactions[i] = Symbol("Relief", sheep[i], heart);
                reactions[i].enabled = false;
            }
            CreateGlints();
            reduced = PlayerPrefs.GetInt(WorldMapUI.MotionKey, 0) == 1;
        }

        SpriteRenderer Symbol(string label, SpriteRenderer owner, Sprite sprite)
        {
            var visual = new GameObject(label).AddComponent<SpriteRenderer>();
            visual.transform.SetParent(owner.transform, true);
            visual.sortingLayerID = owner.sortingLayerID;
            visual.sortingOrder = owner.sortingOrder + 2;
            visual.sprite = sprite;
            return visual;
        }

        void CreateGlints()
        {
            const int size = 32;
            starTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            starTexture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs((2*x+1f)/size-1), dy = Mathf.Abs((2*y+1f)/size-1);
                    float radius = Mathf.Sqrt(dx) + Mathf.Sqrt(dy);
                    pixels[y*size+x] = new Color(1, .97f, .73f, Mathf.Clamp01((1-radius)*9));
                }
            starTexture.SetPixels32(pixels);
            starTexture.Apply(false, true);
            star = Sprite.Create(starTexture, new Rect(0,0,size,size), new Vector2(.5f,.5f), size);
            for (int i = 0; i < glints.Length; i++) glints[i] = Symbol("Gold glint", goldSheep, star);
        }

        void LateUpdate()
        {
            if (!goldSheep || !star) return;
            Bounds wool = goldSheep.bounds;
            for (int i = 0; i < glints.Length; i++)
            {
                float pulse = reduced ? .55f : Mathf.Pow(.5f + .5f*Mathf.Sin(Time.time*4.6f + 2.1f*i), 2);
                var t = glints[i].transform;
                t.position = wool.center + new Vector3((i-1)*wool.size.x*.33f, wool.size.y*(i==1 ? .4f : .14f));
                t.localScale = Vector3.one * ((.07f + .23f*pulse) / Mathf.Abs(goldSheep.transform.lossyScale.x));
            }
        }

        void Update()
        {
            if (finished || !hero || !movement || hero.Session.State != SessionState.Playing) return;
            if (!running)
            {
                float distance = movement.Body.position.x - transform.position.x;
                if (distance < 0 || distance > 7.5f || !movement.Grounded || !input.GameplayEnabled ||
                    Mathf.Abs(feet.bounds.min.y - transform.position.y) > 2) return;
                running = true;
                input.SetGameplayEnabled(false);
                hero.Session.Changed += SessionChanged;
                hero.Respawned += Interrupted;
                CreateBars();
            }
            elapsed += Time.deltaTime;
            Actors();
            Flock();
            if (beat == Beat.Chase && elapsed >= 4.35f)
            {
                float gap = shell.bounds.center.x - movement.Body.position.x;
                input.SetCinematicMove(gap > 4 ? 1 : 0);
                if (gap <= 4.6f && movement.Grounded)
                {
                    input.SetCinematicMove(0);
                    JumpTo(shell.bounds.center.x, shell.bounds.max.y, 2.15f);
                    Next(Beat.CrabJump);
                }
            }
            else if (beat == Beat.CrabJump && LandedOn(shell))
            {
                crab.gameObject.SetActive(false);
                hero.GetComponent<PlayerVisualJuice>()?.Burst(true);
                JumpTo(cap.bounds.center.x, cap.bounds.max.y, 3.9f);
                Next(Beat.MushroomJump);
            }
            else if (beat == Beat.MushroomJump && LandedOn(cap))
            {
                pursuer.gameObject.SetActive(false);
                hero.GetComponent<PlayerVisualJuice>()?.Burst(true);
                JumpTo(goldSheep.bounds.center.x, goldSheep.bounds.min.y, 1.45f);
                Next(Beat.GoldTouch);
            }
            else if (beat == Beat.GoldTouch)
            {
                Bounds body = feet.bounds, wool = goldSheep.bounds;
                bool touching = body.min.x <= wool.max.x && body.max.x >= wool.min.x &&
                                body.min.y <= wool.max.y && body.max.y >= wool.min.y;
                if (touching)
                {
                    input.SetCinematicMove(0);
                    Next(Beat.Fountain);
                    SprayReward();
                }
                else if (movement.Grounded) input.SetCinematicMove(Mathf.Sign(wool.center.x-body.center.x));
            }
            DirectCamera();
            if (beat == Beat.Fountain && elapsed-beatAt > 1.65f) End(true);
            else if (elapsed > 14 && beat != Beat.Fountain) End(false);
        }

        void Next(Beat next) { beat = next; beatAt = elapsed; }

        void Actors()
        {
            float origin = transform.position.x;
            if (elapsed >= .75f && (beat == Beat.Chase || beat == Beat.CrabJump))
            {
                if (!crab.gameObject.activeSelf) crab.gameObject.SetActive(true);
                float x = origin + 4 + 4.2f*Ease(1.6f,4.2f,elapsed);
                crab.transform.position = new Vector3(x, Floor(x), transform.position.z);
                var frames = elapsed < 1.55f ? crabEmerge : crabAttack;
                crab.sprite = frames[Mathf.FloorToInt((elapsed-.75f)*7.5f) % frames.Length];
            }
            if (elapsed >= 1.1f && (beat == Beat.Chase || beat == Beat.CrabJump || beat == Beat.MushroomJump))
            {
                if (!pursuer.gameObject.activeSelf) pursuer.gameObject.SetActive(true);
                float x = origin + 7.1f + 4.9f*Ease(2,4.35f,elapsed);
                enemyBody.position = new Vector2(x, Floor(x)+cap.bounds.extents.y);
                pursuer.visual.transform.localScale = Vector3.Scale(capScale,new Vector3(1, Mathf.Lerp(.1f,1,Ease(1.1f,1.75f,elapsed)),1));
                pursuer.visual.sprite = pursuer.walk[Mathf.FloorToInt(elapsed*8)%pursuer.walk.Length];
                pursuer.visual.flipX = false;
            }
        }

        void Flock()
        {
            for (int i=0; i<sheep.Length; i++)
            {
                var animal = sheep[i];
                float t = elapsed - i*.12f;
                float sprint = Ease(2.4f, 5.8f, t);
                float x = grazing[i].x + (5.2f + i*.18f)*sprint;
                float hop = .27f*Mathf.Sin(Mathf.PI*Ease(1.5f,1.98f,t)) +
                    .22f*Mathf.Abs(Mathf.Sin(sprint*Mathf.PI*(5+i%2)));
                float relief = beat == Beat.Fountain ? Ease(.08f+i*.09f,.8f+i*.09f,elapsed-beatAt) : 0;
                hop += .23f*Mathf.Sin(Mathf.PI*relief);
                animal.transform.position = new Vector3(x,Floor(x)+hop,grazing[i].z);
                animal.flipX = t < 1.4f ? originalFacing[i] : t < 2.4f || sprint >= 1;
                float tilt = -11*Mathf.Sin(Mathf.PI*Ease(1.4f,2.38f,t)) + 5*Mathf.Sin(sprint*12*Mathf.PI);
                animal.transform.rotation = grazingRotation[i] * Quaternion.Euler(0,0,tilt);
                var reaction = reactions[i];
                reaction.enabled = relief > .01f && elapsed-beatAt < 1.37f+i*.06f;
                if (reaction.enabled)
                {
                    reaction.transform.position = new Vector3(x,animal.bounds.max.y+.16f+.19f*relief,grazing[i].z);
                    reaction.transform.localScale = Vector3.one * (.28f / (heart.bounds.size.y*Mathf.Abs(animal.transform.lossyScale.y)));
                }
            }
        }

        bool LandedOn(Collider2D head)
        {
            Bounds a = feet.bounds, b = head.bounds;
            return movement.Body.linearVelocity.y < 0 && a.min.y <= b.max.y+.11f && a.max.y > b.center.y &&
                Mathf.Abs(a.center.x-b.center.x) <= a.extents.x+b.extents.x;
        }

        void JumpTo(float x, float surfaceY, float height)
        {
            float g = Mathf.Abs(Physics2D.gravity.y * movement.Body.gravityScale);
            float lift = Mathf.Sqrt(2*g*height);
            float dy = surfaceY-feet.bounds.min.y;
            float flight = (lift+Mathf.Sqrt(Mathf.Max(.1f,lift*lift-2*g*dy)))/g;
            movement.Launch(new Vector2((x-movement.Body.position.x)/flight,lift),flight+.06f);
        }

        void SprayReward()
        {
            Vector3 origin = goldSheep.bounds.center;
            for (int i=0; i<20; i++)
            {
                var coin = Instantiate(coinPrefab,origin,Quaternion.identity);
                coin.transform.SetParent(transform,true);
                float fraction = (i/2)/9f;
                float vx = (i%2 == 0 ? -1 : 1)*Mathf.Lerp(1.4f,7.4f,fraction);
                float vy = 7.4f + (i/2%3)*.9f - fraction;
                Map1BreakableProp.LaunchCoin(coin,new Vector2(vx,vy),movement.GroundMask,.35f);
            }
        }

        void DirectCamera()
        {
            float weight = Ease(0,1,elapsed);
            if (beat == Beat.Fountain) weight *= 1-Ease(.8f,1.62f,elapsed-beatAt);
            var follow = hero.FollowCamera;
            float size = Mathf.Max(4.6f, 8.5f/Mathf.Max(.5f,follow.GetComponent<Camera>().aspect));
            float focusX = Mathf.Lerp(transform.position.x+9, goldSheep.bounds.center.x+1.1f, Ease(3.4f,8,elapsed));
            float cameraY = Floor(focusX)+1.7f;
            cameraY = Mathf.Max(cameraY, feet.bounds.center.y-1.45f);
            follow.FrameEncounter(new Vector2(focusX,cameraY),reduced ? follow.OrthographicSize : size,weight);
            SetBars(.12f*weight);
        }

        static float Ease(float start, float end, float t) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, t));

        void CreateBars()
        {
            var canvas = new GameObject("Meadow letterbox", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            RectTransform Bar(string name)
            {
                var bar = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                bar.transform.SetParent(canvas.transform, false);
                bar.color = Color.black;
                bar.raycastTarget = false;
                return bar.rectTransform;
            }
            top = Bar("Top"); bottom = Bar("Bottom");
            SetBars(0);
        }

        void SetBars(float height)
        {
            top.anchorMin = new Vector2(0, 1-height); top.anchorMax = Vector2.one;
            bottom.anchorMin = Vector2.zero; bottom.anchorMax = new Vector2(1,height);
            top.offsetMin = top.offsetMax = bottom.offsetMin = bottom.offsetMax = Vector2.zero;
        }

        void SessionChanged()
        {
            bool playing = hero.Session.State == SessionState.Playing;
            if (top) top.parent.gameObject.SetActive(playing);
            if (playing && input.GameplayEnabled) input.SetGameplayEnabled(false);
        }

        void Interrupted() => End(false);

        void End(bool success)
        {
            finished = success || beat == Beat.Fountain;
            running = false;
            if (hero)
            {
                hero.Respawned -= Interrupted;
                hero.Session.Changed -= SessionChanged;
                hero.FollowCamera.FrameEncounter(Vector2.zero, hero.FollowCamera.OrthographicSize, 0);
                input.SetCinematicMove(0);
                if (movement.enabled && hero.Session.State == SessionState.Playing) input.SetGameplayEnabled(true);
            }
            if (top) Destroy(top.parent.gameObject);
            if (crab) crab.gameObject.SetActive(false);
            if (pursuer) pursuer.gameObject.SetActive(false);
            for (int i=0; i<sheep.Length; i++)
            {
                if (reactions[i]) reactions[i].enabled = false;
                if (!finished && sheep[i])
                {
                    sheep[i].transform.SetPositionAndRotation(grazing[i],grazingRotation[i]);
                    sheep[i].flipX = originalFacing[i];
                }
            }
            elapsed = beatAt = 0;
            beat = Beat.Chase;
        }

        void OnDisable() { if (running) End(false); }
        void OnDestroy()
        {
            if (star) Destroy(star);
            if (starTexture) Destroy(starTexture);
        }
    }
}
