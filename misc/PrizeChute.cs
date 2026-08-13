using UnityEngine;
using Mirror;

public class PrizeChute : MonoBehaviour
{
    [Header("Vị trí đẻ gấu bông thật")]
    public Transform rewardSpawnPos;

    [Header("Hiệu ứng (Tùy chọn)")]
    public Animator chuteAnimator;
    public ParticleSystem winEffect;

    // 🛠️ HYBRID: Nhận diện test Offline 1 mình
    private bool IsOffline => !NetworkServer.active && !NetworkClient.active;

    private void OnTriggerEnter(Collider other)
    {
        // Kiểm tra xem vật vừa rơi trúng lỗ có phải là đồ giả (DummyItem) không?
        DummyItem dummy = other.GetComponent<DummyItem>();
        if (dummy != null)
        {
            int prizeID = dummy.itemID;

            // 1. Tiêu diệt cục Dummy ảo ngay lập tức
            Destroy(dummy.gameObject);

            // 2. Chạy hiệu ứng ăn mừng
            if (chuteAnimator != null) chuteAnimator.SetTrigger("Open");
            if (winEffect != null) winEffect.Play();

            // 3. 🛠️ HYBRID FIX: Xử lý đẻ đồ thông minh
            if (PlayerInventory.LocalInstance != null)
            {
                if (IsOffline)
                {
                    // =====================================
                    // 🟢 CHẾ ĐỘ OFFLINE: Tự xử lý đẻ đồ
                    // =====================================
                    ItemData foundItem = PlayerInventory.LocalInstance.itemDatabase.Find(x => x.itemID == prizeID);
                    if (foundItem != null && foundItem.itemPrefab != null)
                    {
                        GameObject droppedObj = Instantiate(foundItem.itemPrefab, rewardSpawnPos.position, Quaternion.identity);
                        PickupItem dropScript = droppedObj.GetComponent<PickupItem>();
                        if (dropScript != null) dropScript.itemID = prizeID;

                        Debug.Log("🎁 [Offline] ĐÃ HỨNG TRÚNG ĐỒ! Đẻ thành công Item ID: " + prizeID);
                    }
                }
                else if (NetworkServer.active)
                {
                    // =====================================
                    // 🔵 CHẾ ĐỘ ONLINE: Chỉ Server được làm
                    // =====================================
                    // Vẫn giữ lệnh của ông để chống bug x2 đồ do Client tự gửi lệnh
                    PlayerInventory.LocalInstance.CmdMachineReward(prizeID, rewardSpawnPos.position);
                    Debug.Log("🎁 [Server] ĐÃ HỨNG TRÚNG ĐỒ! Đang đẻ Item ID: " + prizeID);
                }
            }
            else
            {
                Debug.LogWarning("❌ Chưa tìm thấy PlayerInventory để lấy dữ liệu gấu bông!");
            }
        }
    }
}