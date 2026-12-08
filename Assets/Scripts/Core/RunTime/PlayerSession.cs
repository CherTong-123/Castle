using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>保留同一个玩家及其组件状态，并在房间加载完成后安置玩家。</summary>
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerMove), typeof(PlayerInteract))]
public class PlayerSession : MonoBehaviour
{
    public static PlayerSession Instance { get; private set; }
    public bool IsChangingRoom { get; private set; }
    public PlayerInteract Interact { get; private set; }
    private PlayerMove movement;
    private Rigidbody2D body;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }
        Instance = this;
        movement = GetComponent<PlayerMove>();
        Interact = GetComponent<PlayerInteract>();
        body = GetComponent<Rigidbody2D>();
        transform.SetParent(null, true);
        DontDestroyOnLoad(gameObject);
    }

    public bool TryChangeRoom(string sceneName, string targetPortalId)
    {
        if (IsChangingRoom || movement.IsMoving || movement.IsDialogueLocked || movement.IsDialoguePending)
            return false;
        if (string.IsNullOrWhiteSpace(targetPortalId)) return false;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("房间未加入 Build Settings：" + sceneName, this);
            return false;
        }
        bool wasEnabled = movement.enabled;
        bool wasSimulated = body.simulated;
        IsChangingRoom = true;
        Interact.ClearTargets();
        movement.enabled = false;
        body.simulated = false;
        AsyncOperation loading;
        try { loading = SceneManager.LoadSceneAsync(sceneName); }
        catch (System.Exception error)
        {
            body.simulated = wasSimulated;
            movement.enabled = wasEnabled;
            IsChangingRoom = false;
            Debug.LogException(error, this);
            return false;
        }
        StartCoroutine(FinishRoomChange(loading, targetPortalId, wasEnabled, wasSimulated));
        return true;
    }

    private IEnumerator FinishRoomChange(AsyncOperation loading, string targetPortalId, bool wasEnabled, bool wasSimulated)
    {
        yield return loading;
        try
        {
            Portal destination = null;
            foreach (var root in SceneManager.GetActiveScene().GetRootGameObjects())
                foreach (var portal in root.GetComponentsInChildren<Portal>(true))
                    if (portal.PortalId == targetPortalId && portal.isActiveAndEnabled)
                    {
                        if (destination != null)
                            throw new System.InvalidOperationException("目标传送门编号重复：" + targetPortalId);
                        destination = portal;
                    }
            if (destination == null)
                throw new System.InvalidOperationException("目标场景找不到传送门：" + targetPortalId);
            movement.TeleportTo(destination.ArrivalPosition);
        }
        finally
        {
            body.simulated = wasSimulated;
            Physics2D.SyncTransforms();
            movement.enabled = wasEnabled;
            IsChangingRoom = false;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
