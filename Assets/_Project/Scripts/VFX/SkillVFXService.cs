using System;
using System.Collections;
using AuraWorld.Core;
using UnityEngine;

namespace AuraWorld.VFX
{
    /// <summary>
    /// URP uyumlu 3D savaş ve elemental kombo VFX servisi:
    /// şok dalgası halkaları, mermiler, parçacık patlamaları, hasar sayıları ve kamera sarsıntısı.
    /// </summary>
    public class SkillVFXService : MonoBehaviour
    {
        private static SkillVFXService _instance;
        private Material _unlitCache;

        public static SkillVFXService Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("SkillVFXService");
                    _instance = go.AddComponent<SkillVFXService>();
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
        }

        public static Color GetSkillColor(string tag) => tag switch
        {
            "water_vortex" => AuraPalette.AuraCyan,
            "flame_shield" => AuraPalette.EmberOrange,
            "shield_wall" => new Color(0.35f, 0.68f, 1.0f),
            "star_crystal" => AuraPalette.VoidPurple,
            "mark_target" => AuraPalette.SunGold,
            _ => AuraPalette.SunGold
        };

        private Material CreateUnlitMaterial(Color color)
        {
            if (_unlitCache == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                _unlitCache = new Material(shader);
            }
            var mat = new Material(_unlitCache);
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            return mat;
        }

        public void SpawnShockwave(Vector3 origin, float targetRadius, Color color, float duration = 0.38f)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "VFX_Shockwave";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.position = origin + Vector3.up * 0.08f;
            ring.transform.localScale = new Vector3(0.4f, 0.04f, 0.4f);

            var mr = ring.GetComponent<Renderer>();
            var mat = CreateUnlitMaterial(color);
            mr.sharedMaterial = mat;

            StartCoroutine(AnimateShockwave(ring, mat, targetRadius, color, duration));
        }

        private IEnumerator AnimateShockwave(GameObject ring, Material mat, float targetRadius, Color baseColor, float duration)
        {
            float t = 0f;
            while (t < duration && ring != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = 1f - (1f - u) * (1f - u);
                float d = Mathf.Lerp(0.4f, targetRadius * 2f, eased);
                ring.transform.localScale = new Vector3(d, 0.035f, d);
                Color c = Color.Lerp(baseColor, Color.black, u * 0.85f);
                c.a = 1f - u;
                mat.SetColor("_BaseColor", c);
                yield return null;
            }
            if (ring != null) Destroy(ring);
            Destroy(mat);
        }

        public void SpawnBurst(Vector3 pos, string tag, int count = 12)
        {
            Color color = GetSkillColor(tag);
            for (int i = 0; i < count; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                p.name = "VFX_Spark";
                Destroy(p.GetComponent<Collider>());
                p.transform.position = pos;
                float sz = UnityEngine.Random.Range(0.08f, 0.18f);
                p.transform.localScale = Vector3.one * sz;

                var mat = CreateUnlitMaterial(color);
                p.GetComponent<Renderer>().sharedMaterial = mat;

                Vector3 vel = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(2.5f, 6.5f);
                vel.y = Mathf.Abs(vel.y) + 1.5f;
                StartCoroutine(AnimateSpark(p, mat, vel, UnityEngine.Random.Range(0.32f, 0.62f)));
            }
        }

        private IEnumerator AnimateSpark(GameObject go, Material mat, Vector3 vel, float life)
        {
            float t = 0f;
            Vector3 startScale = go.transform.localScale;
            while (t < life && go != null)
            {
                t += Time.deltaTime;
                vel.y -= 9.5f * Time.deltaTime;
                go.transform.position += vel * Time.deltaTime;
                float u = Mathf.Clamp01(t / life);
                go.transform.localScale = startScale * (1f - u);
                yield return null;
            }
            if (go != null) Destroy(go);
            Destroy(mat);
        }

        public void SpawnProjectile(Vector3 startPos, Vector3 targetPos, string tag, bool isCombo, Action onImpact)
        {
            Color color = GetSkillColor(tag);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "VFX_Projectile";
            Destroy(orb.GetComponent<Collider>());
            orb.transform.position = startPos;
            orb.transform.localScale = Vector3.one * (isCombo ? 0.52f : 0.34f);

            var mat = CreateUnlitMaterial(color);
            orb.GetComponent<Renderer>().sharedMaterial = mat;
            var light = orb.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = 7f;
            light.intensity = 2.6f;

            StartCoroutine(AnimateProjectile(orb, mat, startPos, targetPos, tag, isCombo, onImpact));
        }

        private IEnumerator AnimateProjectile(GameObject orb, Material mat, Vector3 start, Vector3 end, string tag, bool isCombo, Action onImpact)
        {
            float duration = 0.28f;
            float t = 0f;
            while (t < duration && orb != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                Vector3 p = Vector3.Lerp(start, end, u);
                p.y += Mathf.Sin(u * Mathf.PI) * 0.65f;
                orb.transform.position = p;
                yield return null;
            }
            if (orb != null) Destroy(orb);
            Destroy(mat);
            SpawnBurst(end, tag, isCombo ? 18 : 10);
            onImpact?.Invoke();
        }

        public void SpawnDamagePopup(Vector3 worldPos, int amount, bool isCombo = false, bool isPlayerHit = false)
        {
            var go = new GameObject("VFX_DamagePopup");
            go.transform.position = worldPos + new Vector3(
                UnityEngine.Random.Range(-0.4f, 0.4f),
                UnityEngine.Random.Range(0.0f, 0.3f),
                UnityEngine.Random.Range(-0.4f, 0.4f));

            var tm = go.AddComponent<TextMesh>();
            tm.text = isCombo ? $"CRIT! {amount}" : amount.ToString();
            tm.fontSize = isCombo ? 54 : 42;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = isPlayerHit ? AuraPalette.CrimsonDanger : (isCombo ? AuraPalette.SunGold : AuraPalette.TextPrimary);

            StartCoroutine(AnimatePopup(go, tm));
        }

        private IEnumerator AnimatePopup(GameObject go, TextMesh tm)
        {
            float t = 0f;
            float life = 0.72f;
            Vector3 start = go.transform.position;
            Color baseCol = tm.color;
            var cam = Camera.main;

            while (t < life && go != null)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / life);
                go.transform.position = start + Vector3.up * (1.35f * (1f - (1f - u) * (1f - u)));
                if (cam != null) go.transform.rotation = cam.transform.rotation;
                Color c = baseCol;
                c.a = u < 0.4f ? 1f : 1f - ((u - 0.4f) / 0.6f);
                tm.color = c;
                yield return null;
            }
            if (go != null) Destroy(go);
        }

        public void CameraShake(float intensity = 0.16f, float duration = 0.14f)
        {
            var cam = Camera.main;
            if (cam == null) return;
            StartCoroutine(ShakeRoutine(cam.transform, intensity, duration));
        }

        private IEnumerator ShakeRoutine(Transform camTr, float intensity, float duration)
        {
            float t = 0f;
            Vector3 lastOffset = Vector3.zero;
            while (t < duration && camTr != null)
            {
                camTr.localPosition -= lastOffset;
                t += Time.deltaTime;
                float falloff = 1f - Mathf.Clamp01(t / duration);
                lastOffset = UnityEngine.Random.insideUnitSphere * (intensity * falloff);
                camTr.localPosition += lastOffset;
                yield return null;
            }
            if (camTr != null) camTr.localPosition -= lastOffset;
        }
    }
}
