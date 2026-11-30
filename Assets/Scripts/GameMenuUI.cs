using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// หน้าต่าง Pause และหน้าสรุปผลตอนจบเกม (สร้าง UI เองตอนเริ่ม ไม่ต้องวางในฉาก)
// GameManager เป็นคนเรียก ShowPause / ShowEnd / Hide
public class GameMenuUI : MonoBehaviour
{
    private static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.11f, 0.96f);
    private static readonly Color BorderColor = new Color(0.88f, 0.66f, 0.18f);
    private static readonly Color TextColor = new Color(0.93f, 0.94f, 0.96f);

    private GameObject root;
    private RectTransform panel;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private Button[] buttons;
    private TMP_Text[] buttonLabels;
    private Action[] buttonActions;

    private void Awake()
    {
        EnsureEventSystem();
        Build();
        Hide();
    }

    public void ShowPause(Action onResume, Action onRestart, Action onMainMenu)
    {
        Show(new Vector2(560, 520), "PAUSED", "Press ESC to resume",
             ("RESUME", onResume), ("RESTART", onRestart), ("MAIN MENU", onMainMenu));
    }

    public void ShowEnd(string title, string body, Action onRestart, Action onMainMenu)
    {
        Show(new Vector2(720, 860), title, body,
             ("PLAY AGAIN", onRestart), ("MAIN MENU", onMainMenu));
    }

    public void Hide() => root.SetActive(false);

    private void Show(Vector2 size, string title, string body, params (string label, Action action)[] items)
    {
        panel.sizeDelta = size;
        titleText.text = title;
        bodyText.text = body;

        for (int i = 0; i < buttons.Length; i++)
        {
            bool used = i < items.Length;
            buttons[i].gameObject.SetActive(used);
            if (!used) continue;

            buttonLabels[i].text = items[i].label;
            buttonActions[i] = items[i].action;
            // ปุ่มเรียงจากล่างขึ้นบน ปุ่มแรกอยู่บนสุด
            var rt = (RectTransform)buttons[i].transform;
            rt.anchoredPosition = new Vector2(0, 40 + (items.Length - 1 - i) * 88);
        }

        root.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    private void Build()
    {
        root = new GameObject("GameMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;   // อยู่เหนือ HUD
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // พื้นหลังมืดทั้งจอ
        var dim = NewRect("Dim", root.transform);
        Stretch(dim);
        dim.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.6f);

        // กล่องกลางจอ + ขอบ
        var border = NewRect("Border", root.transform);
        border.anchorMin = border.anchorMax = border.pivot = new Vector2(0.5f, 0.5f);
        border.gameObject.AddComponent<Image>().color = BorderColor;

        panel = NewRect("Panel", border);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
        panel.gameObject.AddComponent<Image>().color = PanelColor;
        // ให้ขอบตามขนาด panel เสมอ
        border.gameObject.AddComponent<BorderFollower>().Init(panel, 6f);

        titleText = NewText(panel, 64, BorderColor, TextAlignmentOptions.Top);
        titleText.fontStyle = FontStyles.Bold;
        var trt = titleText.rectTransform;
        trt.anchorMin = new Vector2(0, 1);
        trt.anchorMax = new Vector2(1, 1);
        trt.pivot = new Vector2(0.5f, 1);
        trt.anchoredPosition = new Vector2(0, -36);
        trt.sizeDelta = new Vector2(-40, 90);

        bodyText = NewText(panel, 30, TextColor, TextAlignmentOptions.Top);
        bodyText.richText = true;
        var brt = bodyText.rectTransform;
        brt.anchorMin = new Vector2(0, 0);
        brt.anchorMax = new Vector2(1, 1);
        brt.offsetMin = new Vector2(40, 230);
        brt.offsetMax = new Vector2(-40, -140);

        const int maxButtons = 3;
        buttons = new Button[maxButtons];
        buttonLabels = new TMP_Text[maxButtons];
        buttonActions = new Action[maxButtons];
        for (int i = 0; i < maxButtons; i++)
        {
            int index = i;
            buttons[i] = NewButton(panel, out buttonLabels[i]);
            buttons[i].onClick.AddListener(() =>
            {
                AudioManager.Play("click", 0.8f, 0f, 0f);
                buttonActions[index]?.Invoke();
            });
        }
    }

    private Button NewButton(RectTransform parent, out TMP_Text label)
    {
        var rt = NewRect("Button", parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
        rt.pivot = new Vector2(0.5f, 0);
        rt.sizeDelta = new Vector2(380, 72);

        var image = rt.gameObject.AddComponent<Image>();
        image.color = Color.white;
        var outline = rt.gameObject.AddComponent<Outline>();
        outline.effectColor = BorderColor;
        outline.effectDistance = new Vector2(3, -3);

        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.normalColor = new Color(0.16f, 0.18f, 0.25f);
        colors.highlightedColor = new Color(0.45f, 0.34f, 0.10f);
        colors.pressedColor = new Color(0.30f, 0.22f, 0.06f);
        colors.selectedColor = colors.normalColor;
        colors.fadeDuration = 0.05f;
        button.colors = colors;

        label = NewText(rt, 34, TextColor, TextAlignmentOptions.Center);
        Stretch(label.rectTransform);
        return button;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static TMP_Text NewText(Transform parent, float size, Color color, TextAlignmentOptions align)
    {
        var rt = NewRect("Text", parent);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null || FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ทำให้กรอบขอบใหญ่กว่า panel เท่ากับความหนาขอบเสมอ
    private class BorderFollower : MonoBehaviour
    {
        private RectTransform target;
        private float thickness;
        private RectTransform self;

        public void Init(RectTransform t, float th)
        {
            target = t;
            thickness = th;
            self = (RectTransform)transform;
            target.anchoredPosition = Vector2.zero;
        }

        private void LateUpdate()
        {
            if (target == null) return;
            self.sizeDelta = target.sizeDelta + Vector2.one * thickness * 2f;
        }
    }
}
