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
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameSceneName);
    }

    // ปุ่ม OPTIONS
    public void Options()
    {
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
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;   // ใน Editor ให้หยุด Play Mode แทน
#else
        Application.Quit();
#endif
    }
}
