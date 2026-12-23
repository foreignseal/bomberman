using TMPro;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    [Header("HUD Texts")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text[] playerScoreTexts;

    // Cached values so we don't rebuild TMP strings when nothing changed
    private int _lastSeconds = -1;
    private int[] _lastScores;

    private void Awake()
    {
        EnsureScoreCache();
    }

    // Formats seconds as MM:SS and skips updating if the second hasn't changed
    public void SetTimer(int totalSeconds)
    {
        if (timerText == null) return;

        int clamped = Mathf.Max(0, totalSeconds);
        if (clamped == _lastSeconds) return;
        _lastSeconds = clamped;

        int minutes = clamped / 60;
        int seconds = clamped % 60;
        timerText.text = $"{minutes:00}:{seconds:00}";
    }

    // Index matches player order (0 = P1, 1 = P2, etc.)
    public void SetScore(int playerIndex, int score)
    {
        if (playerScoreTexts == null || playerIndex < 0 || playerIndex >= playerScoreTexts.Length) return;

        EnsureScoreCache();
        if (_lastScores[playerIndex] == score) return;
        _lastScores[playerIndex] = score;

        TMP_Text label = playerScoreTexts[playerIndex];
        if (label != null)
        {
            label.text = score.ToString();
        }
    }

    // Local 2P shows both slots; online can hide unused ones or show just the local player
    public void SetActiveScoreSlots(int count)
    {
        if (playerScoreTexts == null) return;

        for (int i = 0; i < playerScoreTexts.Length; i++)
        {
            if (playerScoreTexts[i] != null)
            {
                playerScoreTexts[i].gameObject.SetActive(i < count);
            }
        }
    }

    // Clears cached values so a restarted match always redraws 0s and the start time
    public void ResetDisplay()
    {
        _lastSeconds = -1;
        EnsureScoreCache();
        for (int i = 0; i < _lastScores.Length; i++)
        {
            _lastScores[i] = int.MinValue;
        }
    }

    // Sizes the cache to match playerScoreTexts (safe even if called before Awake)
    private void EnsureScoreCache()
    {
        int len = playerScoreTexts != null ? playerScoreTexts.Length : 0;
        if (_lastScores != null && _lastScores.Length == len) return;

        _lastScores = new int[len];
        for (int i = 0; i < len; i++)
        {
            _lastScores[i] = int.MinValue;
        }
    }
}
