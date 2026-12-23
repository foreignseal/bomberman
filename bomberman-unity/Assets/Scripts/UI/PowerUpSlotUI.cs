using UnityEngine;
using UnityEngine.UI;

public class PowerUpSlotUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private Image timerBar;

    private void Awake()
    {
        Clear();
    }

    public void Set(Sprite sprite, Color tint, float remainingRatio)
    {
        if (iconImage != null)
        {
            iconImage.gameObject.SetActive(true);
            if (sprite != null) iconImage.sprite = sprite;
            iconImage.color = tint;
        }

        if (timerBar != null)
        {
            timerBar.gameObject.SetActive(true);
            timerBar.fillAmount = Mathf.Clamp01(remainingRatio);
        }
    }

    // Hide children instead of the slot root so the layout group keeps all 5 squares aligned
    public void Clear()
    {
        if (iconImage != null) iconImage.gameObject.SetActive(false);
        if (timerBar != null) timerBar.gameObject.SetActive(false);
    }
}
