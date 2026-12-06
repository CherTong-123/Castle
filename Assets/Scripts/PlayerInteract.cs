using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInteract : MonoBehaviour
{
    public Npc DialogueTarget { get; private set; }
    public event Action<Npc> DialogueTargetChanged;
    public Portal PortalTarget { get; private set; }
    public event Action<Portal> PortalTargetChanged;

    // 按碰撞体记录，避免同一个 NPC 的多个触发区互相覆盖。
    private readonly List<Collider2D> npcColliders = new List<Collider2D>();
    private readonly List<Collider2D> portalColliders = new List<Collider2D>();

    private void Update()
    {
        // NPC 被隐藏、禁用或销毁时，也需要清理交互目标。
        RefreshDialogueTarget();
        RefreshPortalTarget();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.isTrigger && other.GetComponentInParent<Npc>() != null)
        {
            if (!npcColliders.Contains(other)) npcColliders.Add(other);
            RefreshDialogueTarget();
        }
        if (other.CompareTag("Item")) Debug.Log("进入拾取区域");
        if (other.isTrigger && other.GetComponentInParent<Portal>() != null)
        {
            if (!portalColliders.Contains(other)) portalColliders.Add(other);
            RefreshPortalTarget();
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (npcColliders.Remove(other)) RefreshDialogueTarget();
        if (other.CompareTag("Item")) Debug.Log("离开拾取区域");
        if (portalColliders.Remove(other)) RefreshPortalTarget();
    }

    private void RefreshPortalTarget()
    {
        portalColliders.RemoveAll(collider => collider == null ||
            !collider.enabled || !collider.gameObject.activeInHierarchy);
        Portal nextTarget = null;
        foreach (var collider in portalColliders)
        {
            var portal = collider.GetComponentInParent<Portal>();
            if (portal != null && portal.isActiveAndEnabled)
            {
                nextTarget = portal;
                break;
            }
        }
        if (ReferenceEquals(PortalTarget, nextTarget)) return;
        PortalTarget = nextTarget;
        PortalTargetChanged?.Invoke(PortalTarget);
    }

    private void RefreshDialogueTarget()
    {
        npcColliders.RemoveAll(collider => collider == null ||
            !collider.enabled || !collider.gameObject.activeInHierarchy);

        Npc nextTarget = null;
        foreach (Collider2D collider in npcColliders)
        {
            Npc npc = collider.GetComponentInParent<Npc>();
            if (npc != null && npc.isActiveAndEnabled)
            {
                nextTarget = npc;
                break;
            }
        }

        // ReferenceEquals 也能识别已经被 Unity 销毁的旧目标。
        if (ReferenceEquals(DialogueTarget, nextTarget)) return;
        DialogueTarget = nextTarget;
        DialogueTargetChanged?.Invoke(DialogueTarget);
    }

    public void ClearTargets()
    {
        npcColliders.Clear();
        portalColliders.Clear();
        RefreshDialogueTarget();
        RefreshPortalTarget();
    }

    private void OnDisable() => ClearTargets();
}
