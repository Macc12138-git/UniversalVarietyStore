using System;
using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class WastelandTimeController : MonoBehaviour
    {
        public enum Mode { Normal, DeploySlowMo, Hitstop, Paused }

        [SerializeField] private Camera worldCamera = null;
        [SerializeField] private HitstopManager effects = null;
        [SerializeField] private GameObject focusMask = null;
        [SerializeField] private WastelandResourceBank bank = null;
        [SerializeField] private GridEntity warehouse = null;
        [SerializeField] private float slowScale = .25f;

        private bool deploying;
        private float stopUntil;
        private float previousScale;
        private float aspect;

        public bool Paused { get; private set; }
        public Mode Current { get; private set; }
        public event Action ModeChanged;

        private void OnEnable()
        {
            previousScale = Time.timeScale;
            bank.ScrapReceived += ShowDeposit;
            ApplyScale();
        }

        private void OnDisable()
        {
            bank.ScrapReceived -= ShowDeposit;
            Time.timeScale = previousScale;
        }

        private void Update()
        {
            if (aspect != worldCamera.aspect)
            {
                aspect = worldCamera.aspect;
                worldCamera.orthographicSize = Mathf.Max(7.2f, 13.4f / aspect);
            }
            if (Current == Mode.Hitstop && Time.unscaledTime >= stopUntil) ApplyScale();
        }

        public void TogglePause()
        {
            Paused = !Paused;
            ApplyScale();
        }

        public void RequestSlowMo(bool active)
        {
            deploying = active;
            focusMask.SetActive(active);
            ApplyScale();
        }

        public void TriggerHitstop(float seconds)
        {
            stopUntil = Mathf.Max(stopUntil, Time.unscaledTime + seconds);
            ApplyScale();
            effects.Shake(.045f, .12f, worldCamera);
        }

        private void ApplyScale()
        {
            // 只借用旧组件的震屏与飘字，不能再让它的冻结协程恢复倍率。
            Current = Paused ? Mode.Paused : Time.unscaledTime < stopUntil ? Mode.Hitstop :
                deploying ? Mode.DeploySlowMo : Mode.Normal;
            Time.timeScale = Current switch
            {
                Mode.Normal => 1f,
                Mode.DeploySlowMo => slowScale,
                _ => 0f
            };
            ModeChanged?.Invoke();
        }

        private void ShowDeposit(int amount)
        {
            effects.AddText(warehouse.transform.position + Vector3.up * .7f, $"废铁 +{amount}",
                new Color32(255, 214, 109, 255));
            ProceduralSfx.Play(Sfx.Coin);
        }
    }
}
