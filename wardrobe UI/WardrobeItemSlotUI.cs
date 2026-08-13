using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class WardrobeItemSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Image thumbnailImage;
    public GameObject lockIcon;
    public Button equipButton;
    public TextMeshProUGUI nameText;

    // --- BIẾN ẨN ĐỂ LƯU THÔNG TIN LỌC (FILTER) ---
    [HideInInspector] public bool isSkinSlot;
    [HideInInspector] public AccessoryType accessoryType;
    [HideInInspector] public string itemSearchName;
    [HideInInspector] public bool isUnlockedItem;

    private WardrobeUIManager uiManager;
    private string itemHoverName;
    private string itemHoverDesc;
    private Sprite itemHoverIcon;

    // --- SETUP CHO DẠNG PHỤ KIỆN ---
    public void SetupAccessorySlot(AccessoryItemData data, WardrobeUIManager manager)
    {
        uiManager = manager;
        itemHoverName = data.itemName;
        itemHoverDesc = data.description;
        itemHoverIcon = data.thumbnail;

        // Lưu thông tin để Search
        isSkinSlot = false;
        accessoryType = data.accessoryType;
        itemSearchName = data.itemName.ToLower();
        isUnlockedItem = data.isUnlocked;

        if (nameText != null) nameText.text = data.itemName;
        if (data.thumbnail != null) { thumbnailImage.sprite = data.thumbnail; thumbnailImage.color = Color.white; }
        else { thumbnailImage.sprite = null; thumbnailImage.color = new Color(0.6f, 0.6f, 0.6f, 0.5f); }

        if (data.isUnlocked)
        {
            if (lockIcon != null) lockIcon.SetActive(false);
            equipButton.interactable = true;
        }
        else
        {
            if (lockIcon != null) lockIcon.SetActive(true);
            equipButton.interactable = false;
            thumbnailImage.color = new Color(0.2f, 0.2f, 0.2f, 1f);
            itemHoverDesc += $"\n<color=red>Khóa: {data.unlockCondition}</color>";
        }

        equipButton.onClick.RemoveAllListeners();
        equipButton.onClick.AddListener(() => { uiManager.EquipAccessory(data.name); });
    }

    // --- SETUP CHO DẠNG SKIN ---
    public void SetupSkinSlot(CharacterSkinData skinData, WardrobeUIManager manager)
    {
        uiManager = manager;
        itemHoverName = skinData.skinName;
        itemHoverDesc = "Trang phục nhân vật cơ bản.";
        itemHoverIcon = null;

        // Lưu thông tin để Search
        isSkinSlot = true;
        itemSearchName = skinData.skinName.ToLower();
        isUnlockedItem = true; // Skin mặc định mở

        if (nameText != null) nameText.text = skinData.skinName;
        if (lockIcon != null) lockIcon.SetActive(false);
        thumbnailImage.sprite = null;
        thumbnailImage.color = new Color(0.8f, 0.8f, 0.8f, 0.8f);

        equipButton.interactable = true;
        equipButton.onClick.RemoveAllListeners();
        equipButton.onClick.AddListener(() => { uiManager.ChangeSkin(skinData.skinID); });
    }

    public void OnPointerEnter(PointerEventData eventData) { if (uiManager != null) uiManager.ShowTooltip(itemHoverName, itemHoverDesc, itemHoverIcon); }
    public void OnPointerExit(PointerEventData eventData) { if (uiManager != null) uiManager.HideTooltip(); }
}