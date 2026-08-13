using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

public class ClawController : NetworkBehaviour
{
    [Header("Sprite Ngàm Gắp")]
    public SpriteRenderer clawSpriteRenderer;
    public Sprite idleSprite;
    public Sprite openSprite;
    public Sprite grabSprite;
    public Sprite closedSprite;

    [Header("Cài đặt di chuyển")]
    public float moveSpeed = 2f;
    public Transform minBounds;
    public Transform maxBounds;

    [Header("Hệ thống Gắp")]
    public float dropSpeed = 3f;
    public float lowestY = 0.5f;
    [Range(0f, 1f)] public float winChance = 0.6f;

    [Header("Vị trí gấu nằm trong Ngàm")]
    public Vector3 grabOffset = new Vector3(0f, -0.8f, 0f);

    [Header("Hệ thống Tọa độ")]
    public Transform chuteDropPosition;
    public Transform dummyContainer;

    private enum ClawState { Idle, Dropping, Ascending, Returning, Resetting }

    [SyncVar(hook = nameof(OnStateChanged))]
    private ClawState netState = ClawState.Idle;

    private Dictionary<uint, Vector3> playerInputs = new Dictionary<uint, Vector3>();
    private Vector3 localInput = Vector3.zero;

    private DummyItem grabbedItem = null;
    private Vector3 startYPosition;

    // 🛠️ CƠ CHẾ NHẬN DIỆN OFFLINE: Cho phép test Singleplayer thoải mái
    private bool IsOffline => !NetworkServer.active && !NetworkClient.active;
    private bool IsServerOrOffline => isServer || IsOffline;

    void Start()
    {
        // 🛠️ Lấy tọa độ Y cho cả trường hợp Offline lẫn Server
        startYPosition = transform.position;

        if (clawSpriteRenderer != null && idleSprite != null)
            clawSpriteRenderer.sprite = idleSprite;
    }

    // 🛠️ HÀM ĐỔI TRẠNG THÁI THÔNG MINH
    private void SetState(ClawState newState)
    {
        if (netState == newState) return;

        // Nếu chơi Offline, SyncVar sẽ không tự nhảy, ta phải gọi hook bằng tay
        if (IsOffline) OnStateChanged(netState, newState);

        netState = newState;
    }

    private void OnStateChanged(ClawState oldState, ClawState newState)
    {
        if (clawSpriteRenderer == null) return;

        if (newState == ClawState.Idle) clawSpriteRenderer.sprite = idleSprite;
        else if (newState == ClawState.Dropping) clawSpriteRenderer.sprite = openSprite;
        else if (newState == ClawState.Resetting)
        {
            clawSpriteRenderer.sprite = openSprite;
            LocalReleaseItem();
        }
    }

    public void HandleInput(uint myClientId)
    {
        if (netState == ClawState.Idle)
        {
            float inputX = Input.GetAxisRaw("Horizontal");
            float inputZ = Input.GetAxisRaw("Vertical");

            Vector3 moveDirection = Vector3.zero;
            if (Camera.main != null)
            {
                Vector3 camForward = Camera.main.transform.forward;
                Vector3 camRight = Camera.main.transform.right;
                camForward.y = 0; camRight.y = 0;
                camForward.Normalize(); camRight.Normalize();
                moveDirection = (camRight * inputX + camForward * inputZ).normalized;
            }

            if (moveDirection != localInput)
            {
                localInput = moveDirection;
                if (IsOffline) playerInputs[myClientId] = localInput;
                else CmdSubmitInput(localInput, myClientId);
            }

            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (IsOffline) SetState(ClawState.Dropping);
                else CmdTriggerDrop();
            }
        }
    }

    public void LeaveMachine(uint clientId)
    {
        localInput = Vector3.zero;
        RemovePlayer(clientId);
    }

    // ==========================================
    // CÁC LỆNH GIAO TIẾP MẠNG (WRAPPER AN TOÀN)
    // ==========================================

    public void RegisterPlayer(uint netId)
    {
        if (IsOffline)
        {
            if (!playerInputs.ContainsKey(netId)) playerInputs.Add(netId, Vector3.zero);
        }
        else CmdRegisterPlayer(netId);
    }

    public void RemovePlayer(uint netId)
    {
        if (IsOffline)
        {
            if (playerInputs.ContainsKey(netId)) playerInputs.Remove(netId);
        }
        else CmdRemovePlayer(netId);
    }

    [Command(requiresAuthority = false)]
    private void CmdSubmitInput(Vector3 input, uint netId)
    {
        playerInputs[netId] = input;
    }

    [Command(requiresAuthority = false)]
    private void CmdRegisterPlayer(uint netId)
    {
        if (!playerInputs.ContainsKey(netId)) playerInputs.Add(netId, Vector3.zero);
    }

    [Command(requiresAuthority = false)]
    private void CmdRemovePlayer(uint netId)
    {
        if (playerInputs.ContainsKey(netId)) playerInputs.Remove(netId);
    }

    [Command(requiresAuthority = false)]
    private void CmdTriggerDrop()
    {
        if (netState == ClawState.Idle) netState = ClawState.Dropping;
    }

    // ==========================================
    // LOGIC HOẠT ĐỘNG CHÍNH
    // ==========================================

    void Update()
    {
        // 🛠️ CHẠY LOGIC NẾU LÀ SERVER HOẶC ĐANG TEST OFFLINE
        if (IsServerOrOffline)
        {
            switch (netState)
            {
                case ClawState.Idle:
                    Vector3 totalDirection = Vector3.zero;
                    foreach (var input in playerInputs.Values) totalDirection += input;

                    totalDirection = Vector3.ClampMagnitude(totalDirection, 1.5f);
                    Vector3 newPos = transform.position + totalDirection * moveSpeed * Time.deltaTime;

                    if (minBounds != null && maxBounds != null)
                    {
                        float minX = Mathf.Min(minBounds.position.x, maxBounds.position.x);
                        float maxX = Mathf.Max(minBounds.position.x, maxBounds.position.x);
                        float minZ = Mathf.Min(minBounds.position.z, maxBounds.position.z);
                        float maxZ = Mathf.Max(minBounds.position.z, maxBounds.position.z);

                        newPos.x = Mathf.Clamp(newPos.x, minX, maxX);
                        newPos.z = Mathf.Clamp(newPos.z, minZ, maxZ);
                    }
                    transform.position = newPos;
                    break;

                case ClawState.Dropping:
                    transform.position += Vector3.down * dropSpeed * Time.deltaTime;
                    if (transform.position.y <= lowestY)
                    {
                        SetState(ClawState.Ascending);
                        if (IsOffline) LocalConfirmGrab(-1, false);
                        else RpcConfirmGrab(-1, false);
                    }
                    break;

                case ClawState.Ascending:
                    transform.position = Vector3.MoveTowards(transform.position, new Vector3(transform.position.x, startYPosition.y, transform.position.z), dropSpeed * Time.deltaTime);
                    if (transform.position.y >= startYPosition.y) SetState(ClawState.Returning);
                    break;

                case ClawState.Returning:
                    transform.position = Vector3.MoveTowards(transform.position, chuteDropPosition.position, moveSpeed * Time.deltaTime);
                    if (Vector3.Distance(transform.position, chuteDropPosition.position) < 0.05f) StartCoroutine(ReleaseItemServer());
                    break;
            }
        }

        if (grabbedItem != null)
        {
            grabbedItem.transform.position = transform.position + grabOffset;
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsServerOrOffline) return;

        if (netState == ClawState.Dropping && grabbedItem == null)
        {
            DummyItem item = other.GetComponentInParent<DummyItem>();
            if (item != null)
            {
                int dummyIndex = item.transform.GetSiblingIndex();
                bool isWin = Random.value <= winChance;

                SetState(ClawState.Ascending);

                if (IsOffline) LocalConfirmGrab(dummyIndex, isWin);
                else RpcConfirmGrab(dummyIndex, isWin);
            }
        }
    }

    [ClientRpc]
    private void RpcConfirmGrab(int dummyIndex, bool success)
    {
        LocalConfirmGrab(dummyIndex, success);
    }

    // 🛠️ Tách logic xử lý hình ảnh ra hàm Local để xài chung cho Offline
    private void LocalConfirmGrab(int dummyIndex, bool success)
    {
        if (clawSpriteRenderer != null)
            clawSpriteRenderer.sprite = success ? grabSprite : closedSprite;

        if (dummyIndex != -1 && dummyContainer != null && dummyIndex < dummyContainer.childCount)
        {
            grabbedItem = dummyContainer.GetChild(dummyIndex).GetComponent<DummyItem>();

            if (grabbedItem != null)
            {
                Rigidbody rb = grabbedItem.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
            }
        }

        if (!success && grabbedItem != null)
        {
            Rigidbody rb = grabbedItem.GetComponent<Rigidbody>();
            if (rb != null) { rb.isKinematic = false; rb.useGravity = true; }
            grabbedItem = null;
        }
    }

    private IEnumerator ReleaseItemServer()
    {
        SetState(ClawState.Resetting);
        yield return new WaitForSeconds(1f);
        SetState(ClawState.Idle);
    }

    private void LocalReleaseItem()
    {
        if (grabbedItem != null)
        {
            Rigidbody rb = grabbedItem.GetComponent<Rigidbody>();
            if (rb == null) rb = grabbedItem.gameObject.AddComponent<Rigidbody>();

            rb.isKinematic = false;
            rb.useGravity = true;

            Destroy(grabbedItem.gameObject, 3f);
            grabbedItem = null;
        }
    }
}