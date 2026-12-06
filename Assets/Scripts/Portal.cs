using UnityEngine;

/// <summary>每个传送门的配置；交互和场景切换由 PortalSystem 统一处理。</summary>
[DisallowMultipleComponent]
public class Portal : MonoBehaviour
{
    [SerializeField] private bool canEnter;
    [SerializeField] private string targetScene;
    [SerializeField] private string portalId;
    [SerializeField] private string targetPortalId;
    [SerializeField] private string promptText = "按 F 进入房间";

    public string TargetScene => targetScene;
    public string PortalId => portalId;
    public string TargetPortalId => targetPortalId;
    public string PromptText => promptText;
    public Vector3 ArrivalPosition
    {
        get
        {
            var grid = GetComponentInParent<Grid>();
            if (grid == null)
                foreach (var root in gameObject.scene.GetRootGameObjects())
                {
                    grid = root.GetComponentInChildren<Grid>();
                    if (grid != null) break;
                }
            return grid != null ? grid.GetCellCenterWorld(grid.WorldToCell(transform.position)) : transform.position;
        }
    }
    public bool IsAvailable => isActiveAndEnabled && canEnter &&
        !string.IsNullOrWhiteSpace(targetScene) && !string.IsNullOrWhiteSpace(targetPortalId);
}
