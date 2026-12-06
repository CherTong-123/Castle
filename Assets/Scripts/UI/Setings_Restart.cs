using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 点击“重新开始”按钮，返回 Build Settings 里的第 0 个场景（Scenes0，也就是 Start）。
///
/// 用法：
///   1. 把本脚本挂到 restart 按钮上（会自动取 Button），或者挂到 Canvas 上再拖按钮引用。
///   2. 目标场景默认是索引 0；如果你的 Start 场景不在第 0 位，改 Target Scene Index 即可。
/// </summary>
public class Restart : MonoBehaviour
{
    [Header("按钮")]
    [Tooltip("“重新开始”按钮。挂在按钮上时可以留空，会自动取同物体上的 Button")]
    [SerializeField] private Button restartButton;

    [Header("目标场景")]
    [Tooltip("要返回的场景索引：0 = Start（Scenes0）")]
    [SerializeField] private int targetSceneIndex = 0;

    private bool isLoading;

    private void Awake()
    {
        if (restartButton == null)
        {
            restartButton = GetComponent<Button>();
        }
    }

    private void Start()
    {
        if (restartButton == null)
        {
            Debug.LogError("[Restart] 没有找到“重新开始”按钮：请把本脚本挂在 restart 按钮上，或把按钮拖到 Restart Button 字段。");
            enabled = false;
            return;
        }

        restartButton.onClick.AddListener(OnRestartClicked);
    }

    private void OnDestroy()
    {
        if (restartButton != null)
        {
            restartButton.onClick.RemoveListener(OnRestartClicked);
        }
    }

    private void OnRestartClicked()
    {
        // 防连点
        if (isLoading)
        {
            return;
        }

        if (targetSceneIndex < 0 || targetSceneIndex >= SceneManager.sceneCountInBuildSettings)
        {
            Debug.LogError("[Restart] 场景索引 " + targetSceneIndex + " 不存在，请检查 File > Build Settings。");
            return;
        }

        isLoading = true;

        // 如果按钮是在暂停状态下点的，先把时间恢复，否则新场景是静止的
        Time.timeScale = 1f;

        SceneManager.LoadScene(targetSceneIndex);
    }
}
