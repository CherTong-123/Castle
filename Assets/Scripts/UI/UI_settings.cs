using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 点击 UI 场景里的“设置”按钮，把 SettingsPanel 场景**叠加**加载到当前场景上（不销毁游戏场景）。
/// 再点 × 时由 Seetings_Return 把 SettingsPanel 卸载掉，于是就“隐藏”了。
///
/// 注意：UI 是 DontDestroyOnLoad 的，这个脚本会一直活着，所以不要用一次性开关挡住后续点击。
/// </summary>
public class UI_settings : MonoBehaviour
{
    [Header("按钮")]
    [Tooltip("UI 场景里的“设置”按钮。挂在按钮上时可以留空，会自动取同物体上的 Button")]
    [SerializeField] private Button settingsButton;

    [Header("场景")]
    [Tooltip("要打开的场景名，必须和 Build Settings 里的名字完全一致")]
    [SerializeField] private string settingsSceneName = "SettingsPanel";

    private bool isLoading;

    private void Awake()
    {
        if (settingsButton == null)
        {
            settingsButton = GetComponent<Button>();
        }
    }

    private void Start()
    {
        if (settingsButton == null)
        {
            Debug.LogError("[UI_settings] 没有找到“设置”按钮：请把本脚本挂在 settings 按钮上，或把按钮拖到 Settings Button 字段。");
            enabled = false;
            return;
        }

        settingsButton.onClick.AddListener(OnSettingsClicked);
    }

    private void OnDestroy()
    {
        if (settingsButton != null)
        {
            settingsButton.onClick.RemoveListener(OnSettingsClicked);
        }
    }

    private void OnSettingsClicked()
    {
        if (string.IsNullOrEmpty(settingsSceneName))
        {
            Debug.LogError("[UI_settings] 场景名为空，请检查 Inspector 里的 Settings Scene Name。");
            return;
        }

        // 已经打开了，就不重复加载
        Scene opened = SceneManager.GetSceneByName(settingsSceneName);
        if (opened.IsValid() && opened.isLoaded)
        {
            return;
        }

        if (isLoading)
        {
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(settingsSceneName))
        {
            Debug.LogError("[UI_settings] 无法加载场景「" + settingsSceneName + "」，请打开 File > Build Settings 确认已经把它加进去。");
            return;
        }

        isLoading = true;

        AsyncOperation op = SceneManager.LoadSceneAsync(settingsSceneName, LoadSceneMode.Additive);
        if (op == null)
        {
            isLoading = false;
            return;
        }

        op.completed += OnSettingsLoaded;
    }

    private void OnSettingsLoaded(AsyncOperation op)
    {
        isLoading = false;

        Scene scene = SceneManager.GetSceneByName(settingsSceneName);
        if (!scene.IsValid() || !scene.isLoaded)
        {
            return;
        }

        // 设置场景自带摄像机和 AudioListener，叠加进来会和游戏场景重复，
        // 会把游戏画面盖掉、还会报 “2 audio listeners”，这里直接关掉。
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Camera cam in root.GetComponentsInChildren<Camera>(true))
            {
                cam.gameObject.SetActive(false);
            }

            foreach (AudioListener listener in root.GetComponentsInChildren<AudioListener>(true))
            {
                listener.enabled = false;
            }
        }
    }
}
