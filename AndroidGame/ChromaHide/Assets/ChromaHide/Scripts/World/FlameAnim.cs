using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Seek-safe procedural flame motion for the crossed alpha planes used by campfires and
    /// fireplaces. The base of the flame stays planted while the body stretches, leans and breathes.
    /// </summary>
    public class FlameAnim : MonoBehaviour
    {
        public float Phase;
        public float Speed = 3.4f;
        public float Sway = 0.035f;
        public float Flicker = 0.28f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Renderer flameRenderer;
        private MaterialPropertyBlock properties;
        private Color baseColor = Color.white;
        private Vector3 basePosition;
        private Vector3 baseScale;
        private Quaternion baseRotation;
        private bool captured;

        private void Capture()
        {
            flameRenderer = GetComponent<Renderer>();
            properties = new MaterialPropertyBlock();
            if (flameRenderer != null && flameRenderer.sharedMaterial != null && flameRenderer.sharedMaterial.HasProperty(BaseColorId))
                baseColor = flameRenderer.sharedMaterial.GetColor(BaseColorId);
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            baseRotation = transform.localRotation;
            captured = true;
        }

        private void Update()
        {
            if (!captured) Capture();
            float t = Time.time * Speed + Phase;
            float slow = Mathf.Sin(t * 0.73f);
            float mid = Mathf.Sin(t * 1.91f + 1.7f);
            float fast = Mathf.Sin(t * 4.37f + 0.4f);
            float stretch = 1f + slow * 0.11f + mid * 0.065f + fast * 0.032f;
            float width = 1f + Mathf.Sin(t * 1.31f + 0.9f) * 0.13f + fast * 0.035f;
            transform.localScale = new Vector3(baseScale.x * width, baseScale.y * stretch, baseScale.z);
            transform.localPosition = basePosition + new Vector3(
                Mathf.Sin(t * 1.17f + 0.3f) * Sway,
                Mathf.Max(0f, stretch - 1f) * baseScale.y * 0.18f,
                Mathf.Cos(t * 0.91f) * Sway * 0.32f);
            transform.localRotation = baseRotation * Quaternion.Euler(
                Mathf.Sin(t * 1.43f) * 6.5f,
                Mathf.Sin(t * 0.53f + 1.1f) * 16f,
                Mathf.Sin(t * 1.79f + 2.2f) * 8f);

            if (flameRenderer != null)
            {
                float energy = 1f - Flicker * 0.5f + (slow * 0.35f + mid * 0.4f + fast * 0.25f) * Flicker;
                Color c = baseColor;
                c.r *= energy;
                c.g *= 0.9f + energy * 0.1f;
                c.b *= 0.82f + energy * 0.18f;
                c.a = Mathf.Clamp01(baseColor.a * (0.72f + energy * 0.28f));
                properties.SetColor(BaseColorId, c);
                flameRenderer.SetPropertyBlock(properties);
            }
        }
    }

    /// <summary>Small glowing ember motes that rise, drift and restart in a seamless loop.</summary>
    public class FireSparkAnim : MonoBehaviour
    {
        public float Phase;
        public float Rise = 1.05f;
        public float Drift = 0.11f;
        public float Speed = 0.42f;

        private Vector3 basePosition;
        private Vector3 baseScale;
        private bool captured;

        private void Update()
        {
            if (!captured)
            {
                basePosition = transform.localPosition;
                baseScale = transform.localScale;
                captured = true;
            }
            float k = Mathf.Repeat(Time.time * Speed + Phase, 1f);
            float drift = Mathf.Sin((k + Phase) * MathX.Tau * 1.7f) * Drift * k;
            transform.localPosition = basePosition + new Vector3(drift, k * Rise, Mathf.Cos((k + Phase) * MathX.Tau) * Drift * 0.35f * k);
            float fade = Mathf.Sin(k * Mathf.PI);
            transform.localScale = baseScale * Mathf.Max(0.05f, fade) * (1f - k * 0.25f);
        }
    }
}
