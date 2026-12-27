using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class StoreCardItemUI : MonoBehaviour
{
    [SerializeField] private Image iconImage;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private TMP_Text badgeText;
    [SerializeField] private Button button;

    public void Bind(string title, string price, string badge, Sprite icon, UnityAction onClick)
    {
        if (nameText != null) nameText.text = title;
        if (priceText != null) priceText.text = price;
        if (badgeText != null) badgeText.text = badge;

        if (iconImage != null)
        {
            iconImage.sprite = icon;
            iconImage.enabled = icon != null;
        }

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(onClick);
        }
    }
}
