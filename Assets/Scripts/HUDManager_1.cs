using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD แบบมีกรอบ (กรอบโหลดจาก Assets/hud_frames/Resources/HUD/)
// สร้าง UI เองตอนเริ่ม และดึงค่าจาก Player / WaveManager / OverclockSkill อัตโนมัติทุกเฟรม
public class HUDManager : MonoBehaviour
{
    public static HUDManager Instance { get; private set; }

    [Header("แหล่งข้อมูล (ว่างไว้ = หาในฉากให้อัตโนมัติ)")]
    [SerializeField] private Player player;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private OverclockSkill overclock;
    [SerializeField] private GameManager gameManager;

    [Header("หลอด HP")]
    [SerializeField] private int hpSegments = 18;
    [SerializeField] private Color hpFullColor = new Color(0.33f, 0.76f, 0.35f);
    [SerializeField] private Color hpLowColor = new Color(0.86f, 0.25f, 0.22f);
    [SerializeField] private Color hpEmptyColor = new Color(0.12f, 0.2f, 0.14f);

    [Header("สีตัวอักษร")]
    [SerializeField] private Color textColor = new Color(0.93f, 0.94f, 0.96f);
    [SerializeField] private Color speedColor = new Color(0.36f, 0.73f, 0.93f);
    [SerializeField] private Color skillColor = new Color(0.91f, 0.67f, 0.18f);
    [SerializeField] private Color damageColor = new Color(0.94f, 0.55f, 0.25f);
    [SerializeField] private Color zombieColor = new Color(0.50f, 0.80f, 0.40f);
    [SerializeField] private Color doubleDamageColor = new Color(0.95f, 0.40f, 0.45f);
    [SerializeField] private Color speedBoostColor = new Color(0.38f, 0.87f, 0.92f);
    [SerializeField] private Color fireRateColor = new Color(0.72f, 0.50f, 0.95f);

    [Header("บัฟ (โชว์เฉพาะตอนทำงาน)")]
    [Tooltip("กระพริบเตือนเมื่อเวลาบัฟเหลือน้อยกว่าค่านี้ (วินาที)")]
    [SerializeField] private float buffWarnTime = 2f;

    // UI ของบัฟ 1 แถว: กรอบ + ชื่อ + เวลา + หลอดเวลาที่ลดลง
    private class BuffRow
    {
        public RectTransform root;
        public TMP_Text time;
        public RectTransform fill;
        public Color color;
    }

    private TMP_Text hpText, speedText, damageText, waveText, timeText, zombieText, skillStatusText;
    private Image[] hpCells;
    private Image skillIcon;
    private BuffRow doubleDamageRow, speedBoostRow, fireRateRow, overclockRow;

    // ป้ายประกาศกลางจอตอนเริ่ม Wave + หลอดเลือดบอส
    private TMP_Text bannerText;
    private float bannerTime;
    private const float BannerDuration = 2.2f;
    private RectTransform bossBar;
    private RectTransform bossFill;
    private TMP_Text bossText;

    private float elapsed;
    private bool timerRunning = true;
    private float manualOverclockLeft; // ใช้เมื่อไม่มี OverclockSkill ในฉาก (เรียกผ่าน ShowOverclock)

    private void Awake()
    {
        Instance = this;
        BuildUI();
        SetHP(50, 50);
        SetSpeed(5f);
        SetDamage(10);
        SetWave(1);
        SetZombies(0);
        SetSkillStatus("READY", true);
        RefreshTime();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (waveManager != null) waveManager.WaveStarted -= OnWaveStarted;
    }

    private void Start()
    {
        if (player == null) player = FindAnyObjectByType<Player>();
        if (waveManager == null) waveManager = FindAnyObjectByType<WaveManager>();
        if (overclock == null) overclock = FindAnyObjectByType<OverclockSkill>();
        if (gameManager == null) gameManager = FindAnyObjectByType<GameManager>();
        if (waveManager != null) waveManager.WaveStarted += OnWaveStarted;
    }

    private void OnWaveStarted(int wave)
    {
        bool boss = waveManager != null && waveManager.CurrentWaveIsBoss;
        bannerText.text = boss ? $"WAVE {wave}\n<size=48><color=#F25A4A>BOSS INCOMING!</color></size>" : $"WAVE {wave}";
        bannerTime = BannerDuration;
        bannerText.gameObject.SetActive(true);
    }

    private void UpdateBanner()
    {
        if (bannerTime <= 0f) return;
        bannerTime -= Time.unscaledDeltaTime;
        float k = 1f - bannerTime / BannerDuration;              // 0 → 1
        float alpha = k < 0.15f ? k / 0.15f : (k > 0.75f ? (1f - k) / 0.25f : 1f);
        bannerText.alpha = Mathf.Clamp01(alpha);
        bannerText.rectTransform.localScale = Vector3.one * (k < 0.15f ? Mathf.Lerp(1.4f, 1f, k / 0.15f) : 1f);
        if (bannerTime <= 0f) bannerText.gameObject.SetActive(false);
    }

    private void UpdateBossBar()
    {
        Zombie boss = waveManager != null ? waveManager.CurrentBoss : null;
        bool show = boss != null && boss.Hp > 0;
        if (bossBar.gameObject.activeSelf != show) bossBar.gameObject.SetActive(show);
        if (!show) return;

        float ratio = boss.MaxHp > 0 ? Mathf.Clamp01((float)boss.Hp / boss.MaxHp) : 0f;
        bossFill.anchorMax = new Vector2(ratio, 1f);
        bossText.text = $"BOSS  {boss.Hp}/{boss.MaxHp}";
    }

    private void Update()
    {
        // ใช้เวลาจาก GameManager (หยุดเองตอน Pause / จบเกม) ถ้าไม่มีค่อยนับเอง
        if (gameManager != null)
        {
            elapsed = gameManager.ElapsedTime;
            RefreshTime();
        }
        else if (timerRunning)
        {
            if (player != null && player.Status.Hp <= 0) timerRunning = false;
            elapsed += Time.deltaTime;
            RefreshTime();
        }

        UpdateBanner();
        UpdateBossBar();

        if (player != null)
        {
            SetHP(player.Status.Hp, player.Status.MaxHp);
            SetSpeed(player.GetCurrentSpeed());
            SetDamage(player.GetCurrentDamage());
            UpdateBuffs();
        }

        if (waveManager != null)
        {
            SetWave(Mathf.Max(1, waveManager.CurrentWave));
            SetZombies(waveManager.ZombiesRemaining);
        }

        if (overclock != null)
        {
            if (overclock.IsActive) SetSkillStatus("ACTIVE", true);
            else if (overclock.CanUse()) SetSkillStatus("READY", true);
            else SetSkillStatus($"{Mathf.CeilToInt(overclock.CooldownRemaining)}S", false);
        }
        else if (manualOverclockLeft > 0f)
        {
            manualOverclockLeft = Mathf.Max(0f, manualOverclockLeft - Time.deltaTime);
            SetSkillStatus(manualOverclockLeft > 0f ? $"{Mathf.CeilToInt(manualOverclockLeft)}S" : "READY",
                           manualOverclockLeft <= 0f);
        }
    }

    // ---------- เรียกจากสคริปต์อื่นได้ ----------

    public void SetHP(float current, float max)
    {
        float ratio = max > 0 ? Mathf.Clamp01(current / max) : 0f;
        int lit = Mathf.CeilToInt(ratio * hpCells.Length);
        Color on = Color.Lerp(hpLowColor, hpFullColor, ratio);
        for (int i = 0; i < hpCells.Length; i++) hpCells[i].color = i < lit ? on : hpEmptyColor;

        hpText.text = $"HP {Mathf.CeilToInt(Mathf.Max(0, current))}/{Mathf.CeilToInt(max)}";
    }

    public void SetSpeed(float speed) => speedText.text = $"SPEED {speed:0.0}";

    public void SetDamage(int damage) => damageText.text = $"DMG {damage}";

    public void SetWave(int wave) => waveText.text = $"WAVE {wave}";

    // ซอมบี้ที่เหลือใน Wave นี้ (ที่ยังไม่เกิด + ที่ยังมีชีวิต)
    public void SetZombies(int remaining) => zombieText.text = $"ZOMBIES {remaining}";

    public void ShowOverclock(float duration) => manualOverclockLeft = duration;

    public void SetOverclockTime(float secondsLeft) => manualOverclockLeft = Mathf.Max(0f, secondsLeft);

    public void StopTimer() => timerRunning = false;

    // ---------- ภายใน ----------

    private void RefreshTime()
    {
        int total = Mathf.FloorToInt(elapsed);
        timeText.text = $"TIME {total / 60:00}:{total % 60:00}";
    }

    // เรียงแถวบัฟที่ทำงานอยู่ซ้อนขึ้นไปเหนือกรอบ SKILL
    private void UpdateBuffs()
    {
        float ddLeft = 0f, ddDur = 1f, sbLeft = 0f, sbDur = 1f, frLeft = 0f, frDur = 1f;
        foreach (var e in player.Effects.ActiveEffects)
        {
            if (e is DoubleDamageBuff && e.Remaining > ddLeft) { ddLeft = e.Remaining; ddDur = e.Duration; }
            else if (e is SpeedBoostBuff && e.Remaining > sbLeft) { sbLeft = e.Remaining; sbDur = e.Duration; }
            else if (e is FireRateUpBuff && e.Remaining > frLeft) { frLeft = e.Remaining; frDur = e.Duration; }
        }

        // สกิล Overclock ที่กำลังทำงาน (ซอมบี้ติด Slow) แสดงเป็นแถวล่างสุด ติดกับกรอบ SKILL
        float ocLeft = overclock != null ? overclock.ActiveRemaining : 0f;
        float ocDur = overclock != null ? overclock.Duration : 1f;

        float y = 174f; // เหนือกรอบ SKILL (30 + 132 + 12)
        y = PlaceBuff(overclockRow, ocLeft, ocDur, y);
        y = PlaceBuff(doubleDamageRow, ddLeft, ddDur, y);
        y = PlaceBuff(speedBoostRow, sbLeft, sbDur, y);
        PlaceBuff(fireRateRow, frLeft, frDur, y);
    }

    private float PlaceBuff(BuffRow row, float remaining, float duration, float y)
    {
        bool active = remaining > 0f;
        if (row.root.gameObject.activeSelf != active) row.root.gameObject.SetActive(active);
        if (!active) return y;

        row.root.anchoredPosition = new Vector2(30f, y);
        row.time.text = $"{remaining:0.0}S";
        row.fill.anchorMax = new Vector2(Mathf.Clamp01(remaining / Mathf.Max(0.01f, duration)), 1f);

        // ใกล้หมดเวลา → ตัวเลขกระพริบ
        Color c = Color.white;
        if (remaining < buffWarnTime) c.a = Mathf.PingPong(Time.unscaledTime * 4f, 1f) < 0.5f ? 0.25f : 1f;
        row.time.color = c;

        return y + 66f + 10f;
    }

    private BuffRow BuildBuffRow(string frameName, string label, Color color, Transform root)
    {
        var row = new BuffRow { color = color };
        row.root = Panel(frameName, root, new Vector2(0, 0), new Vector2(30, 174), new Vector2(270, 66));

        var labelText = Label(row.root, 26, color, TextAlignmentOptions.Left);
        labelText.text = label;
        SetOffsets(labelText.rectTransform, new Vector2(20, 16), new Vector2(-20, -8));

        row.time = Label(row.root, 26, Color.white, TextAlignmentOptions.Right);
        SetOffsets(row.time.rectTransform, new Vector2(20, 16), new Vector2(-20, -8));

        var bar = Rect("Bar", row.root, new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 12), new Vector2(-16, 18));
        var barBg = bar.gameObject.AddComponent<Image>();
        barBg.color = new Color(0.10f, 0.11f, 0.15f);
        barBg.raycastTarget = false;

        row.fill = Rect("Fill", bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var fillImage = row.fill.gameObject.AddComponent<Image>();
        fillImage.color = color;
        fillImage.raycastTarget = false;

        row.root.gameObject.SetActive(false);
        return row;
    }

    private void SetSkillStatus(string status, bool ready)
    {
        skillStatusText.text = status;
        skillIcon.color = ready ? skillColor : new Color(skillColor.r, skillColor.g, skillColor.b, 0.3f);
    }

    private void BuildUI()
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

        // HP (ซ้ายบน): หลอดแบบช่อง ๆ + ตัวเลขทับ
        var hpPanel = Panel("HPBar", root, topLeft, new Vector2(30, -30), new Vector2(420, 72));
        var cellArea = Rect("Cells", hpPanel, Vector2.zero, Vector2.one, new Vector2(18, 18), new Vector2(-18, -18));
        hpCells = new Image[Mathf.Max(1, hpSegments)];
        const float gap = 3f;
        for (int i = 0; i < hpCells.Length; i++)
        {
            float x0 = (float)i / hpCells.Length;
            float x1 = (float)(i + 1) / hpCells.Length;
            var cell = Rect("Cell" + i, cellArea, new Vector2(x0, 0), new Vector2(x1, 1),
                            new Vector2(i == 0 ? 0 : gap * 0.5f, 0), new Vector2(i == hpCells.Length - 1 ? 0 : -gap * 0.5f, 0));
            hpCells[i] = cell.gameObject.AddComponent<Image>();
            hpCells[i].raycastTarget = false;
        }
        hpText = Label(hpPanel, 30, textColor, TextAlignmentOptions.Center);
        hpText.outlineWidth = 0.25f;
        hpText.outlineColor = new Color32(15, 18, 24, 255);

        // Speed (ใต้ HP)
        speedText = Label(Panel("Speed", root, topLeft, new Vector2(30, -114), new Vector2(270, 66)),
                          30, speedColor, TextAlignmentOptions.Center);

        // Damage (ใต้ Speed)
        damageText = Label(Panel("Damage", root, topLeft, new Vector2(30, -192), new Vector2(270, 66)),
                           30, damageColor, TextAlignmentOptions.Center);

        // Wave (กลางบน)
        waveText = Label(Panel("Wave", root, topCenter, new Vector2(0, -30), new Vector2(276, 96)),
                         52, textColor, TextAlignmentOptions.Center);

        // Time (ขวาบน)
        timeText = Label(Panel("Time", root, topRight, new Vector2(-30, -30), new Vector2(288, 72)),
                         34, textColor, TextAlignmentOptions.Center);

        // Zombies ที่เหลือ (ใต้ Time)
        zombieText = Label(Panel("Zombies", root, topRight, new Vector2(-30, -114), new Vector2(288, 72)),
                           30, zombieColor, TextAlignmentOptions.Center);

        // บัฟ Double Damage / Speed Boost (เหนือ SKILL, ซ่อนไว้จนกว่าจะเก็บไอเทม)
        doubleDamageRow = BuildBuffRow("BuffDamage", "x2 DAMAGE", doubleDamageColor, root);
        speedBoostRow = BuildBuffRow("BuffSpeed", "SPEED UP", speedBoostColor, root);
        fireRateRow = BuildBuffRow("BuffFireRate", "FIRE RATE+", fireRateColor, root);
        overclockRow = BuildBuffRow("BuffOverclock", "OVERCLOCK", skillColor, root);

        // หลอดเลือดบอส (ใต้กรอบ Wave) ซ่อนไว้จนกว่าบอสจะออก
        bossBar = Rect("BossBar", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
        bossBar.pivot = new Vector2(0.5f, 1);
        bossBar.anchoredPosition = new Vector2(0, -140);
        bossBar.sizeDelta = new Vector2(560, 40);
        var bossBorder = bossBar.gameObject.AddComponent<Image>();
        bossBorder.color = new Color(0.04f, 0.04f, 0.06f);
        bossBorder.raycastTarget = false;
        var bossBg = Rect("Bg", bossBar, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
        var bossBgImage = bossBg.gameObject.AddComponent<Image>();
        bossBgImage.color = new Color(0.25f, 0.07f, 0.07f);
        bossBgImage.raycastTarget = false;
        bossFill = Rect("Fill", bossBg, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        var bossFillImage = bossFill.gameObject.AddComponent<Image>();
        bossFillImage.color = new Color(0.9f, 0.22f, 0.2f);
        bossFillImage.raycastTarget = false;
        bossText = Label(bossBar, 24, textColor, TextAlignmentOptions.Center);
        bossText.outlineWidth = 0.25f;
        bossText.outlineColor = new Color32(15, 18, 24, 255);
        bossBar.gameObject.SetActive(false);

        // ป้ายประกาศ Wave กลางจอ
        bannerText = Label(root, 96, textColor, TextAlignmentOptions.Center);
        bannerText.fontStyle = FontStyles.Bold;
        bannerText.outlineWidth = 0.2f;
        bannerText.outlineColor = new Color32(10, 10, 14, 255);
        var bannerRect = bannerText.rectTransform;
        bannerRect.anchorMin = bannerRect.anchorMax = new Vector2(0.5f, 0.5f);
        bannerRect.sizeDelta = new Vector2(1200, 260);
        bannerRect.anchoredPosition = new Vector2(0, 160);
        bannerText.gameObject.SetActive(false);

        // Skill (ซ้ายล่าง): หัวข้อ SKILL + แถว Overclock
        var skillPanel = Panel("Skill", root, bottomLeft, new Vector2(30, 30), new Vector2(372, 132));

        var title = Label(skillPanel, 34, skillColor, TextAlignmentOptions.TopLeft);
        title.text = "SKILL";
        SetOffsets(title.rectTransform, new Vector2(20, 60), new Vector2(-20, -12));

        var row = Rect("Row", skillPanel, new Vector2(0, 0), new Vector2(1, 0), new Vector2(14, 14), new Vector2(-14, 64));
        var rowImage = row.gameObject.AddComponent<Image>();
        rowImage.color = new Color(0.17f, 0.19f, 0.26f);
        rowImage.raycastTarget = false;

        var icon = Rect("Icon", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, -12), new Vector2(36, 12));
        skillIcon = icon.gameObject.AddComponent<Image>();
        skillIcon.raycastTarget = false;

        var skillName = Label(row, 26, textColor, TextAlignmentOptions.Left);
        skillName.text = "OVERCLOCK";
        SetOffsets(skillName.rectTransform, new Vector2(48, 0), new Vector2(-90, 0));

        skillStatusText = Label(row, 26, textColor, TextAlignmentOptions.Right);
        SetOffsets(skillStatusText.rectTransform, new Vector2(200, 0), new Vector2(-12, 0));
    }

    private RectTransform Panel(string panelName, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(panelName, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        var frame = Resources.Load<Sprite>("HUD/" + panelName);
        if (frame != null) image.sprite = frame;
        else
        {
            image.color = new Color(0, 0, 0, 0.6f);
            Debug.LogWarning($"HUDManager: ไม่พบกรอบ Resources/HUD/{panelName}.png");
        }
        return rt;
    }

    private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                                      Vector2 offsetMin, Vector2 offsetMax)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return rt;
    }

    private static void SetOffsets(RectTransform rt, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    private static TMP_Text Label(Transform parent, float fontSize, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.fontSize = fontSize;
        text.alignment = align;
        text.color = color;
        text.raycastTarget = false;
        var rt = text.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return text;
    }
}
