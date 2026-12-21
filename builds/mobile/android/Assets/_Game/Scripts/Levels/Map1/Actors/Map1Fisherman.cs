using NordicPlatformer.Input;
using NordicPlatformer.Player;
using NordicPlatformer.World.Midgard;
using UnityEngine;
using UnityEngine.UI;
namespace NordicPlatformer.World.Map1
{
    public sealed class Map1Fisherman : MonoBehaviour
    {
        public PlayerMovement player;public MidgardRun run;public SpriteRenderer visual;public Sprite potionSprite,shieldSprite;public Font font;public bool shield;
        public float radius=2.5f; public bool HasGivenGift {get;private set;}public PhysicalGift LastGift {get;private set;}
        bool held;GameObject dialogue;float dialogueUntil;
        void Awake()
        {
            dialogue=new GameObject("FishermanDialogue",typeof(RectTransform),typeof(Canvas),typeof(Image));dialogue.transform.SetParent(transform,false);dialogue.transform.localPosition=new Vector3(0,3.1f);dialogue.transform.localScale=Vector3.one*.01f;
            dialogue.GetComponent<RectTransform>().sizeDelta=new Vector2(430,125);var canvas=dialogue.GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=Camera.main;canvas.sortingLayerName="Effects";canvas.sortingOrder=30;dialogue.GetComponent<Image>().color=new Color(.12f,.08f,.045f,.94f);dialogue.GetComponent<Image>().raycastTarget=false;
            var label=new GameObject("DialogueText",typeof(RectTransform),typeof(Text));label.transform.SetParent(dialogue.transform,false);var rect=label.GetComponent<RectTransform>();rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(15,8);rect.offsetMax=new Vector2(-15,-8);var text=label.GetComponent<Text>();text.font=font;text.fontSize=30;text.alignment=TextAnchor.MiddleCenter;text.color=new Color(1,.94f,.78f);text.raycastTarget=false;text.text=shield?"Ngư dân\nMang khiên vượt hang tối nhé!":"Ngư dân\nBình thuốc cho chặng đường dài!";dialogue.SetActive(false);
        }
        void Update()
        {
            if(player==null||Time.timeScale<=0)return;var input=player.GetComponent<PlayerInputReader>();bool close=Vector2.Distance(player.transform.position,transform.position)<radius;
            dialogue.SetActive(Time.time<dialogueUntil);
            if(visual!=null&&close)visual.flipX=player.transform.position.x<transform.position.x;
            if(input.GameplayEnabled&&close&&input.InteractHeld&&!held)TryInteract();held=input.InteractHeld;
        }
        public bool TryInteract()
        {
            if(HasGivenGift||player==null||!player.enabled||Time.timeScale<=0||!player.GetComponent<PlayerInputReader>().GameplayEnabled||Vector2.Distance(player.transform.position,transform.position)>radius)return false;
            HasGivenGift=true;dialogueUntil=Time.time+4;dialogue.SetActive(true);run?.Notify(shield?"Ngư dân: Mang chiếc khiên này vượt qua hang tối nhé!":"Ngư dân: Một bình thuốc cho chặng đường dài. Chúc may mắn!");
            var go=new GameObject(shield?"ThrownShield":"ThrownPotion");go.transform.position=transform.position+Vector3.up*1.5f;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=shield?shieldSprite:potionSprite;SpritePlacement2D.Height(sr,.65f);sr.sortingLayerName="Items";sr.sortingOrder=5;
            var body=go.AddComponent<Rigidbody2D>();body.gravityScale=1;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            go.layer=LayerMask.NameToLayer("Default");var col=go.AddComponent<CircleCollider2D>();col.radius=.25f/Mathf.Max(.001f,go.transform.localScale.x);col.offset=new Vector2(0,.3f/Mathf.Max(.001f,go.transform.localScale.y));
            LastGift=go.AddComponent<PhysicalGift>();LastGift.shield=shield;LastGift.player=player;LastGift.visual=sr;
            float dx=player.transform.position.x-transform.position.x;body.linearVelocity=new Vector2(Mathf.Clamp(dx*1.4f,-3,3),4.3f);body.angularVelocity=80;
            return true;
        }
    }
}
