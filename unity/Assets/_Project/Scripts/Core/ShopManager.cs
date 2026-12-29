using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace UniversalVarietyStore
{
    public sealed class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }
        public Rect ShopBounds { get; } = new Rect(-6, -4, 12, 8);
        public int Money { get; private set; }
        public int ServedCount { get; private set; }
        public int WaveTarget => waveTarget;
        public bool IsBlackout { get; private set; }
        public PlayerController Player => player;
        public IReadOnlyList<CustomerAgent> Customers => guests;

        [SerializeField, Min(1)] private int waveTarget = 8;
        [SerializeField] private PlayerController player = null;
        [SerializeField] private CustomerAgent customerPrefab = null;
        [SerializeField] private CustomerDataSO[] profiles = null;
        [SerializeField] private Transform entrance = null;
        [SerializeField] private Transform[] spots = null;
        [SerializeField] private SpriteRenderer dimmer = null, vignette = null;
        [SerializeField] private Transform[] rain = null;
        [SerializeField] private SpriteRenderer[] neon = null;
        private CustomerAgent[] guests;
        private int spawned;
        private float nextArrival;

        private void Awake()
        {
            if (Instance && Instance != this) enabled = false;
            else Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            guests = new CustomerAgent[spots.Length];
            ResetWave();
        }

        internal void RecordSale(int money)
        {
            Money += money;
            ServedCount++;
        }

        private void ResetWave()
        {
            for (int index = 0; index < guests.Length; index++)
            {
                if (!guests[index]) continue;
                guests[index].gameObject.SetActive(false);
                Destroy(guests[index].gameObject);
                guests[index] = null;
            }
            Money = ServedCount = spawned = 0;
            AdmitNext();
        }

        private void AdmitNext()
        {
            for (int index = 0; index < guests.Length; index++)
            {
                if (guests[index]) continue;
                var profile = profiles[spawned % profiles.Length];
                var guest = Instantiate(customerPrefab, transform);
                guest.name = profile.displayName;
                guest.Initialize(profile, entrance.position, spots[index].position);
                guests[index] = guest;
                spawned++;
                nextArrival = Time.time + Random.Range(6f, 9f);
                return;
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame) IsBlackout = !IsBlackout;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame) ResetWave();
            if (spawned < WaveTarget && Time.time >= nextArrival) AdmitNext();
            AnimateWindow();
        }

        private void OnDrawGizmos()
        {
            Color previous = Gizmos.color;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(ShopBounds.center, ShopBounds.size);
            if (entrance) Gizmos.DrawWireCube(entrance.position, new Vector3(1.55f, 1.5f, 0));
            Gizmos.color = Color.yellow;
            if (spots != null)
                foreach (var spot in spots)
                    if (spot) Gizmos.DrawWireSphere(spot.position, .36f);
            Gizmos.color = previous;
        }

        public static Vector3 RainPosition(int index, float time)
        {
            float fall = Mathf.Repeat(time * (2 + index % 4 * .35f) + index * .37f, 1.12f);
            return new Vector3(-5.48f + index * .27f - .28f * fall, 3.9f - fall);
        }

        private void AnimateWindow()
        {
            dimmer.color = new Color(.025f, .015f, .1f, IsBlackout ? .83f : 0);
            vignette.color = new Color(.06f, .02f, .15f, IsBlackout ? .24f : .53f);
            for (int index = 0; index < rain.Length; index++)
                rain[index].localPosition = RainPosition(index, Time.time);
            foreach (var tube in neon)
            {
                float pulse = Mathf.Sin(Time.time * 5 + tube.transform.localPosition.x);
                tube.enabled = !IsBlackout && pulse > -.94f;
            }
        }
    }
}
