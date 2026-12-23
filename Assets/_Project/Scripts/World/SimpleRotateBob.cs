using UnityEngine;

namespace AuraWorld.World
{
    /// <summary>
    /// Yüzen kristaller, Aura Yumurtası ve Gökyüzü Mührü halkaları için hafif hareket bileşeni.
    /// </summary>
    public class SimpleRotateBob : MonoBehaviour
    {
        public Vector3 rotationDegreesPerSecond = new Vector3(0f, 35f, 0f);
        public float bobAmplitude = 0.14f;
        public float bobFrequency = 1.8f;

        private Vector3 _baseLocalPos;
        private float _phase;

        private void Start()
        {
            _baseLocalPos = transform.localPosition;
            _phase = (transform.position.x + transform.position.z) * 0.37f;
        }

        private void Update()
        {
            if (rotationDegreesPerSecond.sqrMagnitude > 0.001f)
            {
                transform.Rotate(rotationDegreesPerSecond * Time.deltaTime, Space.Self);
            }
            if (bobAmplitude > 0.0001f)
            {
                float y = Mathf.Sin(Time.time * bobFrequency + _phase) * bobAmplitude;
                transform.localPosition = _baseLocalPos + Vector3.up * y;
            }
        }
    }
}
