using AuraWorld.Core;
using UnityEngine;

namespace AuraWorld.Companion
{
    /// <summary>
    /// Oyuncunun yanında süzülen 3B Aura Yumurtası:
    /// Kuluçka yüzdesine göre nabız, renk ve T1/T2/T3 görsel kademesini günceller.
    /// </summary>
    public class FloatingEggVisual : MonoBehaviour
    {
        [SerializeField] private GameObject tier1Model;
        [SerializeField] private GameObject tier2Model;
        [SerializeField] private GameObject tier3Model;
        [SerializeField] private Light eggLight;

        private Vector3 _baseScale = Vector3.one * 0.9f;
        private int _currentTier = -1;

        public void Configure(GameObject t1, GameObject t2, GameObject t3)
        {
            tier1Model = t1;
            tier2Model = t2;
            tier3Model = t3;
        }

        private void Start()
        {
            _baseScale = transform.localScale;
            if (eggLight == null)
            {
                eggLight = gameObject.GetComponentInChildren<Light>();
                if (eggLight == null)
                {
                    eggLight = gameObject.AddComponent<Light>();
                    eggLight.type = LightType.Point;
                    eggLight.range = 4.0f;
                    eggLight.intensity = 1.2f;
                }
            }
            GameState.Instance.EggUpdated += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            GameState.Instance.EggUpdated -= Refresh;
        }

        private void Refresh()
        {
            var egg = GameState.Instance.ActiveEgg;
            if (egg == null) return;
            if (eggLight != null)
            {
                eggLight.color = AuraPalette.GetElementColor(egg.element);
                eggLight.intensity = 0.8f + (egg.incubationProgress / 100f) * 1.8f;
            }

            int tier = Mathf.Clamp(egg.synthesisTier, 1, 3);
            if (tier != _currentTier)
            {
                _currentTier = tier;
                if (tier1Model != null) tier1Model.SetActive(tier == 1);
                if (tier2Model != null) tier2Model.SetActive(tier == 2);
                if (tier3Model != null) tier3Model.SetActive(tier == 3);
            }
        }

        private void Update()
        {
            var egg = GameState.Instance.ActiveEgg;
            if (egg != null && egg.incubationProgress >= 90f && !egg.isHatched)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 10f) * 0.08f;
                transform.localScale = _baseScale * pulse;
            }
            else
            {
                transform.localScale = _baseScale;
            }
        }
    }
}
