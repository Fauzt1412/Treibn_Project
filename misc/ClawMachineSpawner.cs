using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

public class ClawMachineSpawner : NetworkBehaviour
{
    [Header("Cài đặt đẻ đồ")]
    [Range(1, 100)]
    public int maxItems = 20;
    public float dropHeight = 3f;

    [Header("Né ô nhận thưởng (Chute)")]
    public Transform chuteTransform;
    public float chuteAvoidRadius = 1.0f;

    [Header("Sàn máy gắp (Stage)")]
    public Collider stageCollider;

    [Header("Vùng rải đồ ngẫu nhiên")]
    public Transform minBounds;
    public Transform maxBounds;

    [Header("Nơi chứa Dummy")]
    public Transform dummyContainer;

    [SyncVar(hook = nameof(OnSeedChanged))]
    public int spawnSeed = -1;

    private int lastSpawnedSeed = -1;
    private bool isSpawning = false;

    // 🛠️ HYBRID: Biến nhận diện đang chơi 1 mình hay chơi mạng
    private bool IsOffline => !NetworkServer.active && !NetworkClient.active;

    // 🛠️ HYBRID: Dùng Start của Unity để kích hoạt cơ chế Offline
    void Start()
    {
        if (IsOffline)
        {
            StartCoroutine(AutoCheckRefill());
        }
    }

    public override void OnStartServer()
    {
        StartCoroutine(AutoCheckRefill());
    }

    public override void OnStartClient()
    {
        if (spawnSeed != -1 && spawnSeed != lastSpawnedSeed)
        {
            StartCoroutine(GenerateDummiesLocal(spawnSeed));
        }
    }

    private void OnSeedChanged(int oldSeed, int newSeed)
    {
        if (newSeed != -1 && newSeed != lastSpawnedSeed)
        {
            StartCoroutine(GenerateDummiesLocal(newSeed));
        }
    }

    private IEnumerator AutoCheckRefill()
    {
        yield return new WaitForSeconds(2f);

        while (true)
        {
            if (dummyContainer != null && dummyContainer.childCount == 0 && !isSpawning)
            {
                isSpawning = true;
                int newSeed = Random.Range(1, 999999);

                // 🛠️ HYBRID: Xử lý logic chia nhánh
                if (IsOffline)
                {
                    // Nếu Offline, SyncVar sẽ không kích hoạt Hook, ta phải tự gọi bằng tay
                    spawnSeed = newSeed;
                    StartCoroutine(GenerateDummiesLocal(newSeed));
                }
                else
                {
                    // Nếu Online, chỉ cần đổi SyncVar, hệ thống Hook của Mirror sẽ tự lo phần còn lại
                    spawnSeed = newSeed;
                }
            }

            yield return new WaitForSeconds(3f);
        }
    }

    private IEnumerator GenerateDummiesLocal(int seed)
    {
        lastSpawnedSeed = seed;

        yield return new WaitUntil(() => PlayerInventory.LocalInstance != null);

        List<ItemData> plushyList = new List<ItemData>();
        foreach (ItemData item in PlayerInventory.LocalInstance.itemDatabase)
        {
            if (item.itemPrefab != null && item.itemPrefab.name.EndsWith("Plushy"))
            {
                plushyList.Add(item);
            }
        }

        if (plushyList.Count == 0) yield break;

        foreach (Transform child in dummyContainer)
        {
            Destroy(child.gameObject);
        }

        Random.InitState(seed);

        for (int i = 0; i < maxItems; i++)
        {
            ItemData randomPlushy = plushyList[Random.Range(0, plushyList.Count)];

            Vector3 spawnPos = Vector3.zero;
            int maxAttempts = 20;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                float randX = Random.Range(minBounds.position.x, maxBounds.position.x);
                float randZ = Random.Range(minBounds.position.z, maxBounds.position.z);
                spawnPos = new Vector3(randX, minBounds.position.y + dropHeight, randZ);

                if (chuteTransform != null)
                {
                    float distToChute = Vector2.Distance(
                        new Vector2(spawnPos.x, spawnPos.z),
                        new Vector2(chuteTransform.position.x, chuteTransform.position.z)
                    );

                    if (distToChute >= chuteAvoidRadius) break;
                }
                else break;
            }

            Quaternion randomRot = Quaternion.Euler(Random.Range(0, 360), Random.Range(0, 360), Random.Range(0, 360));

            GameObject newDummy = Instantiate(randomPlushy.itemPrefab, spawnPos, randomRot, dummyContainer);
            newDummy.transform.localScale = Vector3.one;

            NetworkIdentity netObj = newDummy.GetComponent<NetworkIdentity>();
            if (netObj != null) Destroy(netObj);

            PickupItem pickupScript = newDummy.GetComponent<PickupItem>();
            if (pickupScript != null) Destroy(pickupScript);

            DummyItem dummyScript = newDummy.GetComponent<DummyItem>();
            if (dummyScript == null) dummyScript = newDummy.AddComponent<DummyItem>();
            dummyScript.itemID = randomPlushy.itemID;

            Collider2D col2D = newDummy.GetComponentInChildren<Collider2D>();
            if (col2D != null) Destroy(col2D);

            Collider[] oldCol3Ds = newDummy.GetComponentsInChildren<Collider>();
            foreach (Collider c in oldCol3Ds) Destroy(c);

            SphereCollider sphere = newDummy.AddComponent<SphereCollider>();
            sphere.isTrigger = false;
            sphere.radius = 0.3f;

            Rigidbody rb = newDummy.GetComponent<Rigidbody>();
            if (rb == null) rb = newDummy.AddComponent<Rigidbody>();
            rb.useGravity = true;
            rb.isKinematic = false;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationY | RigidbodyConstraints.FreezeRotationZ;

            if (stageCollider != null)
            {
                Physics.IgnoreCollision(sphere, stageCollider, false);
            }

            Collider[] allColliders = FindObjectsByType<Collider>(FindObjectsSortMode.None);
            foreach (Collider col in allColliders)
            {
                if (col.CompareTag("Player") || col.gameObject.layer == LayerMask.NameToLayer("Player"))
                {
                    Physics.IgnoreCollision(sphere, col, true);
                }
            }
        }

        yield return new WaitForSeconds(5f);
        isSpawning = false;
    }
}