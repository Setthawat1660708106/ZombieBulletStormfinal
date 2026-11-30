using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState
{
    Playing,
    Paused,
    GameOver,
    Victory
}

// คุมสถานะเกม: เล่นอยู่ / หยุดชั่วคราว (Esc) / แพ้ / ชนะ
// จบเกมแล้วแสดงหน้าสรุปผล + ตารางคะแนน Top 5 มีปุ่ม Play Again และ Main Menu
// คีย์ลัด: Esc/P = Pause, R = เริ่มใหม่ (ตอนจบเกม), M = กลับเมนู (ตอนจบเกม)
public class GameManager : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private WaveManager waveManager;
    [SerializeField] private GameObject endPanel;   // หน้าจบเกมแบบเก่า (ซ่อนไว้ ใช้ GameMenuUI แทน)
    [SerializeField] private TMP_Text resultText;   // ข้อความในหน้าจบเกมแบบเก่า
    [SerializeField] private string mainMenuScene = "Mainmenu";

    private InputAction restartAction;
    private InputAction pauseAction;
    private InputAction menuAction;
    private GameMenuUI menu;
    private OverclockSkill overclock;
    private float elapsed;

    public GameState State { get; private set; } = GameState.Playing;
    public float ElapsedTime => elapsed;
    public int Kills => waveManager != null ? waveManager.Kills : 0;

    private void Awake()
    {
        restartAction = new InputAction("Restart", InputActionType.Button, "<Keyboard>/r");
        menuAction = new InputAction("MainMenu", InputActionType.Button, "<Keyboard>/m");
        pauseAction = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
        pauseAction.AddBinding("<Keyboard>/p");

        menu = gameObject.AddComponent<GameMenuUI>();
        if (player != null) overclock = player.GetComponent<OverclockSkill>();
    }

    private void OnEnable()
    {
        restartAction.Enable();
        menuAction.Enable();
        pauseAction.Enable();
        if (player != null) player.Died += GameOver;
        if (waveManager != null) waveManager.AllWavesCleared += Victory;
    }

    private void OnDisable()
    {
        restartAction.Disable();
        menuAction.Disable();
        pauseAction.Disable();
        if (player != null) player.Died -= GameOver;
        if (waveManager != null) waveManager.AllWavesCleared -= Victory;
    }

    private void Start()
    {
        StartGame();
        AudioManager.PlayMusic("music");
    }

    private void Update()
    {
        if (State == GameState.Playing) elapsed += Time.deltaTime;

        if (pauseAction.WasPressedThisFrame())
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        if (State == GameState.GameOver || State == GameState.Victory)
        {
            if (restartAction.WasPressedThisFrame()) Restart();
            else if (menuAction.WasPressedThisFrame()) GoToMainMenu();
        }
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        State = GameState.Playing;
        elapsed = 0f;
        if (endPanel != null) endPanel.SetActive(false);
        menu.Hide();
    }

    public void Pause()
    {
        if (State != GameState.Playing) return;
        State = GameState.Paused;
        Time.timeScale = 0f;
        SetPlayerControl(false);   // กันยิง/กดสกิลตอนกดปุ่มในเมนู
        AudioManager.Play("click", 0.8f, 0f, 0f);
        menu.ShowPause(Resume, Restart, GoToMainMenu);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        SetPlayerControl(true);
        menu.Hide();
    }

    public void GameOver()
    {
        if (State != GameState.Playing && State != GameState.Paused) return;
        State = GameState.GameOver;
        AudioManager.Play("game_over", 1f, 0f, 0f);
        ShowEnd("GAME OVER", false);
    }

    public void Victory()
    {
        if (State != GameState.Playing) return;
        State = GameState.Victory;
        SetPlayerControl(false);
        AudioManager.Play("victory", 1f, 0f, 0f);
        ShowEnd("YOU WIN!", true);
    }

    private void ShowEnd(string title, bool victory)
    {
        int wave = waveManager != null ? waveManager.CurrentWave : 0;
        var entry = new ScoreEntry { wave = wave, kills = Kills, time = elapsed, victory = victory };
        int rank = HighScores.Submit(entry);

        var sb = new System.Text.StringBuilder();
        sb.Append($"WAVE <color=#E0A82E>{wave}</color>    KILLS <color=#E0A82E>{entry.kills}</color>    TIME <color=#E0A82E>{HighScores.FormatTime(elapsed)}</color>\n");
        if (rank == 0) sb.Append("<color=#7CD65A>NEW BEST!</color>\n");
        else if (rank > 0) sb.Append($"<color=#7CD65A>RANK #{rank + 1}</color>\n");
        else sb.Append("\n");

        sb.Append("\n<size=26><color=#9AA3B5>TOP 5</color></size>\n");
        var list = HighScores.Load();
        for (int i = 0; i < list.Count; i++)
        {
            var s = list[i];
            string line = $"{i + 1}.  WAVE {s.wave}{(s.victory ? " WIN" : "")}   {s.kills} KILLS   {HighScores.FormatTime(s.time)}";
            sb.Append(i == rank ? $"<color=#E0A82E>{line}</color>\n" : $"<size=26>{line}</size>\n");
        }

        Debug.Log($"{title} - wave {wave}, kills {entry.kills}, time {HighScores.FormatTime(elapsed)}");
        if (endPanel != null) endPanel.SetActive(false);
        if (resultText != null) resultText.text = title;
        Time.timeScale = 0f;   // หยุดทุกอย่าง
        menu.ShowEnd(title, sb.ToString(), Restart, GoToMainMenu);
    }

    private void SetPlayerControl(bool on)
    {
        if (player != null && player.Status.Hp > 0) player.enabled = on;
        if (overclock != null) overclock.enabled = on;
    }

    public void Restart()
    {
        Time.timeScale = 1f;   // ต้องคืนค่า ไม่งั้นเกมใหม่จะค้าง
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        if (Application.CanStreamedLevelBeLoaded(mainMenuScene)) SceneManager.LoadScene(mainMenuScene);
        else Debug.LogError($"GameManager: ไม่พบฉาก '{mainMenuScene}' ใน Build Settings");
    }
}
