using System;
using UnityEngine;

namespace UniversalVarietyStore.Wasteland
{
    public sealed class MaliceDirector : MonoBehaviour
    {
        [SerializeField] private WastelandGridBoard board = null;
        [SerializeField] private MaliceCard warningPrefab = null;
        [SerializeField] private RaiderAgent raiderPrefab = null;
        [SerializeField] private float warningSeconds = 30f;
        [SerializeField] private float cooldownSeconds = 25f;

        private MaliceCard warning;
        private GridEntity lockedSite;
        private int wave;
        private float remaining;
        private int waveSize;
        public int Seconds { get; private set; }
        public bool InBattle => board.EnemyCount > 0;
        public event Action ThreatChanged;

        private void OnEnable()
        {
            board.DeploymentChanged += ScheduleFirstWave;
            board.BattleCleared += EndWave;
        }

        private void OnDisable()
        {
            board.DeploymentChanged -= ScheduleFirstWave;
            board.BattleCleared -= EndWave;
        }

        private void ScheduleFirstWave()
        {
            if (wave == 0 && remaining == 0 && board.DeployedCount > 0) remaining = 10;
        }

        private void Update()
        {
            if (remaining <= 0) return;
            remaining = Mathf.Max(0, remaining - Time.deltaTime);
            if (!warning)
            {
                if (remaining == 0) Scout();
                return;
            }
            if (remaining == 0)
            {
                BeginWave(false);
                return;
            }
            RefreshSeconds();
            warning.LockOn(lockedSite);
        }

        private void RefreshSeconds()
        {
            int seconds = Mathf.CeilToInt(remaining);
            if (Seconds == seconds) return;
            Seconds = seconds;
            warning.SetSeconds(seconds);
            ThreatChanged?.Invoke();
        }

        internal void Scout()
        {
            if (warning || InBattle) return;
            wave++;
            waveSize = wave <= 2 ? 2 : 3;
            remaining = warningSeconds;
            lockedSite = board.PriorityTarget();
            Vector3 point = board.WarehousePosition + new Vector3(WastelandGridBoard.Width * .5f + 1.36f, 3.62f);
            warning = Instantiate(warningPrefab, point, Quaternion.identity, board.transform);
            warning.Reveal(waveSize);
            RefreshSeconds();
            warning.LockOn(lockedSite);
        }

        internal void Sortie()
        {
            bool intercepting = warning;
            if (intercepting) BeginWave(true);
            if (!InBattle) return;
            int index = 0;
            foreach (var resident in board.Residents)
            {
                if (resident.Downed) continue;
                Vector3 rally = intercepting
                    ? board.WarehousePosition + new Vector3(9.8f, (index++ % 5 - 2) * 1.15f)
                    : resident.transform.position;
                resident.RecallAndSortie(rally, board.Bank);
            }
        }

        private void BeginWave(bool intercept)
        {
            Vector3 origin = warning.transform.position;
            warning.Burst();
            warning = null;
            remaining = 0;
            Seconds = 0;
            for (int i = 0; i < waveSize; i++)
            {
                Vector3 offset = intercept
                    ? new Vector3(11.8f, (i - (waveSize - 1) * .5f) * 1.32f)
                    : EntryPoint(i);
                GridEntity target = null;
                if (!intercept)
                    target = i == 0 && lockedSite.IsPlaced ? lockedSite : board.PriorityTarget(true);
                var enemy = Instantiate(raiderPrefab, origin, Quaternion.identity, board.transform);
                enemy.Spawn(board, board.WarehousePosition + offset, target);
            }
            ThreatChanged?.Invoke();
        }

        private static Vector3 EntryPoint(int index) => index switch
        {
            0 => new Vector3(-10, 2.6f),
            1 => new Vector3(10, -2.6f),
            _ => new Vector3(0, -4.1f)
        };

        private void EndWave()
        {
            foreach (var resident in board.Residents) resident.ReturnAfterBattle();
            remaining = cooldownSeconds;
            ThreatChanged?.Invoke();
        }
    }
}
