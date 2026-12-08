using System;
using UnityEngine;

/// <summary>
/// 全局日程，由会议、调查及夜晚剧情推进；切换房间不会重置。
/// 默认从第 1 天清晨开始，只有夜晚结束进入次日清晨时天数加一。
/// </summary>
[DefaultExecutionOrder(-90)]
[DisallowMultipleComponent]
public class DailyFlow : MonoBehaviour
{
    public static DailyFlow Instance { get; private set; }

    [SerializeField, Min(1)] private int initialDay = 1;
    [SerializeField] private DailyState initialState = DailyState.Dawn;

    public int CurrentDay { get; private set; } = 1;
    public DailyState CurrentState { get; private set; } = DailyState.Dawn;

    /// <summary>阶段改变后触发，参数为旧阶段、新阶段。初始化时不触发。</summary>
    public event Action<DailyState, DailyState> StateChanged;

    /// <summary>
    /// 天数改变后触发，参数为旧天数、新天数。
    /// 先通知天数，再通知阶段；回调中读取的天数与阶段均已更新。
    /// </summary>
    public event Action<int, int> DayChanged;

    private bool isChangingState;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetInstance() => Instance = null;

    // 未在场景中配置时自动创建，直接运行任意房间也能使用日程。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance()
    {
        if (Instance == null) new GameObject("DailyFlow").AddComponent<DailyFlow>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // 只移除重复组件，避免销毁同物体上的其他系统。
            Destroy(this);
            return;
        }

        Instance = this;
        CurrentDay = Mathf.Max(1, initialDay);
        CurrentState = Enum.IsDefined(typeof(DailyState), initialState) ? initialState : DailyState.Dawn;
        transform.SetParent(null, true);
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// 清晨→白天→黄昏→夜晚→次日清晨。
    /// 由清晨会议结束、开始晚会、结束晚会、夜晚事件播放完毕分别调用。
    /// 确认过夜应先播放夜晚事件，待事件结束后再推进至次日。
    /// </summary>
    public void AdvancePhase()
    {
        switch (CurrentState)
        {
            case DailyState.Dawn: TryChangeState(DailyState.Day); break;
            case DailyState.Day: TryChangeState(DailyState.Dusk); break;
            case DailyState.Dusk: TryChangeState(DailyState.Night); break;
            case DailyState.Night: TryChangeState(DailyState.Dawn); break;
        }
    }

    /// <summary>黄昏会议点选择返回调查，回到当天白天。</summary>
    public void ReturnToInvestigation()
    {
        if (CurrentState == DailyState.Dusk) TryChangeState(DailyState.Day);
    }

    /// <summary>
    /// 只允许顺序推进或黄昏返回白天。无变化、跳阶段、无效枚举和递归切换返回 false。
    /// 剧情完成回调宜指定目标阶段，避免重复回调连续推进多个阶段。
    /// </summary>
    public bool TryChangeState(DailyState nextState)
    {
        if (Instance != this || isChangingState || !CanChangeState(nextState)) return false;
        if (CurrentState == DailyState.Night && CurrentDay == int.MaxValue) return false;

        DailyState previousState = CurrentState;
        int previousDay = CurrentDay;
        CurrentState = nextState;
        if (previousState == DailyState.Night) CurrentDay++;

        isChangingState = true;
        try
        {
            if (previousDay != CurrentDay) DayChanged?.Invoke(previousDay, CurrentDay);
            StateChanged?.Invoke(previousState, CurrentState);
        }
        finally { isChangingState = false; }
        return true;
    }

    private bool CanChangeState(DailyState nextState)
    {
        switch (CurrentState)
        {
            case DailyState.Dawn: return nextState == DailyState.Day;
            case DailyState.Day: return nextState == DailyState.Dusk;
            case DailyState.Dusk: return nextState == DailyState.Night || nextState == DailyState.Day;
            case DailyState.Night: return nextState == DailyState.Dawn;
            default: return false;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
