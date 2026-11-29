using TMPro;
using UnityEngine;
using UnityEngine.UI;

// แปะสคริปต์นี้บน GameObject เปล่า แล้วกด Play ได้เลย UI จะถูกสร้างเอง
public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance { get; private set; }

    TMP_Text hpText, speedText, skillText, timeText, waveText;
    RectTransform hpFill;
    Image hpImage;

    float overclockLeft; // เวลาที่เหลือของ Overclock (วินาที)
    float elapsed;
    bool timerRunning = true;

    void Awake()
    {
        Instance = this;
        BuildUI();
        SetHP(50, 50);
        SetSpeed(5f);
        SetWave(1);
        RefreshSkill();
        RefreshTime();
    }

    void Update()
    {
        if (timerRunning)
        {
            elapsed += Time.deltaTime;
            RefreshTime();
        }

        if (overclockLeft > 0f)
        {
            overclockLeft = Mathf.Max(0f, overclockLeft - Time.deltaTime);
            RefreshSkill();
        }
    }

    // ---------- เรียกใช้จากสคริปต์อื่น ----------

    public void SetHP(float current, float max)
    {
        float ratio = max > 0 ? Mathf.Clamp01(current / max) : 0f;
        hpFill.anchorMax = new Vector2(ratio, 1f);
        hpImage.color = Color.Lerp(new Color(0.85f, 0.2f, 0.2f), new Color(0.25f, 0.75f, 0.3f), ratio);
        hpText.text = $"HP {Mathf.CeilToInt(Mathf.Max(0, current))} / {Mathf.CeilToInt(max)}";
    }

    public void SetSpeed(float speed) => speedText.text = $"SPEED {speed:0.0}";

    public void SetWave(int wave) => waveText.text = $"WAVE {wave}";

    // แสดงผลและนับถอยหลังเท่านั้น เอฟเฟกต์จริงต้องจัดการในระบบสกิล
    // เรียกซ้ำ = รีเซ็ตเวลาใหม่
    public void ShowOverclock(float duration)
    {
        overclockLeft = duration;
        RefreshSkill();
    }

    // ตั้งเวลาที่เหลือโดยตรง (ใช้โดย HUDLink ทุกเฟรม)
    public void SetOverclockTime(float secondsLeft)
    {
        overclockLeft = Mathf.Max(0f, secondsLeft);
        RefreshSkill();
    }

    public void StopTimer() => timerRunning = false;

    // ---------- ภายใน ----------

    void RefreshTime()
    {
        int total = Mathf.FloorToInt(elapsed);
        timeText.text = $"TIME {total / 60:00}:{total % 60:00}";
    }

    void RefreshSkill()
    {
        string status = overclockLeft > 0f ? $"{Mathf.CeilToInt(overclockLeft)}s" : "-";
        skillText.text = $"SKILL\nOVERCLOCK  {status}";
    }

    void BuildUI()
    {
        var canvasGO = new GameObject("HUDCanvas", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        Transform root = canvasGO.transform;

        var topLeft = new Vector2(0, 1);
        var topCenter = new Vector2(0.5f, 1);
        var topRight = new Vector2(1, 1);
        var bottomLeft = new Vector2(0, 0);

        // HP (ซ้ายบน)
        var hpBack = Panel("HPBar", root, topLeft, new Vector2(30, -30), new Vector2(420, 72));
        var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fillGO.transform.SetParent(hpBack, false);
        // กรอบด้านในของหลอด HP เว้นขอบ 18 px
        var area = new GameObject("FillArea", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(hpBack, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(18, 18);
        area.offsetMax = new Vector2(-18, -18);
        fillGO.transform.SetParent(area, false);
        hpFill = fillGO.GetComponent<RectTransform>();
        hpFill.anchorMin = Vector2.zero;
        hpFill.anchorMax = Vector2.one;
        hpFill.offsetMin = hpFill.offsetMax = Vector2.zero;
        hpImage = fillGO.GetComponent<Image>();
        hpText = Label(hpBack, 28);

        // Speed (ใต้ HP)
        speedText = Label(Panel("Speed", root, topLeft, new Vector2(30, -114), new Vector2(270, 66)), 26);

        // Wave (กลางบน)
        waveText = Label(Panel("Wave", root, topCenter, new Vector2(0, -30), new Vector2(276, 96)), 40);

        // Time (ขวาบน)
        timeText = Label(Panel("Time", root, topRight, new Vector2(-30, -30), new Vector2(288, 72)), 30);

        // Skill Overclock (ซ้ายล่าง)
        skillText = Label(Panel("Skill", root, bottomLeft, new Vector2(30, 30), new Vector2(372, 132)), 26);
    }

    RectTransform Panel(string panelName, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(panelName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        var image = go.GetComponent<Image>();
        // โหลดกรอบจาก Assets/Resources/HUD/ ถ้าไม่เจอจะใช้พื้นดำโปร่งแสง
        var frame = Resources.Load<Sprite>("HUD/" + panelName);
        if (frame != null) image.sprite = frame;
        else image.color = new Color(0, 0, 0, 0.6f);
        return rt;
    }

    TMP_Text Label(Transform parent, float fontSize)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        var rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return text;
    }
}
