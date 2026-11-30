using UnityEngine;

// จอสั่น: เรียก CameraShake.Shake(แรง, เวลา) จากที่ไหนก็ได้ จะติดตัวเองที่ Main Camera ให้อัตโนมัติ
public class CameraShake : MonoBehaviour
{
    private static CameraShake instance;

    private Vector3 restPosition;
    private float strength;
    private float duration;
    private float timeLeft;

    public static void Shake(float shakeStrength = 0.15f, float shakeDuration = 0.2f)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        if (instance == null || instance.gameObject != cam.gameObject)
        {
            instance = cam.GetComponent<CameraShake>();
            if (instance == null) instance = cam.gameObject.AddComponent<CameraShake>();
        }
        instance.Begin(shakeStrength, shakeDuration);
    }

    private void Begin(float s, float d)
    {
        if (timeLeft <= 0f) restPosition = transform.localPosition;
        strength = Mathf.Max(timeLeft > 0f ? strength : 0f, s);
        duration = Mathf.Max(d, 0.01f);
        timeLeft = duration;
    }

    private void LateUpdate()
    {
        if (timeLeft <= 0f) return;

        timeLeft -= Time.deltaTime;   // หยุดสั่นตอน Pause (timeScale = 0)
        if (timeLeft <= 0f)
        {
            transform.localPosition = restPosition;
            return;
        }

        float k = timeLeft / duration;
        Vector2 offset = Random.insideUnitCircle * strength * k;
        transform.localPosition = restPosition + new Vector3(offset.x, offset.y, 0f);
    }

    private void OnDisable()
    {
        if (timeLeft > 0f) transform.localPosition = restPosition;
        timeLeft = 0f;
    }
}
