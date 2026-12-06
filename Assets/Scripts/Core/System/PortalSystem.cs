using UnityEngine;
using TMPro;

/// <summary>接收玩家的传送门目标，统一管理提示、F 键和房间切换。</summary>
[DisallowMultipleComponent]
public class PortalSystem : MonoBehaviour
{
    [SerializeField] private PlayerInteract playerInteract;
    [SerializeField] private GameObject portalPrompt;

    private Portal target;
    private PlayerMove movement;
    private TMP_Text promptLabel;
    private bool readyForInput;

    private bool CanEnterRoom => PlayerSession.Instance != null && !PlayerSession.Instance.IsChangingRoom && playerInteract != null &&
        playerInteract.isActiveAndEnabled && target != null && target.IsAvailable &&
        playerInteract.DialogueTarget == null &&
        (movement == null || (!movement.IsDialogueLocked && !movement.IsDialoguePending));

    private void OnEnable()
    {
        readyForInput = false;
        if (portalPrompt != null) promptLabel = portalPrompt.GetComponentInChildren<TMP_Text>(true);
        if (PlayerSession.Instance != null) playerInteract = PlayerSession.Instance.Interact;
        if (playerInteract == null)
        {
            Debug.LogError("PortalSystem 尚未绑定 PlayerInteract。", this);
            SetPromptVisible(false);
            return;
        }
        movement = playerInteract.GetComponent<PlayerMove>();
        playerInteract.PortalTargetChanged += SetPortalTarget;
        SetPortalTarget(playerInteract.PortalTarget);
    }

    private void SetPortalTarget(Portal portal)
    {
        target = portal;
        if (target != null && promptLabel != null) promptLabel.text = target.PromptText;
        SetPromptVisible(CanEnterRoom);
    }

    private void Update()
    {
        // 抵达时仍按着 F 不会立即传回；松开后再按一次。
        if (!Input.GetKey(KeyCode.F)) readyForInput = true;
        if (readyForInput && CanEnterRoom && (movement == null || !movement.IsMoving) && Input.GetKeyDown(KeyCode.F))
            EnterRoom();
    }

    private void LateUpdate()
    {
        // NPC 对话可能在 Update 中开始，提示在此统一刷新。
        SetPromptVisible(CanEnterRoom);
    }

    private void EnterRoom()
    {
        if (!CanEnterRoom) return;
        // 场景卸载会销毁此系统；由常驻玩家会话等待加载并恢复玩家。
        string sceneName = target.TargetScene;
        string targetPortalId = target.TargetPortalId;
        if (PlayerSession.Instance.TryChangeRoom(sceneName, targetPortalId))
        {
            readyForInput = false;
            SetPromptVisible(false);
        }
    }

    private void SetPromptVisible(bool visible)
    {
        if (portalPrompt != null && portalPrompt.activeSelf != visible) portalPrompt.SetActive(visible);
    }

    private void OnDisable()
    {
        if (playerInteract != null) playerInteract.PortalTargetChanged -= SetPortalTarget;
        target = null;
        SetPromptVisible(false);
    }
}
