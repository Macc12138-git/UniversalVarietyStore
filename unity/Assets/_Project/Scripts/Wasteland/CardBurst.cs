using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class CardBurst : MonoBehaviour
    {
        [SerializeField] private Transform[] shards = null;
        [SerializeField] private GameObject visual = null;
        [SerializeField] private GameObject shadow = null;
        private const float Lifetime = .3f;
        private float elapsed;

        public void Burst()
        {
            visual.SetActive(false);
            shadow.SetActive(false);
            GetComponent<BoxCollider2D>().enabled = false;
            foreach (var shard in shards) shard.gameObject.SetActive(true);
            ProceduralSfx.Play(Sfx.Impact);
            enabled = true;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Lifetime);
            for (int i = 0; i < shards.Length; i++)
            {
                float angle = 2 * Mathf.PI * i / shards.Length;
                var shard = shards[i];
                shard.localPosition = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * t +
                    Vector3.up * (2 * t * (1 - t));
                shard.localRotation = Quaternion.Euler(0, 0, i * 47 + t * 240);
                shard.localScale = Vector3.one * (1 - t);
            }
            if (t >= 1) Destroy(gameObject);
        }
    }
}
