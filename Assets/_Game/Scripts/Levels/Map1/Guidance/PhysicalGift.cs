using NordicPlatformer.Player;
using NordicPlatformer.Input;
using NordicPlatformer.Combat;
using UnityEngine;
namespace NordicPlatformer.World.Map1
{
    public sealed class PhysicalGift : MonoBehaviour
    {
        public bool shield;public PlayerMovement player;public SpriteRenderer visual;
        public bool Landed {get;private set;}public bool Collected {get;private set;}
        Rigidbody2D body;
        void Start(){body=GetComponent<Rigidbody2D>();if(player!=null)foreach(var col in player.GetComponentsInChildren<Collider2D>())Physics2D.IgnoreCollision(GetComponent<Collider2D>(),col);}
        void OnCollisionEnter2D(Collision2D collision)
        {
            for(int i=0;i<collision.contactCount;i++)if(collision.GetContact(i).normal.y>.5f&&collision.collider.gameObject.layer==LayerMask.NameToLayer("Ground"))
            {Landed=true;body.linearVelocity=Vector2.zero;body.angularVelocity=0;body.rotation=0;body.constraints=RigidbodyConstraints2D.FreezeRotation;}
        }
        void Update(){if(Landed&&player!=null&&Vector2.Distance(transform.position,player.transform.position)<1.2f)TryCollect();}
        public bool TryCollect()
        {
            if(!Landed||Collected||Time.timeScale<=0||player==null||!player.enabled||!player.GetComponent<PlayerInputReader>().GameplayEnabled||Vector2.Distance(transform.position,player.transform.position)>1.2f)return false;
            var health=player.GetComponent<Health>();if(health==null||health.Current<=0)return false;
            if(shield)health.GiveShield();else {if(health.Current>=health.Maximum)return false;health.Heal(1);}
            Collected=true;player.GetComponent<PlayerVisualJuice>()?.ShowGift();gameObject.SetActive(false);return true;
        }
        public void ResetGift(Vector3 worldPosition)
        {
            transform.SetPositionAndRotation(worldPosition, Quaternion.identity);
            Collected = false;
            Landed = true;
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (body != null) { body.linearVelocity = Vector2.zero; body.angularVelocity = 0; body.rotation = 0; body.constraints = RigidbodyConstraints2D.FreezeRotation; }
            gameObject.SetActive(true);
        }
    }
}
