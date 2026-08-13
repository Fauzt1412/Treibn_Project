using UnityEngine;
using Mirror;
using UnityEngine.UI;
using UnityEngine.U2D.Animation;

public class CharacterInteraction : NetworkBehaviour
{
    [Header("Sprite Library Configurations")]
    public SpriteLibraryAsset normalLibraryAsset;
    public SpriteLibraryAsset draggingOtherAsset;
    public SpriteLibraryAsset beingDraggedAsset;

    private SpriteLibrary spriteLibrary;

    [Header("Network Variables")]
    [SyncVar] public uint draggedByNetId = 0;

    [Header("Dynamic Menus (Prefabs)")]
    public GameObject dragMenuPrefab;
    public GameObject dropMenuPrefab;
    public GameObject escapeMenuPrefab;

    private GameObject activeMenu;
    private int escapeClickCount = 0;
    private const int REQUIRED_ESCAPE_CLICKS = 10;

    public PlayerMovement playerMovement;

    [Header("Drag Offset Settings")]
    public float dragSideOffset = 2.0f;
    public float dragBackOffset = 0.3f;

    [Tooltip("Độ nới rộng hình ảnh riêng cho màn hình nạn nhân (Player 2)")]
    public float localVisualNudge = 2.0f;

    private Vector3 currentDynamicOffset = Vector3.right * 1.2f;
    private Vector3 lastValidHostVelocity = Vector3.forward;
    private Vector3 lockedTargetOffset;

    // 🛠️ HYBRID: Nhận diện chế độ test Offline
    private bool IsOffline => !NetworkServer.active && !NetworkClient.active;

    void Start()
    {
        playerMovement = GetComponent<PlayerMovement>();
        spriteLibrary = GetComponentInChildren<SpriteLibrary>();
        lockedTargetOffset = Vector3.right * dragSideOffset;
    }

    void Update()
    {
        // 🛠️ HYBRID: Cho phép tương tác nếu đang chơi Offline hoặc có quyền isOwned
        bool hasAuthority = IsOffline || isOwned;

        if (hasAuthority)
        {
            if (Input.GetMouseButtonDown(0)) HandleMouseClick();
            // Đã dời UpdateDraggingPosition() xuống LateUpdate để chống giật lag
        }
    }

    // 🟢 HÀM MỚI: Tách luồng tính toán bám đuôi xuống đây để mượt như lụa
    void LateUpdate()
    {
        bool hasAuthority = IsOffline || isOwned;

        if (hasAuthority)
        {
            UpdateDraggingPosition();
        }
    }

    private void HandleMouseClick()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null &&
            UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) return;

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out RaycastHit hit))
        {
            CharacterInteraction clickedChar = hit.transform.GetComponentInParent<CharacterInteraction>();

            // 🛠️ OFFLINE FIX: Phân biệt nhân vật khác bằng reference (clickedChar != this) 
            // Tránh bị dính lỗi netId == 0 khi test Offline không cắm mạng!
            bool isDifferentPlayer = IsOffline ? (clickedChar != this) : (clickedChar != null && clickedChar.netId != netId);

            if (clickedChar != null && isDifferentPlayer)
            {
                uint targetNetId = clickedChar.netId;
                uint myNetId = netId;

                if (draggedByNetId == 0 && clickedChar.draggedByNetId == 0)
                {
                    ShowDynamicMenu(clickedChar, dragMenuPrefab, MenuType.Drag);
                }
                else if (clickedChar.draggedByNetId == myNetId || (IsOffline && clickedChar.draggedByNetId != 0))
                {
                    ShowDynamicMenu(clickedChar, dropMenuPrefab, MenuType.Drop);
                }
                else if (draggedByNetId == targetNetId)
                {
                    ShowDynamicMenu(clickedChar, escapeMenuPrefab, MenuType.Escape);
                }
            }
            else if (activeMenu != null) Destroy(activeMenu);
        }
        else if (activeMenu != null) Destroy(activeMenu);
    }

    enum MenuType { Drag, Drop, Escape }

    private void ShowDynamicMenu(CharacterInteraction targetPlayer, GameObject menuPrefab, MenuType type)
    {
        if (activeMenu != null) Destroy(activeMenu);
        if (menuPrefab == null) return;

        activeMenu = Instantiate(menuPrefab);

        Transform menuPanel = activeMenu.transform.childCount > 0 ? activeMenu.transform.GetChild(0) : activeMenu.transform;
        Vector3 screenPos = Camera.main.WorldToScreenPoint(targetPlayer.transform.position);
        screenPos.y += 50f;
        menuPanel.position = screenPos;

        Button btn = activeMenu.GetComponentInChildren<Button>();
        if (btn != null)
        {
            if (type == MenuType.Drag)
            {
                btn.onClick.AddListener(() => {
                    RequestDrag(targetPlayer);
                    Destroy(activeMenu);
                });
            }
            else if (type == MenuType.Drop)
            {
                btn.onClick.AddListener(() => {
                    RequestRelease();
                    Destroy(activeMenu);
                });
            }
            else if (type == MenuType.Escape)
            {
                btn.onClick.AddListener(() => {
                    escapeClickCount++;
                    if (escapeClickCount >= REQUIRED_ESCAPE_CLICKS)
                    {
                        escapeClickCount = 0;
                        RequestRelease();
                        Destroy(activeMenu);
                    }
                });
            }
        }
    }

    // ==========================================
    // 🛠️ HỆ THỐNG GỌI LỆNH (HYBRID WRAPPER)
    // ==========================================

    private void RequestDrag(CharacterInteraction targetPlayer)
    {
        if (targetPlayer == null) return;

        if (IsOffline)
        {
            LocalExecuteDrag(this, targetPlayer);
        }
        else
        {
            CmdRequestDrag(targetPlayer.netId);
        }
    }

    private void RequestRelease()
    {
        if (IsOffline)
        {
            LocalExecuteRelease();
        }
        else
        {
            CmdRequestRelease();
        }
    }

    [Command]
    private void CmdRequestDrag(uint targetNetId)
    {
        if (NetworkServer.spawned.TryGetValue(targetNetId, out NetworkIdentity targetObj))
        {
            var targetInteraction = targetObj.GetComponent<CharacterInteraction>();
            targetInteraction.draggedByNetId = netId;
            RpcSyncHoldHandState(netId, targetNetId, true);
        }
    }

    [Command(requiresAuthority = false)]
    private void CmdRequestRelease()
    {
        uint hostNetId = 0;
        uint targetNetId = 0;

        if (draggedByNetId != 0)
        {
            hostNetId = draggedByNetId;
            targetNetId = netId;
            draggedByNetId = 0;
        }
        else
        {
            hostNetId = netId;
            foreach (var obj in NetworkServer.spawned.Values)
            {
                var ci = obj.GetComponent<CharacterInteraction>();
                if (ci != null && ci.draggedByNetId == netId)
                {
                    targetNetId = ci.netId;
                    ci.draggedByNetId = 0;
                    break;
                }
            }
        }

        if (hostNetId != 0 && targetNetId != 0)
        {
            RpcSyncHoldHandState(hostNetId, targetNetId, false);
        }
    }

    // ==========================================
    // 🛠️ HÀM THỰC THI CỤC BỘ KHI TEST OFFLINE
    // ==========================================
    private void LocalExecuteDrag(CharacterInteraction hostObj, CharacterInteraction targetObj)
    {
        if (hostObj == null || targetObj == null) return;

        targetObj.draggedByNetId = 999; // Đánh dấu Player B đang bị kéo
        ApplyHoldHandState(hostObj, targetObj, true);
    }

    private void LocalExecuteRelease()
    {
        CharacterInteraction[] allInteractions = FindObjectsOfType<CharacterInteraction>();
        foreach (var ci in allInteractions)
        {
            if (ci.draggedByNetId != 0)
            {
                ci.draggedByNetId = 0;
                ApplyHoldHandState(this, ci, false);
            }
        }
    }

    // ==========================================
    // 🛠️ CLIENT RPC & HÀM ĐỔI TRẠNG THÁI DÙNG CHUNG
    // ==========================================

    [ClientRpc]
    private void RpcSyncHoldHandState(uint hostNetId, uint targetNetId, bool isHolding)
    {
        NetworkClient.spawned.TryGetValue(hostNetId, out NetworkIdentity hostNetObj);
        NetworkClient.spawned.TryGetValue(targetNetId, out NetworkIdentity targetNetObj);

        if (hostNetObj == null || targetNetObj == null) return;

        var hostObj = hostNetObj.GetComponent<CharacterInteraction>();
        var targetObj = targetNetObj.GetComponent<CharacterInteraction>();

        ApplyHoldHandState(hostObj, targetObj, isHolding);
    }

    private void ApplyHoldHandState(CharacterInteraction hostObj, CharacterInteraction targetObj, bool isHolding)
    {
        if (hostObj == null || targetObj == null) return;

        if (isHolding)
        {
            if (hostObj.spriteLibrary != null && hostObj.draggingOtherAsset != null)
                hostObj.spriteLibrary.spriteLibraryAsset = hostObj.draggingOtherAsset;
            if (targetObj.spriteLibrary != null && targetObj.beingDraggedAsset != null)
                targetObj.spriteLibrary.spriteLibraryAsset = targetObj.beingDraggedAsset;

            if (targetObj.playerMovement != null && targetObj.playerMovement.rb != null)
            {
                targetObj.playerMovement.rb.linearVelocity = Vector3.zero;
                targetObj.playerMovement.rb.isKinematic = true;
            }
            Collider[] colliders = targetObj.GetComponentsInChildren<Collider>();
            foreach (var c in colliders) c.isTrigger = true;

            // 🛠️ FIX BUG ĐỔI CAM: Offline thì chỉ tắt Control nếu đó là nhân vật chính của mình
            bool targetHasAuth = IsOffline ? (targetObj.playerMovement == PlayerMovement.LocalInstance) : targetObj.isOwned;
            if (targetHasAuth)
            {
                if (targetObj.playerMovement != null) targetObj.playerMovement.enabled = false;
            }
        }
        else
        {
            if (hostObj.spriteLibrary != null && hostObj.normalLibraryAsset != null)
                hostObj.spriteLibrary.spriteLibraryAsset = hostObj.normalLibraryAsset;
            if (targetObj.spriteLibrary != null && targetObj.normalLibraryAsset != null)
                targetObj.spriteLibrary.spriteLibraryAsset = targetObj.normalLibraryAsset;

            if (targetObj.playerMovement != null && targetObj.playerMovement.rb != null)
            {
                targetObj.playerMovement.rb.isKinematic = false;
            }
            Collider[] colliders = targetObj.GetComponentsInChildren<Collider>();
            foreach (var c in colliders) c.isTrigger = false;

            // 🛠️ FIX BUG ĐỔI CAM: Offline thì chỉ bật lại Control nếu đó là nhân vật chính của mình
            bool targetHasAuth = IsOffline ? (targetObj.playerMovement == PlayerMovement.LocalInstance) : targetObj.isOwned;
            if (targetHasAuth)
            {
                if (targetObj.playerMovement != null) targetObj.playerMovement.enabled = true;
            }
        }
    }

    private void UpdateDraggingPosition()
    {
        uint draggingId = draggedByNetId;
        if (draggingId != 0)
        {
            Transform hostTransform = null;
            PlayerMovement hostMove = null;

            if (IsOffline)
            {
                // Tìm Player đang kéo (Player nào đang không bị kéo draggedByNetId == 0)
                CharacterInteraction[] all = FindObjectsOfType<CharacterInteraction>();
                foreach (var ci in all)
                {
                    if (ci != this && ci.draggedByNetId == 0)
                    {
                        hostTransform = ci.transform;
                        hostMove = ci.playerMovement;
                        break;
                    }
                }
            }
            else if (NetworkClient.spawned.TryGetValue(draggingId, out NetworkIdentity hostNetObj))
            {
                hostTransform = hostNetObj.transform;
                hostMove = hostNetObj.GetComponent<PlayerMovement>();
            }

            if (hostTransform == null) return;

            if (playerMovement != null && playerMovement.rb != null)
            {
                playerMovement.rb.linearVelocity = Vector3.zero;
            }

            Vector3 hostVelocity = Vector3.zero;
            Vector3 refCamForward = Vector3.forward;
            Vector3 refCamRight = Vector3.right;

            if (hostMove != null)
            {
                bool hostHasAuth = IsOffline || hostMove.isOwned;
                hostVelocity = hostHasAuth ? hostMove.moveInput : hostMove.netMoveInput;

                Vector3 rawCamForward = (Camera.main != null) ? Camera.main.transform.forward : hostMove.netCamForward;
                rawCamForward.y = 0; rawCamForward.Normalize();

                refCamForward = rawCamForward;
                refCamRight = Vector3.Cross(Vector3.up, refCamForward).normalized;
            }

            if (hostVelocity.sqrMagnitude > 0.01f)
            {
                lastValidHostVelocity = hostVelocity;
                Vector3 tempOffset = refCamRight * dragSideOffset;

                float forwardDot = Vector3.Dot(lastValidHostVelocity, refCamForward);
                float rightDot = Vector3.Dot(lastValidHostVelocity, refCamRight);

                if (Mathf.Abs(forwardDot) > Mathf.Abs(rightDot))
                {
                    if (forwardDot > 0.1f) tempOffset = -refCamRight * dragSideOffset;
                    else if (forwardDot < -0.1f) tempOffset = refCamRight * dragSideOffset;
                }
                else
                {
                    if (rightDot < -0.1f) tempOffset = refCamRight * dragSideOffset;
                    else if (rightDot > 0.1f) tempOffset = -refCamRight * dragSideOffset;
                }

                tempOffset -= lastValidHostVelocity.normalized * dragBackOffset;
                lockedTargetOffset = tempOffset;
            }

            currentDynamicOffset = Vector3.Lerp(currentDynamicOffset, lockedTargetOffset, Time.deltaTime * 8f);
            Vector3 targetPos = hostTransform.position + currentDynamicOffset;

            bool hasAuth = IsOffline || isOwned;
            if (hasAuth && Camera.main != null)
            {
                Vector3 localCamRight = Camera.main.transform.right;
                localCamRight.y = 0; localCamRight.Normalize();

                float sideSign = Mathf.Sign(Vector3.Dot(currentDynamicOffset, localCamRight));
                targetPos += localCamRight * (localVisualNudge * sideSign);
            }

            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 15f);
        }
    }
}