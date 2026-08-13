using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ShopItemSlotUI : MonoBehaviour
{
    public Image itemIcon;
    public TextMeshProUGUI itemNameText;
    public TextMeshProUGUI priceText;
    public Button buyButton;
    public GameObject soldOutMark; // Dấu "Đã sở hữu"

    // --- BIẾN ẨN ĐỂ LƯU THÔNG TIN LỌC (FILTER) ---
    [HideInInspector] public ShopItemType itemType;
    [HideInInspector] public AccessoryType accessoryType;
    [HideInInspector] public string itemSearchName;

    private ShopItem currentItem;
    private ShopUIManager shopManager;

    public void SetupSlot(ShopItem item, ShopUIManager manager)
    {
        currentItem = item;
        shopManager = manager;

        itemType = item.itemType;
        itemSearchName = item.ItemName.ToLower();

        if (item.itemType == ShopItemType.Accessory && item.accessoryData != null)
        {
            accessoryType = item.accessoryData.accessoryType;
        }

        if (itemNameText != null) itemNameText.text = item.ItemName;
        if (priceText != null) priceText.text = item.price.ToString("N0") + " Vàng";

        // Cập nhật Icon hiển thị
        if (item.Thumbnail != null)
        {
            itemIcon.sprite = item.Thumbnail;
            itemIcon.color = Color.white;
        }
        else
        {
            itemIcon.sprite = null;
            itemIcon.color = new Color(0.6f, 0.6f, 0.6f, 0.5f); // Ảnh xám mặc định
        }

        // Kiểm tra xem đã sở hữu chưa
        bool isUnlocked = item.IsUnlocked;
        if (soldOutMark != null) soldOutMark.SetActive(isUnlocked);
        if (buyButton != null) buyButton.interactable = !isUnlocked;

        buyButton.onClick.RemoveAllListeners();
        buyButton.onClick.AddListener(() =>
        {
            shopManager.TryBuyItem(currentItem);
        });
    }
}