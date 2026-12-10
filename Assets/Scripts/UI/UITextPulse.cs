using UnityEngine;

namespace UI
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class UITextPulse : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.5f)] private float amplitude = 0.1f;
        [SerializeField, Min(0.1f)] private float period = 1.6f;

        private Vector3 baseScale;
        private float startTime;

        private void OnEnable()
        {
            baseScale = transform.localScale;
            startTime = Time.unscaledTime;
        }

        private void Update()
        {
            float phase = (Time.unscaledTime - startTime) * (2f * Mathf.PI / period);
            float scale = 1f + amplitude * (1f - Mathf.Cos(phase)) * 0.5f;
            transform.localScale = new Vector3(baseScale.x * scale, baseScale.y * scale, baseScale.z);
        }

        private void OnDisable() => transform.localScale = baseScale;
    }
}
