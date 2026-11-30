using TMPro;
using UnityEngine;

// ตัวเลขดาเมจที่เด้งขึ้นจากตัวซอมบี้/ผู้เล่น แล้วจางหายไป
public class DamagePopup : MonoBehaviour
{
    private const float Lifetime = 0.7f;

    private TextMeshPro text;
    private Color color;
    private Vector3 velocity;
    private float age;

    public static void Spawn(Vector3 position, int amount, Color color, float fontSize = 5f)
    {
        var go = new GameObject("DamagePopup");
        go.transform.position = position + new Vector3(Random.Range(-0.25f, 0.25f), 0f, 0f);

        var t = go.AddComponent<TextMeshPro>();
        t.text = amount.ToString();
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.alignment = TextAlignmentOptions.Center;
        t.color = color;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(10, 10, 14, 255);
        t.rectTransform.sizeDelta = new Vector2(3f, 1f);
        t.sortingOrder = 100;   // อยู่เหนือตัวละคร

        var popup = go.AddComponent<DamagePopup>();
        popup.text = t;
        popup.color = color;
        popup.velocity = new Vector3(Random.Range(-0.6f, 0.6f), 2.4f, 0f);
    }

    private void Update()
    {
        age += Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        velocity.y -= 5f * Time.deltaTime;

        float k = age / Lifetime;
        transform.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(1.5f, 1f, k / 0.15f) : 1f);

        Color c = color;
        c.a = 1f - Mathf.Clamp01((k - 0.5f) * 2f);
        text.color = c;

        if (age >= Lifetime) Destroy(gameObject);
    }
}
