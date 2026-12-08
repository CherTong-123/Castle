using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// 固定 UI：除了 Start 场景，其它场景都要显示。
///
/// 做法：
///   1. 本脚本挂在 UI 场景的 Canvas 上。
///   2. UI 场景第一次被加载后，Canvas 会变成 DontDestroyOnLoad，切场景时不会被销毁。
///   3. 之后每次切场景，脚本自动判断：如果当前是 Start 就隐藏，其它场景就显示；
///      如果 UI 还没加载过，就自动把 UI 场景叠加加载进来。
///
/// 前提：File > Build Settings 里必须把 UI 场景加进去，否则加载会失败。
/// </summary>
public class UI : MonoBehaviour
{
    /// <summary>UI 场景在 Build Settings 里的名字。</summary>
    public const string UISceneName = "UI";

    /// <summary>不显示 UI 的场景名。</summary>
    public const string HiddenSceneName = "Start";

    /// <summary>全局唯一实例，别的脚本可以用 UI.Instance 访问。</summary>
    public static UI Instance { get; private set; }

    private static bool isLoadingUI;
    private static EventSystem persistentEventSystem;

    private void Awake()
    {
        // 防止重复加载出两份 UI
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // 整个 Canvas 跟着走，切场景不会被销毁
        DontDestroyOnLoad(transform.root.gameObject);

        // EventSystem 也要一起保留，否则 UI 不会被点击响应
        KeepEventSystem();

        // 如果当前就在 Start 场景，先隐藏
        SetVisible(SceneManager.GetActiveScene().name != HiddenSceneName);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>显示或隐藏整个 UI。</summary>
    public void SetVisible(bool visible)
    {
        GameObject root = transform.root.gameObject;
        if (root.activeSelf != visible)
        {
            root.SetActive(visible);
        }
    }

    /// <summary>把 UI 场景里的 EventSystem 也设为跨场景保留。</summary>
    private void KeepEventSystem()
    {
        if (persistentEventSystem != null)
        {
            return;
        }

        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            EventSystem es = root.GetComponentInChildren<EventSystem>(true);
            if (es != null)
            {
                persistentEventSystem = es;
                DontDestroyOnLoad(es.transform.root.gameObject);
                return;
            }
        }
    }

    // ---------------- 自动加载 / 自动显隐 ----------------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // 先移除再添加，避免编辑器里重复订阅
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Start 场景：隐藏 UI
        if (scene.name == HiddenSceneName)
        {
            if (Instance != null)
            {
                Instance.SetVisible(false);
                DisableExtraEventSystems();
            }

            return;
        }

        // 其它场景：有 UI 就显示
        if (Instance != null)
        {
            Instance.SetVisible(true);
            DisableExtraEventSystems();
            return;
        }

        // 还没有 UI：叠加加载 UI 场景
        if (isLoadingUI)
        {
            return;
        }

        if (SceneManager.GetSceneByName(UISceneName).isLoaded)
        {
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(UISceneName))
        {
            Debug.LogError("[UI] 无法加载场景「" + UISceneName + "」，请打开 File > Build Settings 把它加进去。");
            return;
        }

        isLoadingUI = true;

        AsyncOperation op = SceneManager.LoadSceneAsync(UISceneName, LoadSceneMode.Additive);
        if (op == null)
        {
            isLoadingUI = false;
            return;
        }

        op.completed += OnUILoaded;
    }

    private static void OnUILoaded(AsyncOperation op)
    {
        isLoadingUI = false;
    }

    /// <summary>新场景可能自带 EventSystem，和我们的重复，关掉多余的。</summary>
    private static void DisableExtraEventSystems()
    {
        if (persistentEventSystem == null)
        {
            return;
        }

        foreach (EventSystem es in Object.FindObjectsOfType<EventSystem>())
        {
            if (es != persistentEventSystem)
            {
                es.gameObject.SetActive(false);
            }
        }
    }
}
