using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public class gameStart : MonoBehaviour
{
    [Header("开始按钮")]
    [Tooltip("“开始游戏”按钮。挂在按钮物体上时可以留空，会自动找同物体上的 Button")]
    [SerializeField] private Button startButton;

    [Header("目标场景")]
    [Tooltip("要加载的场景在 Build Settings 里的索引：0 = 菜单自己，1 = 游戏场景")]
    [SerializeField] private int gameSceneIndex = 1;

    private bool isLoading;

    private void Awake()
    {
        // 脚本直接挂在按钮上时，不需要在 Inspector 里拖引用
        if (startButton == null)
        {
            startButton = GetComponent<Button>();
        }
    }

    private void Start()
    {
        if (startButton == null)
        {
            Debug.LogError("[gameStart] 没找到“开始游戏”按钮：请把本脚本挂在按钮上，或把按钮拖到 Start Button 字段。");
            enabled = false;
            return;
        }

        startButton.onClick.AddListener(OnStartClicked);
    }

    private void OnDestroy()
    {
        // 和 Start 里成对移除，避免按钮被重复注册、点一次跑两遍
        if (startButton != null)
        {
            startButton.onClick.RemoveListener(OnStartClicked);
        }
    }

    private void OnStartClicked()
    {
        // 防连点：加载过程中再点也不会重复切场景
        if (isLoading)
        {
            return;
        }

        // 索引越界 = 场景没加进 Build Settings，或顺序不对
        if (gameSceneIndex < 0 || gameSceneIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError("[gameStart] 场景索引 " + gameSceneIndex + " 不存在。请打开 File > Build Settings，确认菜单场景在第 0 位、游戏场景在第 1 位。");
            return;
        }

        isLoading = true;

        // 如果之前有暂停逻辑（timeScale = 0），先恢复，否则新场景是静止的
        Time.timeScale = 1f;

        SceneManager.LoadScene(gameSceneIndex);

        // 想按名字加载也行，前提是场景名和 Build Settings 里完全一致：
        // SceneManager.LoadScene("SampleScene");
    }
}
