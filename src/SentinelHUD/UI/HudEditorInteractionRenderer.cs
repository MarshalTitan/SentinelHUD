using System.Numerics;
using Dalamud.Bindings.ImGui;
using SentinelCore.Configuration;
using SentinelCore.UI;
using SentinelHUD.Core;

namespace SentinelHUD.UI;

/// <summary>
/// Owns all edit-mode pointer input. HUD windows use the same titleless, input-free geometry in both
/// modes, so editor chrome can never change their saved origin or reintroduce lock/unlock drift.
/// </summary>
public sealed class HudEditorInteractionRenderer(ConfigurationCoordinator<Configuration> configuration)
{
    private const int MaximumRegions = 8;
    private readonly List<EditRegion> group = new(MaximumRegions);
    private float ResizeHandleSize => configuration.Current.Layouts.Grip;
    private static readonly string[] WindowNames = Enumerable.Range(0, MaximumRegions)
        .Select(index => $"HUD editor {index}##SentinelHUD-Editor-{index}")
        .ToArray();
    private static readonly string[] Labels = ["Player", "Target", "Focus", "Target of Target", "Targeting Me", "Player Cast", "Target Cast", "Currencies"];
    private readonly ConfigurationCoordinator<Configuration> configuration = configuration;
    private readonly List<EditRegion> regions = new(MaximumRegions);
    private readonly NativeUiInputPartition partition = new();
    private HudModuleKind? selectedKind;
    private HudModuleKind? activeKind;
    private Vector2 dragStartMouse;
    private Vector2 dragStartPosition;
    private Vector2 dragStartSize;
    private float dragStartWidth;
    private float dragStartBarHeight;
    private int dragStartBarCount;
    private float dragStartArcHeight;
    private EditorResizeEdges resizeEdges;

    public void BeginFrame() => regions.Clear();

    public void Register(HudModuleKind kind, Vector2 minimum, Vector2 maximum, float configuredWidth,
        float configuredBarHeight, int renderedBarCount, bool arc = false,
        float arcHeight = 240f, float scale = 1f)
    {
        if (regions.Count >= MaximumRegions || maximum.X <= minimum.X || maximum.Y <= minimum.Y)
            return;
        regions.Add(new EditRegion(kind, minimum, maximum, configuredWidth, configuredBarHeight,
            renderedBarCount, arc, arcHeight, scale));
    }

    public void Draw(NativeUiOcclusionMask? nativeUi = null)
    {
        var blocked = nativeUi?.Contains(ImGui.GetMousePos()) == true;
        if (blocked) activeKind = null;
        for (var index = 0; index < regions.Count; index++)
        {
            var region = regions[index];
            if(GetModule(configuration.Current,region.Kind).FixedPosition)
            {
                if(activeKind==region.Kind)activeKind=null;
                DrawAffordances(region,false);
                continue;
            }
            var pieces = partition.Split(region.Minimum, region.Maximum, nativeUi);
            var hovered = false;
            for (var part = 0; part < pieces.Count; part++)
                hovered |= Draw(region, partition.Name(WindowNames[index], part), pieces[part], blocked);
            DrawAffordances(region, hovered || activeKind == region.Kind);
        }
    }

    private bool Draw(EditRegion region, string name, ScreenRectangle visible, bool blocked)
    {
        var size = new Vector2(visible.Width, visible.Height);
        ImGui.SetNextWindowPos(new Vector2(visible.Left, visible.Top), ImGuiCond.Always);
        ImGui.SetNextWindowSize(size, ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        try
        {
            var flags = ImGuiWindowFlags.NoDecoration
                                           | ImGuiWindowFlags.NoMove
                                           | ImGuiWindowFlags.NoSavedSettings
                                           | ImGuiWindowFlags.NoDocking
                                           | ImGuiWindowFlags.NoNav
                                           | ImGuiWindowFlags.NoFocusOnAppearing
                                           | ImGuiWindowFlags.NoBringToFrontOnFocus
                                           | ImGuiWindowFlags.NoBackground;
            if (blocked) flags |= ImGuiWindowFlags.NoInputs;
            var began = ImGui.Begin(name, flags);
            try
            {
                if (!began)
                    return false;

                ImGui.InvisibleButton("##EditModule", size);
                var hovered = !blocked && ImGui.IsItemHovered();
                var mouse = ImGui.GetMousePos();
                var hoveredEdges = GetResizeEdges(region, mouse);
                if (hovered)
                    ImGui.SetMouseCursor(GetCursor(hoveredEdges));

                if (!blocked && ImGui.IsItemActivated())
                {
                    group.Clear();
                    var id=GetModule(configuration.Current,region.Kind).MoveGroup;
                    foreach(var other in regions)
                    {
                        var item=GetModule(configuration.Current,other.Kind);
                        if(!item.FixedPosition && (other.Kind==region.Kind || id!=0 && item.MoveGroup==id))
                            group.Add(other);
                    }
                    selectedKind = region.Kind;
                    activeKind = region.Kind;
                    resizeEdges = hoveredEdges;
                    dragStartMouse = mouse;
                    dragStartPosition = region.Minimum;
                    dragStartSize = region.Maximum - region.Minimum;
                    dragStartWidth = region.ConfiguredWidth;
                    dragStartBarHeight = region.ConfiguredBarHeight;
                    dragStartBarCount = region.RenderedBarCount;
                    dragStartArcHeight = region.ArcHeight;
                }

                if (!blocked && activeKind == region.Kind && ImGui.IsItemActive())
                    ApplyDrag(region, mouse - dragStartMouse);
                else if (activeKind == region.Kind && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
                    activeKind = null;

                return hovered;
            }
            finally
            {
                ImGui.End();
            }
        }
        finally
        {
            ImGui.PopStyleVar(3);
        }
    }

    private void ApplyDrag(EditRegion region, Vector2 delta)
    {
        if (delta.LengthSquared() < 0.01f)
            return;

        var viewport = ImGui.GetMainViewport();
        if (resizeEdges != EditorResizeEdges.None)
        {
            var result = region.Arc
                ? ArcBarGeometry.Resize(dragStartWidth, dragStartArcHeight, region.Scale,
                    resizeEdges, delta, dragStartPosition, dragStartSize, viewport.WorkPos, viewport.WorkSize)
                : LayoutPolicy.ResizeFromEdges(dragStartWidth, dragStartBarHeight,
                    dragStartBarCount, resizeEdges, delta, dragStartPosition, dragStartSize,
                    viewport.WorkPos, viewport.WorkSize, region.Kind == HudModuleKind.CurrencyTracker
                        ? HudSizingPolicy.CurrencyMinimumWidth : HudSizingPolicy.MinimumWidth);
            configuration.Update(config =>
            {
                var module = GetModule(config, region.Kind);
                module.Width = result.Width;
                if (region.Arc) module.ArcHeight = result.BarHeight;
                else module.BarHeight = result.BarHeight;
                module.Layout.AnchorX = result.Layout.AnchorX;
                module.Layout.AnchorY = result.Layout.AnchorY;
            }, TimeSpan.FromMilliseconds(650));
            return;
        }

        var book=configuration.Current.Layouts;
        if(book.Snap)
            delta=LayoutBook.SnapToGrid(dragStartPosition+delta,viewport.WorkPos,book.Grid)-dragStartPosition;
        foreach(var peer in group)
            delta=LayoutBook.ClampGroupDelta(delta,peer.Minimum,peer.Maximum,viewport.WorkPos,viewport.WorkSize);
        configuration.Update(config =>
        {
            foreach(var peer in group)
            {
                var m=GetModule(config,peer.Kind);
                if(m.FixedPosition)continue;
                var layout=LayoutPolicy.ToNormalizedPosition(peer.Minimum+delta,
                    viewport.WorkPos,viewport.WorkSize,peer.Maximum-peer.Minimum);
                m.Layout.AnchorX=layout.AnchorX;
                m.Layout.AnchorY=layout.AnchorY;
            }
        },TimeSpan.FromMilliseconds(650));
    }

    private void DrawAffordances(EditRegion region, bool activeOrHovered)
    {
        var selected = selectedKind == region.Kind;
        var colour = selected || activeOrHovered
            ? ImGui.ColorConvertFloat4ToU32(Appearance.Resolve((int)configuration.Current.Appearance.ConfigurationTheme) == Obsidian.Theme
                ? Obsidian.Color(Obsidian.Mint) : SentinelPalette.HeaderGold)
            : ImGui.GetColorU32(ImGuiCol.TextDisabled);
        var drawList = ImGui.GetForegroundDrawList();
        var collision=false;
        foreach(var peer in regions)
            if(peer.Kind!=region.Kind && LayoutBook.Collision(region.Minimum, region.Maximum, peer.Minimum,peer.Maximum))
                collision=true;
        var fixedPanel=GetModule(configuration.Current,region.Kind).FixedPosition;
        if(collision)colour=ImGui.ColorConvertFloat4ToU32(Obsidian.Color(Obsidian.Gold));
        if(activeOrHovered && configuration.Current.Layouts.Guides)
        {
            var view=ImGui.GetMainViewport();
            var center=(region.Minimum+region.Maximum)/2;
            var mid=view.WorkPos+view.WorkSize/2;
            drawList.AddLine(new(mid.X,view.WorkPos.Y),new(mid.X,view.WorkPos.Y+view.WorkSize.Y),colour);
            drawList.AddLine(new(view.WorkPos.X,mid.Y),new(view.WorkPos.X+view.WorkSize.X,mid.Y),colour);
            foreach(var peer in regions)
            {
                if(peer.Kind==region.Kind)continue;
                var pc=(peer.Minimum+peer.Maximum)/2;
                if(MathF.Abs(pc.X-center.X)<4)drawList.AddLine(new(pc.X,center.Y),pc,colour,2);
                if(MathF.Abs(pc.Y-center.Y)<4)drawList.AddLine(new(center.X,pc.Y),pc,colour,2);
            }
        }
        drawList.AddRect(region.Minimum, region.Maximum, colour, 3f,
            ImDrawFlags.None, selected ? 2f : 1f);
        drawList.AddRectFilled(
            new Vector2(region.Maximum.X - 5f, region.Minimum.Y + 5f),
            new Vector2(region.Maximum.X - 2f, region.Maximum.Y - 5f),
            colour,
            1f);
        drawList.AddRectFilled(
            new Vector2(region.Minimum.X + 5f, region.Maximum.Y - 5f),
            new Vector2(region.Maximum.X - 5f, region.Maximum.Y - 2f),
            colour,
            1f);
        drawList.AddTriangleFilled(region.Maximum - new Vector2(11f, 2f),
            region.Maximum - new Vector2(2f, 11f), region.Maximum - new Vector2(2f, 2f), colour);
        drawList.AddText(region.Minimum + new Vector2(5f, 3f), colour, Labels[(int)region.Kind]+
            (fixedPanel?" · Locked":"")+(collision?" · Overlap":""));
    }

    private EditorResizeEdges GetResizeEdges(EditRegion region, Vector2 mouse)
    {
        var edges = EditorResizeEdges.None;
        if (mouse.X <= region.Minimum.X + ResizeHandleSize)
            edges |= EditorResizeEdges.Left;
        else if (mouse.X >= region.Maximum.X - ResizeHandleSize)
            edges |= EditorResizeEdges.Right;
        if (mouse.Y <= region.Minimum.Y + ResizeHandleSize)
            edges |= EditorResizeEdges.Top;
        else if (mouse.Y >= region.Maximum.Y - ResizeHandleSize)
            edges |= EditorResizeEdges.Bottom;
        return edges;
    }

    private static ImGuiMouseCursor GetCursor(EditorResizeEdges edges)
    {
        var horizontal = edges.HasFlag(EditorResizeEdges.Left)
                         || edges.HasFlag(EditorResizeEdges.Right);
        var vertical = edges.HasFlag(EditorResizeEdges.Top)
                       || edges.HasFlag(EditorResizeEdges.Bottom);
        if (horizontal && vertical)
        {
            var northWestSouthEast = edges.HasFlag(EditorResizeEdges.Left)
                                     && edges.HasFlag(EditorResizeEdges.Top)
                                     || edges.HasFlag(EditorResizeEdges.Right)
                                     && edges.HasFlag(EditorResizeEdges.Bottom);
            return northWestSouthEast ? ImGuiMouseCursor.ResizeNwse : ImGuiMouseCursor.ResizeNesw;
        }
        if (horizontal)
            return ImGuiMouseCursor.ResizeEw;
        if (vertical)
            return ImGuiMouseCursor.ResizeNs;
        return ImGuiMouseCursor.Hand;
    }

    private static HudModuleConfiguration GetModule(Configuration config, HudModuleKind kind)
        => kind switch
        {
            HudModuleKind.Player => config.Player,
            HudModuleKind.Target => config.Target,
            HudModuleKind.FocusTarget => config.FocusTarget,
            HudModuleKind.TargetOfTarget => config.TargetOfTarget,
            HudModuleKind.PlayerCast => config.PlayerCast,
            HudModuleKind.TargetCast => config.TargetCast,
            HudModuleKind.CurrencyTracker => config.CurrencyTracker,
            _ => config.TargetingMeCounter,
        };

    private readonly record struct EditRegion(
        HudModuleKind Kind,
        Vector2 Minimum,
        Vector2 Maximum,
        float ConfiguredWidth,
        float ConfiguredBarHeight,
        int RenderedBarCount,
        bool Arc,
        float ArcHeight,
        float Scale);
}

