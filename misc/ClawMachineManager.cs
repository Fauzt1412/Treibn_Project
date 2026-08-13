using UnityEngine;
using Mirror;

public class ClawMachineManager : MonoBehaviour
{
    [Header("Góc nhìn Camera")]
    public Transform frontCamPos;
    public Transform sideCamPos;

    [Header("Ngàm Gắp")]
    public ClawController clawController;

    [Header("Giao diện (UI)")]
    public GameObject playButtonUI;

    private bool isFrontView = true;
    private bool isLocalPlaying = false;
    private bool isPlayerInside = false;

    private GameObject currentPlayerObj;
    private CameraFollow mainCamFollow;
    private Transform originalCamTarget;
    private SpriteRenderer[] playerSprites;

    // 🛠️ HYBRID: Kiểm tra xem có đang chơi Offline không
    private bool IsOffline => !NetworkServer.active && !NetworkClient.active;

    // 🛠️ HYBRID: Lấy ID người chơi (Offline xài ID 0, Online xài netId)
    private uint GetLocalPlayerId()
    {
        if (IsOffline) return 0;
        if (NetworkClient.localPlayer != null) return NetworkClient.localPlayer.netId;
        return 0;
    }

    void Start()
    {
        if (playButtonUI != null) playButtonUI.SetActive(false);
    }

    void Update()
    {
        if (isPlayerInside && !isLocalPlaying && Input.GetKeyDown(KeyCode.E))
        {
            ClickPlayButton();
        }

        if (!isLocalPlaying) return;

        if (Input.GetKeyDown(KeyCode.C)) isFrontView = !isFrontView;

        Transform targetCamPos = isFrontView ? frontCamPos : sideCamPos;
        if (Camera.main != null && targetCamPos != null)
        {
            Camera.main.transform.position = Vector3.Lerp(Camera.main.transform.position, targetCamPos.position, Time.deltaTime * 10f);
            Camera.main.transform.rotation = Quaternion.Slerp(Camera.main.transform.rotation, targetCamPos.rotation, Time.deltaTime * 10f);
        }

        if (playerSprites != null)
        {
            foreach (SpriteRenderer sr in playerSprites)
            {
                if (sr != null) sr.enabled = !isFrontView;
            }
        }

        if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.Escape))
        {
            ExitMachine();
            return;
        }

        if (clawController != null)
        {
            // 🛠️ HYBRID: Truyền ID an toàn
            clawController.HandleInput(GetLocalPlayerId());
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 🛠️ HYBRID: Thay vì check NetworkIdentity (sẽ lỗi nếu Offline), 
        // ta check xem người chạm vào có phải là LocalPlayer của máy này không.
        PlayerMovement pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null && pm == PlayerMovement.LocalInstance)
        {
            isPlayerInside = true;
            if (!isLocalPlaying && playButtonUI != null) playButtonUI.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerMovement pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null && pm == PlayerMovement.LocalInstance)
        {
            isPlayerInside = false;
            if (playButtonUI != null) playButtonUI.SetActive(false);

            if (isLocalPlaying) ExitMachine();
        }
    }

    public void ClickPlayButton()
    {
        if (isLocalPlaying) return;
        StartGame();
    }

    public void StartGame()
    {
        isLocalPlaying = true;
        if (playButtonUI != null) playButtonUI.SetActive(false);

        if (clawController != null)
        {
            // 🛠️ HYBRID: Đã sửa lại gọi đúng hàm thông minh của ClawController
            clawController.RegisterPlayer(GetLocalPlayerId());
        }

        if (PlayerMovement.LocalInstance != null)
        {
            currentPlayerObj = PlayerMovement.LocalInstance.gameObject;
            playerSprites = currentPlayerObj.GetComponentsInChildren<SpriteRenderer>();

            PlayerMovement.LocalInstance.isPlayingMinigame = true;
            if (PlayerMovement.LocalInstance.rb != null)
                PlayerMovement.LocalInstance.rb.linearVelocity = Vector3.zero;
        }

        if (Camera.main != null)
        {
            mainCamFollow = Camera.main.GetComponent<CameraFollow>();
            if (mainCamFollow != null)
            {
                originalCamTarget = mainCamFollow.target;
                mainCamFollow.enabled = false;
            }
        }
    }

    public void ExitMachine()
    {
        isLocalPlaying = false;

        if (clawController != null)
        {
            // 🛠️ HYBRID: Đã sửa lại gọi đúng hàm
            clawController.RemovePlayer(GetLocalPlayerId());
        }

        if (PlayerMovement.LocalInstance != null)
        {
            PlayerMovement.LocalInstance.isPlayingMinigame = false;
        }

        if (playerSprites != null)
        {
            foreach (SpriteRenderer sr in playerSprites)
            {
                if (sr != null) sr.enabled = true;
            }
            playerSprites = null;
        }

        if (mainCamFollow != null)
        {
            mainCamFollow.enabled = true;
            mainCamFollow.SetTarget(originalCamTarget);
        }

        if (isPlayerInside && playButtonUI != null) playButtonUI.SetActive(true);
    }
}