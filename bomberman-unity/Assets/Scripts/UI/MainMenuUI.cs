using UnityEngine;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject playPanel;
    [SerializeField] private GameObject onlinePanel;
    [SerializeField] private GameObject settingsPanel; // Maybe Scene

    [Header("Buttons")]
    [Tooltip("Main Menu")]
    [SerializeField] private Button playButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    [Tooltip("Play Menu")]
    [SerializeField] private Button localButton;
    [SerializeField] private Button onlineButton;
    [Tooltip("Online Menu")]
    [SerializeField] private Button createLobbyButton;
    [SerializeField] private Button joinLobbyButton;

    private void Start()
    {
        mainMenuPanel.SetActive(true);
        playPanel.SetActive(false);
        onlinePanel.SetActive(false);

        playButton.onClick.AddListener(() => TogglePanel(playPanel));
        onlineButton.onClick.AddListener(() => TogglePanel(onlinePanel));
    }

    private void TogglePanel(GameObject panelToShow)
    {
        panelToShow.SetActive(!panelToShow.activeSelf);
    }


}
