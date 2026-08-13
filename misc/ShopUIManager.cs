using System.Collections.Generic;
using UnityEngine;
using Mirror; // ĐÃ ĐỔI SANG MIRROR
using TMPro;
using UnityEngine.UI;

// Enum phân loại mặt hàng trong Shop
public enum ShopItemType
{
    Accessory, // Phụ kiện (Mũ, Kính, Balo...)
    Skin       // Trang phục / Màu da cơ bản
}

[System.Serializable]
public class ShopItem
{
    [Tooltip("Chọn loại mặt hàng: Phụ kiện hoặc Skin")]
    public ShopItemType itemType = ShopItemType.Accessory;

    [Header("--- Nếu là Phụ Kiện ---")]
    public AccessoryItemData accessoryData;

    [Header("--- Nếu là Skin ---")]
    public CharacterSkinData skinData;
    public Sprite skinPreviewIcon; // Icon xem trước cho Skin
    public bool isSkinUnlocked = false; // Trạng thái mở khóa riêng cho Skin

    [Header("--- Giá Bán ---")]
    public int price;

    // --- CÁC HÀM TIỆN ÍCH TỰ ĐỘNG ĐỌC DỮ LIỆU ---
    public string ItemName
    {
        get
        {
            if (itemType == ShopItemType.Accessory)
                return accessoryData != null ? accessoryData.itemName : "Phụ kiện chưa gán";
            else
                return !string.IsNullOrEmpty(skinData.skinName) ? skinData.skinName : "Skin chưa gán";
        }
    }

    public Sprite Thumbnail
    {
        get
        {
            if (itemType == ShopItemType.Accessory)
                return accessoryData != null ? accessoryData.thumbnail : null;
            else
                return skinPreviewIcon;
        }
    }

    public bool IsUnlocked
    {
        get
        {
            if (itemType == ShopItemType.Accessory)
                return accessoryData != null && accessoryData.isUnlocked;
            else
                return isSkinUnlocked;
        }
        set
        {
            if (itemType == ShopItemType.Accessory && accessoryData != null)
                accessoryData.isUnlocked = value;
            else if (itemType == ShopItemType.Skin)
                isSkinUnlocked = value;
        }
    }
}

public class ShopUIManager : MonoBehaviour
{
    public static ShopUIManager Instance { get; private set; }

    [Header("--- UI References ---")]
    public GameObject shopPanel;
    public Transform shopContentPanel;
    public GameObject shopSlotPrefab;

    [Header("--- Filters ---")]
    public TMP_InputField searchInput;
    public TMP_Dropdown categoryDropdown;

    private List<ShopItem> currentShopItems = new List<ShopItem>();
    private List<ShopItemSlotUI> activeSlots = new List<ShopItemSlotUI>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (shopPanel != null) shopPanel.SetActive(false);
    }

    private void Start()
    {
        if (searchInput != null) searchInput.onValueChanged.AddListener(delegate { ApplyFilter(); });
        if (categoryDropdown != null) categoryDropdown.onValueChanged.AddListener(delegate { ApplyFilter(); });
    }

    public void OpenShop(List<ShopItem> items)
    {
        currentShopItems = items;
        if (shopPanel != null) shopPanel.SetActive(true);
        RefreshShopUI();
    }

    public void CloseShop()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
    }

    public void RefreshShopUI()
    {
        foreach (Transform child in shopContentPanel)
        {
            Destroy(child.gameObject);
        }
        activeSlots.Clear();

        foreach (var item in currentShopItems)
        {
            GameObject slotGO = Instantiate(shopSlotPrefab, shopContentPanel, false);
            slotGO.transform.localScale = Vector3.one;
            slotGO.transform.localPosition = new Vector3(slotGO.transform.localPosition.x, slotGO.transform.localPosition.y, 0);

            ShopItemSlotUI slotUI = slotGO.GetComponent<ShopItemSlotUI>();
            if (slotUI != null)
            {
                slotUI.SetupSlot(item, this);
                activeSlots.Add(slotUI);
            }
        }

        ApplyFilter();
    }

    // ===============================================
    // BỘ LỌC SEARCH VÀ CATEGORIES (HỖ TRỢ CẢ SKIN)
    // ===============================================
    public void ApplyFilter()
    {
        if (activeSlots == null || activeSlots.Count == 0) return;

        string searchText = searchInput != null ? searchInput.text.ToLower() : "";
        int filterIndex = categoryDropdown != null ? categoryDropdown.value : 0;

        foreach (var slot in activeSlots)
        {
            if (slot == null) continue;

            bool matchFilter = false;

            if (filterIndex == 0)
            {
                matchFilter = true;
            }
            else if (filterIndex == 1)
            {
                matchFilter = (slot.itemType == ShopItemType.Skin);
            }
            else
            {
                matchFilter = (slot.itemType == ShopItemType.Accessory) && ((int)slot.accessoryType == filterIndex - 2);
            }

            bool matchSearch = string.IsNullOrEmpty(searchText) || slot.itemSearchName.Contains(searchText);

            slot.gameObject.SetActive(matchFilter && matchSearch);
        }

        RebuildLayoutImmediate();
    }

    private void RebuildLayoutImmediate()
    {
        Canvas.ForceUpdateCanvases();
        if (shopContentPanel != null)
        {
            RectTransform rect = shopContentPanel.GetComponent<RectTransform>();
            if (rect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
        }
    }

    // ===============================================
    // HỆ THỐNG MUA BÁN (CẬP NHẬT CHO MIRROR)
    // ===============================================
    public void TryBuyItem(ShopItem item)
    {
        PlayerCurrency localCurrency = FindLocalPlayerCurrency();

        if (localCurrency == null)
        {
            Debug.LogError("❌ Không tìm thấy ví tiền PlayerCurrency!");
            return;
        }

        // Trong Mirror, gọi trực tiếp localCurrency.coins thay vì coins.Value
        if (localCurrency.coins >= item.price)
        {
            // Gọi Command trừ tiền trên Server
            localCurrency.CmdSpendCoins(item.price);

            // Đánh dấu đã mở khóa (Áp dụng cho cả Skin & Phụ kiện)
            item.IsUnlocked = true;

            Debug.Log($"✅ Mua thành công {item.ItemName}!");

            RefreshShopUI();
            if (WardrobeUIManager.Instance != null)
            {
                WardrobeUIManager.Instance.RefreshUI();
            }
        }
        else
        {
            Debug.LogWarning("⚠️ Không đủ tiền để mua món đồ này!");
        }
    }

    private PlayerCurrency FindLocalPlayerCurrency()
    {
        // 🔥 ĐỘC CHIÊU MIRROR: Tìm Local Player siêu nhanh và an toàn
        if (NetworkClient.localPlayer != null)
        {
            return NetworkClient.localPlayer.GetComponent<PlayerCurrency>();
        }
        return null;
    }
}