using Godot;

namespace SaleFish.View;

/// <summary>
/// 悬浮提示视图（prefab：Scenes/Tooltip.tscn，根 = 带背景的 Panel，内含一个 Label）。
/// 纯展示：不吃鼠标（Ignore）、默认隐藏；由 TooltipTrigger 实例化后调 <see cref="SetText"/>
/// 填文字，并按文字自适配面板尺寸。外观（背景色/圆角/字号/文字颜色/内边距）全在 prefab / 检查器里改。
/// </summary>
[GlobalClass]
public sealed partial class TooltipView : Panel
{
    /// <summary>文字距面板四边的内边距（SetText 时用它计算面板尺寸与文字位置）。</summary>
    [Export] public Vector2 Padding = new(16f, 10f);

    private Label? _label;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;   // 纯提示，不吞点击
        Visible = false;
        _label = GetNodeOrNull<Label>("Label");
        if (_label == null) GD.PushWarning("[TooltipView] 找不到 Label 子节点：tooltip 无文字显示。");
    }

    /// <summary>填提示文字（调用方已经本地化取词），并让面板尺寸贴合文字 + 内边距。</summary>
    public void SetText(string text)
    {
        if (_label == null) return;
        _label.Text = text;
        var labelSize = _label.GetCombinedMinimumSize();
        _label.Position = Padding;
        _label.Size = labelSize;
        Size = labelSize + Padding * 2f;
    }
}
