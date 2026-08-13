using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D.Animation;
using Mirror;

[System.Serializable]
public struct CharacterSkinData
{
    public int skinID;
    public string skinName;
    public SpriteLibraryAsset skinAsset;
}

public class PlayerWardrobe : NetworkBehaviour
{
    private SpriteLibrary spriteLibrary;
    private Animator anim;
    private SpriteRenderer mainSr;

    [Header("--- Character Skins List ---")]
    public List<CharacterSkinData> availableSkins = new List<CharacterSkinData>();

    [Header("--- Accessory Database ---")]
    public List<AccessoryItemData> accessoryDatabase = new List<AccessoryItemData>();

    [Header("--- Accessory Slots ---")]
    public AccessorySlot[] accessorySlots;

    [SyncVar(hook = nameof(OnClothIDChanged))]
    private int netClothID = 0;

    // Danh sách mạng của Mirror (Chỉ cho phép dùng khi Online)
    public readonly SyncList<int> netEquippedIndices = new SyncList<int>();

    // 🛠️ DANH SÁCH LOCAL (Dùng đóng thế khi test Offline)
    private List<int> offlineEquippedIndices = new List<int>();

    // Nhận diện Offline
    private bool IsOffline => !NetworkServer.active && !NetworkClient.active;

    private void Awake()
    {
        spriteLibrary = GetComponent<SpriteLibrary>();
        anim = GetComponent<Animator>();
        mainSr = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        if (IsOffline)
        {
            ApplyClothSkin(netClothID);
            UpdateAllEquippedAccessories();
        }
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        netEquippedIndices.Callback += OnEquippedIndicesChanged;

        ApplyClothSkin(netClothID);
        UpdateAllEquippedAccessories();
    }

    public override void OnStopClient()
    {
        base.OnStopClient();
        netEquippedIndices.Callback -= OnEquippedIndicesChanged;
    }

    // ==========================================
    // --- HỆ THỐNG MẶC CHỒNG ĐỒ (STACKING) ---
    // ==========================================

    public void RequestEquipAccessory(string accessoryName)
    {
        bool hasAuthority = IsOffline || isOwned;
        if (!hasAuthority) return;

        if (IsOffline)
        {
            ProcessEquipAccessory(accessoryName);
        }
        else
        {
            CmdRequestEquipAccessory(accessoryName);
        }
    }

    [Command]
    private void CmdRequestEquipAccessory(string accessoryName)
    {
        ProcessEquipAccessory(accessoryName);
    }

    // 🛠️ TÁCH LUỒNG DANH SÁCH: Tránh đụng vào SyncList khi Offline
    private void ProcessEquipAccessory(string accessoryName)
    {
        int index = accessoryDatabase.FindIndex(x => x.name == accessoryName);

        if (index != -1)
        {
            if (IsOffline)
            {
                // 🟢 LUỒNG OFFLINE: Thêm/Xóa vào List bình thường
                if (offlineEquippedIndices.Contains(index))
                {
                    offlineEquippedIndices.Remove(index);
                    Debug.Log($"[Offline] Đã CỞI món: {accessoryName}");
                }
                else
                {
                    offlineEquippedIndices.Add(index);
                    Debug.Log($"[Offline] Đã MẶC CHỒNG món: {accessoryName}");
                }
                UpdateAllEquippedAccessories(); // Tự cập nhật đồ ngay
            }
            else
            {
                // 🔵 LUỒNG ONLINE: Thêm/Xóa vào SyncList (Hook sẽ tự lo việc đổi đồ)
                if (netEquippedIndices.Contains(index))
                {
                    netEquippedIndices.Remove(index);
                    Debug.Log($"[Server] Đã CỞI món: {accessoryName}");
                }
                else
                {
                    netEquippedIndices.Add(index);
                    Debug.Log($"[Server] Đã MẶC CHỒNG món: {accessoryName}");
                }
            }
        }
        else
        {
            Debug.LogWarning($"Không tìm thấy '{accessoryName}' trong accessoryDatabase!");
        }
    }

    private void OnEquippedIndicesChanged(SyncList<int>.Operation op, int itemIndex, int oldItem, int newItem)
    {
        UpdateAllEquippedAccessories();
    }

    private void UpdateAllEquippedAccessories()
    {
        foreach (var slot in accessorySlots)
        {
            if (slot != null) slot.ClearSlot();
        }

        List<AccessorySlot> usedSlots = new List<AccessorySlot>();

        // 🛠️ KIỂM TRA: Đọc từ List đóng thế nếu đang Offline, đọc từ SyncList nếu đang Online
        IEnumerable<int> indicesToRead = IsOffline ? offlineEquippedIndices : (IEnumerable<int>)netEquippedIndices;

        foreach (int index in indicesToRead)
        {
            if (index >= 0 && index < accessoryDatabase.Count)
            {
                AccessoryItemData itemToEquip = accessoryDatabase[index];

                foreach (var slot in accessorySlots)
                {
                    if (slot != null && slot.slotType == itemToEquip.accessoryType && !usedSlots.Contains(slot))
                    {
                        int baseOrder = mainSr != null ? mainSr.sortingOrder : 0;
                        slot.Equip(itemToEquip, FacingDirection.Front, baseOrder);
                        usedSlots.Add(slot);
                        break;
                    }
                }
            }
        }
    }

    // ==========================================
    // --- CẬP NHẬT HƯỚNG & LAYER LIÊN TỤC ---
    // ==========================================

    private void LateUpdate()
    {
        if (accessorySlots == null || accessorySlots.Length == 0 || anim == null) return;

        float moveX = anim.GetFloat("CamAngleX");
        float moveY = anim.GetFloat("CamAngleY");

        FacingDirection currentDir = FacingDirection.Front;

        if (Mathf.Abs(moveX) > Mathf.Abs(moveY))
        {
            currentDir = moveX > 0 ? FacingDirection.Right : FacingDirection.Left;
        }
        else if (Mathf.Abs(moveY) > Mathf.Abs(moveX))
        {
            currentDir = moveY > 0 ? FacingDirection.Back : FacingDirection.Front;
        }

        int baseOrder = mainSr != null ? mainSr.sortingOrder : 0;

        foreach (var slot in accessorySlots)
        {
            if (slot != null)
            {
                slot.UpdateVisuals(currentDir, baseOrder);
            }
        }
    }

    // ==========================================
    // --- HỆ THỐNG ĐỔI SKIN CƠ BẢN ---
    // ==========================================

    private void OnClothIDChanged(int oldVal, int newVal)
    {
        ApplyClothSkin(newVal);
    }

    public void ChangeCloth(int clothID)
    {
        bool hasAuthority = IsOffline || isOwned;
        if (!hasAuthority) return;

        if (IsOffline)
        {
            netClothID = clothID;
            ApplyClothSkin(clothID);
        }
        else
        {
            CmdChangeCloth(clothID);
        }
    }

    [Command]
    private void CmdChangeCloth(int clothID)
    {
        netClothID = clothID;
    }

    private void ApplyClothSkin(int clothID)
    {
        if (spriteLibrary == null) spriteLibrary = GetComponent<SpriteLibrary>();
        if (spriteLibrary == null) return;

        CharacterSkinData targetSkin = availableSkins.Find(s => s.skinID == clothID);

        if (targetSkin.skinAsset != null)
        {
            spriteLibrary.spriteLibraryAsset = targetSkin.skinAsset;
        }
    }
}