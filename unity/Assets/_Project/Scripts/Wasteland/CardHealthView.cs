using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class CardHealthView : MonoBehaviour
    {
        [SerializeField] private Transform bar = null;
        [SerializeField] private Transform fill = null;
        [SerializeField] private SpriteRenderer face = null;
        private Color normal;
        private float flash;

        private void Awake() => normal = face.color;

        public void Show(int hp, int max, bool fighting = false)
        {
            bool visible = hp < max || fighting;
            if (bar.gameObject.activeSelf != visible) bar.gameObject.SetActive(visible);
            if (visible) fill.localScale = new Vector3((float)hp / max, 1, 1);
        }

        public void Flash()
        {
            flash = .14f;
            enabled = true;
        }

        public void SetRuined(bool ruined)
        {
            face.color = ruined ? new Color32(123, 76, 76, 255) : normal;
            enabled = false;
        }

        private void Update()
        {
            flash = Mathf.Max(0, flash - Time.deltaTime);
            face.color = Color.Lerp(normal, new Color32(255, 59, 55, 255), flash / .14f);
            enabled = flash > 0;
        }
    }
}
