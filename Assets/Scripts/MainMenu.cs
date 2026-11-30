using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// หน้า Main Menu: ปุ่ม PLAY / OPTIONS / QUIT ในฉาก Mainmenu เรียกเมธอดในคลาสนี้ (ผูกไว้ใน Button > On Click แล้ว)
public class MainMenu : MonoBehaviour
{
    [Tooltip("ชื่อฉากเกม ต้องตรงกับชื่อใน File > Build Profiles / Build Settings")]
    [SerializeField] private string gameSceneName = "Game";

    [Tooltip("Panel ตั้งค่า (ไม่บังคับ) ถ้าว่างไว้ ปุ่ม OPTIONS จะแค่เขียนข้อความใน Console")]
    [SerializeField] private GameObject optionsPanel;

    [Tooltip("กด Enter หรือ Space เพื่อเริ่มเกมได้ด้วย")]
    [SerializeField] private bool allowKeyboardStart = true;

    private bool isLoading;

    private void Start()
    {
        Time.timeScale = 1f;   // กันเกมค้าง ถ้าออกมาจากหน้า Game Over ที่หยุดเวลาไว้
        if (optionsPanel != null) optionsPanel.SetActive(false);
        AudioManager.PlayMusic("music");
        ShowBestScore();
    }

    // แสดงสถิติดีที่สุดที่มุมล่างของหน้าเมนู
    private void ShowBestScore()
    {
        ScoreEntry best = HighScores.Best();
        if (best == null) return;

        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        var go = new GameObject("BestScoreText", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        var text = go.AddComponent<TextMeshProUGUI>();
        text.text = $"BEST:  WAVE {best.wave}{(best.victory ? " (WIN)" : "")}   {best.kills} KILLS   {HighScores.FormatTime(best.time)}";
        text.fontSize = 32;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.95f, 0.85f, 0.4f);
        text.outlineWidth = 0.25f;
        text.outlineColor = new Color32(10, 10, 14, 255);
        text.raycastTarget = false;

        var rt = text.rectTransform;
        rt.anchorMin = new Vector2(0, 0);
        rt.anchorMax = new Vector2(1, 0);
        rt.pivot = new Vector2(0.5f, 0);
        rt.anchoredPosition = new Vector2(0, 40);
        rt.sizeDelta = new Vector2(0, 60);
    }

    private void Update()
    {
        if (!allowKeyboardStart || Keyboard.current == null) return;
        if (optionsPanel != null && optionsPanel.activeSelf) return;

        if (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
            PlayGame();
    }

    // ปุ่ม PLAY
    public void PlayGame()
    {
        if (isLoading) return;

        if (!Application.CanStreamedLevelBeLoaded(gameSceneName))
        {
            Debug.LogError($"MainMenu: ไม่พบฉาก '{gameSceneName}' ใน Build Settings ให้เพิ่มฉากนี้ใน File > Build Profiles (Scene List)");
            return;
        }

        isLoading = true;
        AudioManager.Play("click", 0.8f, 0f, 0f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    // ปุ่ม OPTIONS
    public void Options()
    {
        AudioManager.Play("click", 0.8f, 0f, 0f);
        if (optionsPanel != null)
            optionsPanel.SetActive(!optionsPanel.activeSelf);
        else
            Debug.Log("MainMenu: ยังไม่มีหน้า Options (ลาก Panel ใส่ช่อง Options Panel ได้)");
    }

    // ปุ่ม BACK ใน Panel ตั้งค่า (ถ้ามี)
    public void CloseOptions()
    {
        if (optionsPanel != null) optionsPanel.SetActive(false);
    }

    // ปุ่ม QUIT
    public void QuitGame()
    {
        Debug.Log("MainMenu: Quit");
        AudioManager.Play("click", 0.8f, 0f, 0f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // ใน Editor ให้หยุด Play Mode แทน
#else
        Application.Quit();
#endif
    }
}
