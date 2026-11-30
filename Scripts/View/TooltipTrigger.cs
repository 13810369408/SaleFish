using Godot;
using SaleFish.Localization;

namespace SaleFish.View;

/// <summary>
/// 悬浮提示触发器：作为「需要 tooltip 的控件」的子节点挂上去——一个铺满父控件的透明热区，
/// 不画任何东西，只探测鼠标进出。检查器里填：
///   ▪ TooltipPrefab：要显示的提示预制体（根需挂 TooltipView，如 Scenes/Tooltip.tscn）；
///   ▪ TooltipKey：提示文字对应的本地化 key（显示前经 Localizer.T 取译文，切语言自动隐藏）；
///   ▪ TooltipDelay：鼠标悬停多久后显示（秒，可每处不同）。
/// 悬停满 <see cref="TooltipDelay"/> 后把预制体实例放到鼠标附近（顶层 Control 之下、高 z_index，
/// 保证盖住其它行），移出即隐藏。所有给玩家看的文字都走 TooltipKey 本地化，不直接写死。
/// </summary>
[GlobalClass]
public sealed partial class TooltipTrigger : Control
{
    /// <summary>要显示的提示预制体（根节点需挂 TooltipView 脚本）。</summary>
    [Export] public PackedScene? TooltipPrefab;

    /// <summary>提示文字对应的本地化 key（如 "encyclopedia.tooltip.size"）。</summary>
    [Export] public string? TooltipKey;

    /// <summary>鼠标悬停多久后显示（秒）；0 = 立即显示。</summary>
    [Export] public float TooltipDelay = 0.5f;

    /// <summary>提示框左上角相对鼠标位置的像素偏移。</summary>
    [Export] public Vector2 CursorOffset = new(16f, 16f);

    private Timer? _timer;
    private TooltipView? _tooltip;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;         // 透明热区：探测鼠标进出
        SetAnchorsPreset(LayoutPreset.FullRect);    // 铺满父控件（row）
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        Localizer.LanguageChanged += OnLanguageChanged;

        _timer = new Timer { OneShot = true };
        AddChild(_timer);
        _timer.Timeout += ShowTooltip;
    }

    public override void _ExitTree()
    {
        if (_timer != null) _timer.Timeout -= ShowTooltip;
        Localizer.LanguageChanged -= OnLanguageChanged;
        if (_tooltip != null && GodotObject.IsInstanceValid(_tooltip))
            _tooltip.QueueFree();
    }

    private void OnMouseEntered()
    {
        if (TooltipPrefab == null || string.IsNullOrEmpty(TooltipKey) || _timer == null) return;
        _timer.Stop();
        if (TooltipDelay <= 0f)
        {
            ShowTooltip();   // 延迟 0 = 立即显示（Timer 要求 WaitTime > 0，不能设 0）
            return;
        }
        _timer.WaitTime = TooltipDelay;
        _timer.Start();
    }

    private void OnMouseExited()
    {
        _timer?.Stop();
        HideTooltip();
    }

    private void OnLanguageChanged() => HideTooltip();   // 语言变了先隐藏，下次悬停按新译文重显示

    private void ShowTooltip()
    {
        if (TooltipPrefab == null || string.IsNullOrEmpty(TooltipKey)) return;
        EnsureTooltip();
        if (_tooltip == null) return;

        _tooltip.SetText(Localizer.T(TooltipKey));
        _tooltip.Visible = true;
        UpdateTooltipPosition();
    }

    /// <summary>tooltip 显示期间每帧跟随鼠标（保持 <see cref="CursorOffset"/> 偏移并 clamp 在视口内）。</summary>
    public override void _Process(double delta)
    {
        if (_tooltip != null && GodotObject.IsInstanceValid(_tooltip) && _tooltip.Visible)
            UpdateTooltipPosition();
    }

    /// <summary>把 tooltip 定位到鼠标附近（顶层 Control 本地坐标 + CursorOffset，clamp 到视口内）。</summary>
    private void UpdateTooltipPosition()
    {
        if (_tooltip == null) return;
        var host = FindTopControl();
        var local = host != null
            ? host.GetGlobalTransformWithCanvas().AffineInverse() * GetGlobalMousePosition()
            : GetGlobalMousePosition();
        var size = _tooltip.Size;                          // SetText 已按文字定好尺寸
        var viewportSize = GetViewportRect().Size;
        var pos = local + CursorOffset;
        pos.X = Mathf.Clamp(pos.X, 0f, Mathf.Max(0f, viewportSize.X - size.X));
        pos.Y = Mathf.Clamp(pos.Y, 0f, Mathf.Max(0f, viewportSize.Y - size.Y));
        _tooltip.Position = pos;
    }

    private void HideTooltip()
    {
        if (_tooltip != null && GodotObject.IsInstanceValid(_tooltip))
            _tooltip.Visible = false;
    }

    /// <summary>惰性实例化 tooltip 并挂到顶层 Control 之下（保证渲染在其它行之上）。</summary>
    private void EnsureTooltip()
    {
        if (_tooltip != null && GodotObject.IsInstanceValid(_tooltip)) return;
        if (TooltipPrefab == null) return;

        var inst = TooltipPrefab.Instantiate();
        if (inst is not TooltipView view)
        {
            GD.PushWarning("[TooltipTrigger] TooltipPrefab 的根节点需挂 TooltipView 脚本。");
            if (GodotObject.IsInstanceValid(inst)) inst.QueueFree();
            return;
        }
        (FindTopControl() ?? this).AddChild(view);
        view.ZIndex = 1000;   // 顶层 Control 里也压在最上面
        _tooltip = view;
    }

    /// <summary>往上找到最顶层的 Control（UI 根），tooltip 挂它下面才不会被别的行/面板盖住。</summary>
    private Control? FindTopControl()
    {
        var node = GetParent();
        Control? top = null;
        while (node is Control c)
        {
            top = c;
            node = c.GetParent();
        }
        return top;
    }
}
