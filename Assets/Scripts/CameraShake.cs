using UnityEngine;

// Screen shake leve (morte). Usa tempo unscaled para funcionar em hit-stop.
public class CameraShake : MonoBehaviour
{
    Vector3 basePosition;
    float endTime;
    float amplitude;
    bool shaking;

    public static void Shake(float amplitude, float duration)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;

        CameraShake shake = cam.GetComponent<CameraShake>();
        if (shake == null)
            shake = cam.gameObject.AddComponent<CameraShake>();

        if (!shake.shaking)
            shake.basePosition = cam.transform.position;

        shake.amplitude = amplitude;
        shake.endTime = Time.unscaledTime + duration;
        shake.shaking = true;
    }

    void LateUpdate()
    {
        if (!shaking)
            return;

        if (Time.unscaledTime >= endTime)
        {
            shaking = false;
            transform.position = basePosition;
            return;
        }

        float remaining = endTime - Time.unscaledTime;
        float falloff = Mathf.Clamp01(remaining / 0.4f);
        Vector2 offset = Random.insideUnitCircle * (amplitude * falloff);
        transform.position = basePosition + new Vector3(offset.x, offset.y, 0f);
    }
}
