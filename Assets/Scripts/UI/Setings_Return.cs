using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 点击设置界面右上角的 × 按钮：把 SettingsPanel 场景卸载掉，等于“隐藏”设置界面。
/// 之后点 UI 上的“设置”按钮，UI_settings 会重新把设置场景叠加回来。
///
/// 注意：类名和文件名保持你原来的拼写 Seetings_Return（Unity 要求两者完全一致）。
/// </summary>
public class Seetings_Return : MonoBehaviour
{
    [Header("按钮")]
    [Tooltip("× 按钮。挂在按钮上时可以留空，会自动取同物体上的 Button")]
    [SerializeField] private Button closeButton;

    [Header("场景")]
    [Tooltip("要隐藏（卸载）的场景名，必须和 Build Settings 里的名字一致")]
    [SerializeField] private string settingsSceneName = "SettingsPanel";

    private bool isClosing;

    private void Awake()
    {
        if (closeButton == null)
        {
            closeButton = GetComponent<Button>();
        }
    }

    private void Start()
    {
        if (closeButton == null)
        {
            Debug.LogError("[Seetings_Return] 没有找到关闭按钮：请把本脚本挂在 × 按钮上，或把按钮拖到 Close Button 字段。");
            enabled = false;
            return;
        }

        closeButton.onClick.AddListener(OnCloseClicked);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(OnCloseClicked);
        }
    }

    private void OnCloseClicked()
    {
        if (isClosing)
        {
            return;
        }

        Scene scene = SceneManager.GetSceneByName(settingsSceneName);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        // 如果设置场景是单独打开的（没有其它场景），卸载后会变成空场景，先挡住
        if (SceneManager.sceneCount <= 1)
        {
            Debug.LogWarning("[Seetings_Return] 当前只加载了设置场景，卸载后就没有场景了；请从游戏场景里打开设置。");
            return;
        }

        isClosing = true;

        AsyncOperation op = SceneManager.UnloadSceneAsync(scene);
        if (op != null)
        {
            op.completed += OnUnloaded;
        }
    }

    private void OnUnloaded(AsyncOperation op)
    {
        isClosing = false;
    }
}
