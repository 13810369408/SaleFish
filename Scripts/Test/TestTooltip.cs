using System.Linq;
using Godot;
using SaleFish.Localization;
using SaleFish.View;

namespace SaleFish.Test;

/// <summary>
/// 图鉴属性行的 tooltip 功能测试：实例化正式 prefab Scenes/MenuUi.tscn（不代码创建），
/// 验证除 NameRow/FishBadge 外的 7 个属性行（Size/Price/Tag/Area/Deapth/Hook/Lure）左右两页共 14 处
/// 都挂上了 TooltipTrigger（prefab + 本地化 key + 延迟）。再对单个触发器做行为验证：
/// 悬停满延迟后显示 TooltipView 并填入本地化译文，移出即隐藏。
/// 运行方式：godot --headless --path &lt;project&gt; res://Scenes/TestTooltip.tscn --quit-after 240
/// </summary>
public sealed partial class TestTooltip : Node
{
    private int _passed;
    private int _failed;

    public override async void _Ready()
    {
        var scene = ResourceLoader.Load<PackedScene>("res://Scenes/MenuUi.tscn");
        var root = scene.Instantiate();
        AddChild(root);

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        // ---- 1. 结构：14 个触发器，7 种 key 各出现两次（左右页），prefab + key + 延迟都填了 ----
        var triggers = root.FindChildren("TooltipTrigger", "Control", true).OfType<TooltipTrigger>().ToList();
        Check("属性行触发器共 14 处（7 行 × 左右两页）", triggers.Count == 14);
        var byKey = triggers.GroupBy(t => t.TooltipKey).ToDictionary(g => g.Key ?? "", g => g.Count());
        Check("7 种 tooltip key 各出现 2 次（encyclopedia.tooltip.*）",
            byKey.Count == 7 && byKey.All(kv => kv.Key.StartsWith("encyclopedia.tooltip.") && kv.Value == 2));
        Check("每个触发器都填了 TooltipPrefab", triggers.All(t => t.TooltipPrefab != null));
        Check("每个触发器都有本地化 key", triggers.All(t => !string.IsNullOrEmpty(t.TooltipKey)));
        Check("触发器铺满所在行（FullRect 锚点）",
            triggers.All(t => t.AnchorLeft == 0f && t.AnchorTop == 0f && t.AnchorRight == 1f && t.AnchorBottom == 1f));
        Check("所有触发器可见（visible=true，不可见的 Control 不参与鼠标拾取）", triggers.All(t => t.Visible));
        Check("NameRow / FishBadge 不挂 tooltip",
            root.GetNodeOrNull("MenuPanel/Center/Book/LeftPage/NameRow/TooltipTrigger") == null
            && root.GetNodeOrNull("MenuPanel/Center/Book/LeftPage/FishBadge/TooltipTrigger") == null);

        // ---- 2. 行为：悬停（延迟 0）→ 显示并填入本地化译文；移出 → 隐藏 ----
        var sizeTrigger = root.GetNode<TooltipTrigger>("MenuPanel/Center/Book/LeftPage/SizeRow/TooltipTrigger");
        sizeTrigger.TooltipDelay = 0f;
        sizeTrigger.EmitSignal(Control.SignalName.MouseEntered);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

        var tooltip = root.GetNodeOrNull<TooltipView>("Tooltip");
        var label = tooltip?.GetNodeOrNull<Label>("Label");
        var expected = Localizer.Lookup("encyclopedia.tooltip.size");   // Lookup 缺 key 返回 null（T 会回退 key 本身，测不出缺 key）
        Check("悬停后创建并显示 TooltipView", tooltip != null && tooltip.Visible);
        Check("tooltip 文字 = 本地化译文（size，非 fallback key）",
            label != null && expected != null && label.Text == expected);

        sizeTrigger.EmitSignal(Control.SignalName.MouseExited);
        Check("移出后隐藏", tooltip != null && !tooltip.Visible);

        GD.Print($"[TooltipTest] PASS={_passed} FAIL={_failed}");
        GD.Print(_failed == 0 ? "[TooltipTest] ALL PASSED" : "[TooltipTest] HAS FAILURES");
        GetTree().Quit(_failed == 0 ? 0 : 1);
    }

    private void Check(string name, bool cond)
    {
        if (cond) { _passed++; GD.Print($"[PASS] {name}"); }
        else { _failed++; GD.Print($"[FAIL] {name}"); }
    }
}
