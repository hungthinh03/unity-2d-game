using System.Collections;
using UnityEngine;

namespace NordicPlatformer.Enemies
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class EnemyHealth : MonoBehaviour
    {
        [SerializeField] private int maximumHealth = 2;
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private float defeatDelay = .18f;
        [SerializeField] private bool fadeOnDefeat = true;
        private int currentHealth;
        private bool defeated;
        public int Current => currentHealth;
        public bool IsDefeated => defeated;
        public event System.Action Died;
        private Color restColor;
        private void Awake() { currentHealth = Mathf.Max(1, maximumHealth); restColor = visual != null ? visual.color : Color.white; }

        public void TakeDamage(int amount)
        {
            if (defeated || amount <= 0) return;
            currentHealth = Mathf.Max(0, currentHealth - amount);
            StopAllCoroutines();
            if (currentHealth > 0)
            {
                if (visual != null) StartCoroutine(Flash());
                return;
            }
            defeated = true;
            Died?.Invoke();
            var collider = GetComponent<Collider2D>(); if (collider != null) collider.enabled = false;
            var body = GetComponent<Rigidbody2D>(); if (body != null) { body.linearVelocity = Vector2.zero; body.simulated = false; }
            var patrol = GetComponent<PatrolEnemy>(); if (patrol != null) patrol.enabled = false;
            if (visual != null) visual.color = fadeOnDefeat ? new Color(.8f, .8f, .8f, .35f) : restColor;
            Destroy(gameObject, defeatDelay);
        }

        private IEnumerator Flash()
        {
            visual.color = new Color(1, .45f, .4f, restColor.a);
            yield return new WaitForSeconds(.08f);
            if (visual != null && !defeated) visual.color = restColor;
        }
    }
}
