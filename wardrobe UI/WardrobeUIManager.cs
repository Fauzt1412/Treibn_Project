using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Mirror;

public class WardrobeUIManager : MonoBehaviour
{
    public static WardrobeUIManager Instance { get; private set; }

    [Header("--- UI Panel Main ---")]
    public GameObject wardrobePanel;

    [Header("--- UI References ---")]
    public GameObject itemSlotPrefab;
    public Transform contentPanel;
    public TextMeshProUGUI countText;
    public TMP_InputField searchInput;
    public TMP_Dropdown categoryDropdown;

    [Header("--- Tooltip Panel ---")]
    public GameObject tooltipPanel;
    public TextMeshProUGUI tooltipName;
    public TextMeshProUGUI tooltipDesc;
    public Image tooltipImage;

    private PlayerWardrobe targetWardrobe;
    private List<WardrobeItemSlotUI> activeSlots = new List<WardrobeItemSlotUI>();

    // 🛠️ HYBRID: Nhận diện Offline
    private bool IsOffline => !NetworkServer.active && !NetworkClient.active;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (wardrobePanel != null) wardrobePanel.SetActive(false);
    }

    private void Start()
    {
        if (searchInput != null) searchInput.onValueChanged.AddListener(delegate { ApplyFilter(); });
        if (categoryDropdown != null) categoryDropdown.onValueChanged.AddListener(delegate { ApplyFilter(); });
        HideTooltip();
    }

    public bool IsMenuOpen() { return wardrobePanel != null && wardrobePanel.activeSelf; }

    public void ToggleMenu(PlayerWardrobe playerWardrobe = null)
    {
        if (IsMenuOpen()) CloseMenu();
        else OpenMenu(playerWardrobe);
    }

    public void OpenMenu(PlayerWardrobe playerWardrobe = null)
    {
        // 1. 🛠️ Lấy luôn target do WardrobeTrigger truyền vào (đã được kiểm tra kỹ)
        if (playerWardrobe != null)
        {
            targetWardrobe = playerWardrobe;
        }
        else
        {
            // FALLBACK: Đề phòng trường hợp gọi OpenMenu() từ một nút UI khác không truyền biến
            if (IsOffline && PlayerMovement.LocalInstance != null)
            {
                targetWardrobe = PlayerMovement.LocalInstance.GetComponent<PlayerWardrobe>();
            }
            else if (!IsOffline && NetworkClient.localPlayer != null)
            {
                targetWardrobe = NetworkClient.localPlayer.GetComponent<PlayerWardrobe>();
            }
        }

        if (targetWardrobe == null)
        {
            Debug.LogError("💀 [WardrobeUI] Không tìm thấy PlayerWardrobe của Local Player!");
            return;
        }

        // 2. Tạo lại danh sách ô UI chuẩn 100% theo Nhân Vật của máy này
        BuildUIForTargetPlayer();

        // 3. Bật Menu
        if (wardrobePanel != null) wardrobePanel.SetActive(true);

        // 4. Ép Canvas & Grid Layout tính toán lại kích thước vị trí ngay tức thì
        ApplyFilter();
        RebuildLayoutImmediate();
    }

    public void CloseMenu()
    {
        if (wardrobePanel != null) wardrobePanel.SetActive(false);
        HideTooltip();
    }

    public void RefreshUI()
    {
        // Khi mua đồ xong, load lại toàn bộ UI để cập nhật ổ khóa (Unlocked)
        if (targetWardrobe != null)
        {
            BuildUIForTargetPlayer();
            ApplyFilter();
        }
    }

    // ===============================================
    // NẠP VÀ TẠO DỮ LIỆU UI CHUẨN CHO TỪNG PLAYER
    // ===============================================
    private void BuildUIForTargetPlayer()
    {
        if (targetWardrobe == null || contentPanel == null || itemSlotPrefab == null) return;

        foreach (Transform child in contentPanel)
        {
            Destroy(child.gameObject);
        }
        activeSlots.Clear();

        // 1. Tạo ô cho Skins
        foreach (var skin in targetWardrobe.availableSkins)
        {
            GameObject slotGO = Instantiate(itemSlotPrefab, contentPanel, false);

            slotGO.transform.localScale = Vector3.one;
            slotGO.transform.localPosition = new Vector3(slotGO.transform.localPosition.x, slotGO.transform.localPosition.y, 0);

            WardrobeItemSlotUI slotUI = slotGO.GetComponent<WardrobeItemSlotUI>();
            if (slotUI != null)
            {
                slotUI.SetupSkinSlot(skin, this);
                activeSlots.Add(slotUI);
            }
        }

        // 2. Tạo ô cho Phụ kiện
        foreach (var item in targetWardrobe.accessoryDatabase)
        {
            if (item == null) continue;

            GameObject slotGO = Instantiate(itemSlotPrefab, contentPanel, false);

            slotGO.transform.localScale = Vector3.one;
            slotGO.transform.localPosition = new Vector3(slotGO.transform.localPosition.x, slotGO.transform.localPosition.y, 0);

            WardrobeItemSlotUI slotUI = slotGO.GetComponent<WardrobeItemSlotUI>();
            if (slotUI != null)
            {
                slotUI.SetupAccessorySlot(item, this);
                activeSlots.Add(slotUI);
            }
        }
    }

    // ===============================================
    // BỘ LỌC SEARCH VÀ CATEGORIES
    // ===============================================
    public void ApplyFilter()
    {
        if (activeSlots == null || activeSlots.Count == 0) return;

        string searchText = searchInput != null ? searchInput.text.ToLower() : "";
        int filterIndex = categoryDropdown != null ? categoryDropdown.value : 0;

        int totalCount = 0;
        int unlockedCount = 0;

        foreach (var slot in activeSlots)
        {
            if (slot == null) continue;

            bool showThisSlot = false;

            if (slot.isSkinSlot)
            {
                bool matchFilter = (filterIndex == 0 || filterIndex == 1);
                bool matchSearch = string.IsNullOrEmpty(searchText) || slot.itemSearchName.Contains(searchText);
                showThisSlot = matchFilter && matchSearch;
            }
            else
            {
                bool matchFilter = (filterIndex == 0) || ((int)slot.accessoryType == filterIndex - 2);
                bool matchSearch = string.IsNullOrEmpty(searchText) || slot.itemSearchName.Contains(searchText);
                showThisSlot = matchFilter && matchSearch;
            }

            slot.gameObject.SetActive(showThisSlot);

            if (showThisSlot)
            {
                totalCount++;
                if (slot.isUnlockedItem) unlockedCount++;
            }
        }

        if (countText != null) countText.text = $"{unlockedCount}/{totalCount}";

        RebuildLayoutImmediate();
    }

    // ===============================================
    // BÚA TẠ: ÉP GRID LAYOUT XẾP THẲNG HÀNG TỨC THÌ
    // ===============================================
    private void RebuildLayoutImmediate()
    {
        Canvas.ForceUpdateCanvases();
        if (contentPanel != null)
        {
            RectTransform rect = contentPanel.GetComponent<RectTransform>();
            if (rect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            }
        }
    }

    // --- CÁC HÀM TRUYỀN LỆNH ---
    public void EquipAccessory(string accessoryName)
    {
        if (targetWardrobe != null) targetWardrobe.RequestEquipAccessory(accessoryName);
    }

    public void ChangeSkin(int skinID)
    {
        if (targetWardrobe != null) targetWardrobe.ChangeCloth(skinID);
    }

    // --- TOOLTIP ---
    public void ShowTooltip(string name, string desc, Sprite icon)
    {
        if (tooltipPanel == null) return;
        tooltipPanel.SetActive(true);
        if (tooltipName != null) tooltipName.text = name;
        if (tooltipDesc != null) tooltipDesc.text = desc;
        if (tooltipImage != null)
        {
            if (icon != null) { tooltipImage.sprite = icon; tooltipImage.color = Color.white; }
            else { tooltipImage.sprite = null; tooltipImage.color = new Color(0, 0, 0, 0); }
        }
    }

    public void HideTooltip()
    {
        if (tooltipPanel != null) tooltipPanel.SetActive(false);
    }
}