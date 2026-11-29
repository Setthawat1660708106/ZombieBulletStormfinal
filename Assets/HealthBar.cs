using UnityEngine;
using TMPro;

public class HealthBar : MonoBehaviour
{
    public Player player;
    public RectTransform fill;
    public TMP_Text hpText;
    public float smooth = 10f;

    void Update()
    {
        if (player == null) return;
        int max = player.Status.MaxHp;
        int hp = Mathf.Max(0, player.Status.Hp);
        float ratio = max > 0 ? (float)hp / max : 0f;

        Vector2 a = fill.anchorMax;
        a.x = Mathf.Lerp(a.x, ratio, smooth * Time.unscaledDeltaTime);
        fill.anchorMax = a;

        hpText.text = hp + "/" + max;
    }
}