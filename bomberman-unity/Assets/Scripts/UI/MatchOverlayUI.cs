using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pure UI view for Pause and Game Over screens — driven by LocalGameController now, OnlineGameController later
public class MatchOverlayUI : MonoBehaviour
{
    [Header("Pause Panel")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private TMP_Text pauseInfoText;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button pauseMainMenuButton;

    [Header("Game Over Panel")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text resultTitleText;
    [SerializeField] private TMP_Text scoresSummaryText;
    [SerializeField] private Button rematchButton;
    [SerializeField] private Button gameOverMainMenuButton;

    public event Action ResumeClicked;
    public event Action RestartClicked;
    public event Action RematchClicked;
    public event Action MainMenuClicked;

    private string _lastPauseInfo;

    private void Awake()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(HandleResume);
        if (restartButton != null) restartButton.onClick.AddListener(HandleRestart);
        if (pauseMainMenuButton != null) pauseMainMenuButton.onClick.AddListener(HandleMainMenu);

        if (rematchButton != null) rematchButton.onClick.AddListener(HandleRematch);
        if (gameOverMainMenuButton != null) gameOverMainMenuButton.onClick.AddListener(HandleMainMenu);

        HideAll();
    }

    private void OnDestroy()
    {
        if (resumeButton != null) resumeButton.onClick.RemoveListener(HandleResume);
        if (restartButton != null) restartButton.onClick.RemoveListener(HandleRestart);
        if (pauseMainMenuButton != null) pauseMainMenuButton.onClick.RemoveListener(HandleMainMenu);

        if (rematchButton != null) rematchButton.onClick.RemoveListener(HandleRematch);
        if (gameOverMainMenuButton != null) gameOverMainMenuButton.onClick.RemoveListener(HandleMainMenu);
    }

    // canResume / canRestart let online mode hide controls when a non-host or other player paused
    public void ShowPause(string infoText = null, bool canResume = true, bool canRestart = true)
    {
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(true);

        if (resumeButton != null) resumeButton.gameObject.SetActive(canResume);
        if (restartButton != null) restartButton.gameObject.SetActive(canRestart);

        _lastPauseInfo = null;
        SetPauseInfo(infoText);
    }

    public void SetPauseInfo(string infoText)
    {
        if (pauseInfoText == null || infoText == null) return;
        if (infoText == _lastPauseInfo) return;

        _lastPauseInfo = infoText;
        pauseInfoText.text = infoText;
    }

    // canRematch lets online mode hide Rematch for clients while keeping it for the host
    public void ShowGameOver(string title, string scoresSummary = null, bool canRematch = true)
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(true);

        if (resultTitleText != null) resultTitleText.text = title;
        if (scoresSummaryText != null && scoresSummary != null) scoresSummaryText.text = scoresSummary;
        if (rematchButton != null) rematchButton.gameObject.SetActive(canRematch);
    }

    public void HideAll()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    // Button handlers
    private void HandleResume() => ResumeClicked?.Invoke();
    private void HandleRestart() => RestartClicked?.Invoke();
    private void HandleRematch() => RematchClicked?.Invoke();
    private void HandleMainMenu() => MainMenuClicked?.Invoke();
}
