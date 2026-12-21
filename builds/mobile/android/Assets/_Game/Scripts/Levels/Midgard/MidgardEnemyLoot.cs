using NordicPlatformer.Enemies;
using NordicPlatformer.Items;
using UnityEngine;
namespace NordicPlatformer.World.Midgard
{
    public sealed class MidgardEnemyLoot : MonoBehaviour
    {
        public GameObject coinPrefab, potionPrefab;
        private EnemyHealth health;
        private void Awake() { health = GetComponent<EnemyHealth>(); health.Died += Drop; }
        private void OnDestroy() { if (health != null) health.Died -= Drop; }
        private void Drop()
        {
            if (coinPrefab != null) Instantiate(coinPrefab, transform.position + Vector3.up * .6f, Quaternion.identity);
            if (potionPrefab != null && Random.value < .25f) { var potion = Instantiate(potionPrefab, transform.position + Vector3.right * .7f, Quaternion.identity); potion.SetActive(true); }
        }
    }
}
