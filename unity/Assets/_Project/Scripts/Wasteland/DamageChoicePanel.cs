using UnityEngine;
using UnityEngine.UI;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class DamageChoicePanel : MonoBehaviour
    {
        public const int Cost = 2;
        [SerializeField] private Button repair = null;
        [SerializeField] private Button dismantle = null;
        private GridEntity site;

        private void OnEnable()
        {
            repair.onClick.AddListener(Repair);
            dismantle.onClick.AddListener(Dismantle);
        }

        private void OnDisable()
        {
            repair.onClick.RemoveListener(Repair);
            dismantle.onClick.RemoveListener(Dismantle);
        }

        internal void Open(GridEntity target, Camera worldCamera)
        {
            site = target;
            transform.position = worldCamera.WorldToScreenPoint(site.transform.position + Vector3.up * 1.04f);
            gameObject.SetActive(true);
        }

        internal void Close() => gameObject.SetActive(false);

        private void Repair()
        {
            bool repaired = site.Repair(Cost);
            HitstopManager.Instance.AddText(site.transform.position, repaired ? "修复完成" : "废铁不足",
                repaired ? WireLink.ValidColor : WireLink.InvalidColor);
            if (repaired) Close();
        }

        private void Dismantle()
        {
            HitstopManager.Instance.AddText(site.transform.position, "已拆解", WireLink.ValidColor);
            site.Dismantle();
            Close();
        }
    }
}
