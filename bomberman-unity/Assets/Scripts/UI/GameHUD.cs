using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Bomberman.Engine;

// Lightweight payload so GameHUD works for both local BombermanCore and future online state
public readonly struct PowerUpSlotData
{
    public PowerType Type { get; }
    public float RemainingRatio { get; }

    public PowerUpSlotData(PowerType type, float remainingRatio)
    {
        Type = type;
        RemainingRatio = remainingRatio;
    }
}

public class GameHUD : MonoBehaviour
{
    [Serializable]
    public class PlayerPowerUpRow
    {
        public GameObject container;
        public PowerUpSlotUI[] slots;
    }

    [Header("HUD Texts")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text[] playerScoreTexts;

    [Header("Active Power-Ups")]
    [SerializeField] private PowerUpVisuals powerUpVisuals;
    [SerializeField] private PlayerPowerUpRow[] playerPowerUpRows;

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

    // Fills slots left-to-right (oldest first) and clears the rest so expired ones shift automatically
    public void SetActivePowerUps(int playerIndex, IReadOnlyList<PowerUpSlotData> activePowerUps)
    {
        if (playerPowerUpRows == null || playerIndex < 0 || playerIndex >= playerPowerUpRows.Length) return;

        PowerUpSlotUI[] slots = playerPowerUpRows[playerIndex]?.slots;
        if (slots == null) return;

        int activeCount = activePowerUps != null ? activePowerUps.Count : 0;

        for (int i = 0; i < slots.Length; i++)
        {
            PowerUpSlotUI slot = slots[i];
            if (slot == null) continue;

            if (i < activeCount)
            {
                PowerUpSlotData data = activePowerUps[i];
                Sprite sprite = null;
                Color tint = Color.white;

                if (powerUpVisuals != null)
                {
                    powerUpVisuals.TryGet(data.Type, out sprite, out tint);
                }

                slot.Set(sprite, tint, data.RemainingRatio);
            }
            else
            {
                slot.Clear();
            }
        }
    }

    // Local 2P shows both rows; online can hide unused ones or show just the local player
    // **Renamed from SetActiveScoreSlots so it toggles both scores and power-up rows together**
    public void SetActivePlayerSlots(int count)
    {
        if (playerScoreTexts != null)
        {
            for (int i = 0; i < playerScoreTexts.Length; i++)
            {
                if (playerScoreTexts[i] != null)
                {
                    playerScoreTexts[i].gameObject.SetActive(i < count);
                }
            }
        }

        if (playerPowerUpRows != null)
        {
            for (int i = 0; i < playerPowerUpRows.Length; i++)
            {
                GameObject container = playerPowerUpRows[i]?.container;
                if (container != null)
                {
                    container.SetActive(i < count);
                }
            }
        }
    }

    // Clears cached values and slots so a restarted match always redraws fresh
    public void ResetDisplay()
    {
        _lastSeconds = -1;
        EnsureScoreCache();
        for (int i = 0; i < _lastScores.Length; i++)
        {
            _lastScores[i] = int.MinValue;
        }

        if (playerPowerUpRows == null) return;
        for (int i = 0; i < playerPowerUpRows.Length; i++)
        {
            SetActivePowerUps(i, null);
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
