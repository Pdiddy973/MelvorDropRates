using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Components.CombatLoot;
using GamesByMalcs.Melvor2.Components.ItemOpening;
using GamesByMalcs.Melvor2.Entities.Thieving;
using GamesByMalcs.Melvor2.InfoIcons;
using GamesByMalcs.Melvor2.InfoTables;
using GamesByMalcs.Melvor2.Localization;
using Godot;
using MelvorModLoader;

namespace DropRate;

/// <summary>
/// Shows the drop chances of drop tables, chests, skill rewards and the like as the game does ("0.13%"), as a rate
/// ("1/750"), or both ("0.13% (1/750)"). The choice is made in a small window in the Mods menu and kept in
/// settings.json next to the mod.
/// </summary>
public class DropRateMod : IMod
{
    public enum Mode { Percent, Rate, Both }

    sealed class Settings
    {
        [JsonConverter(typeof(JsonStringEnumConverter<Mode>))]
        public Mode Mode { get; set; } = Mode.Both;
    }

    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    /// <summary>The game's views that show a drop chance, each with its chance label.</summary>
    static readonly (Type View, PropertyInfo? Label)[] s_owners =
    {
        (typeof(ItemDropView), typeof(ItemDropView).GetProperty("DropChance", Private)),
        (typeof(CurrencyDropView), typeof(CurrencyDropView).GetProperty("DropChance", Private)),
        (typeof(DropItemInfoIcon), typeof(DropItemInfoIcon).GetProperty("ChanceLabel", Private)),
        (typeof(InfoIcon), typeof(InfoIcon).GetProperty("ChanceLabel", Private)),
        (typeof(ProducesItemRow), typeof(ProducesItemRow).GetProperty("Chance", Private)),
        (typeof(ProducesCurrencyRow), typeof(ProducesCurrencyRow).GetProperty("Chance", Private)),
        (typeof(ViewThievingDropsModal), typeof(ViewThievingDropsModal).GetProperty("CurrencyChanceDoubleLabel", Private)),
        (typeof(ViewThievingDropsModal), typeof(ViewThievingDropsModal).GetProperty("CommonDoubleLabel", Private)),
        (typeof(ViewThievingDropsModal), typeof(ViewThievingDropsModal).GetProperty("RareDoubleLabel", Private)),
    };
    static readonly Regex s_percentPlace = new(@"\{0:P(\d*)\}", RegexOptions.CultureInvariant);

    ModContext _ctx = null!;
    string _settingsFile = "";
    Settings _settings = new();
    bool _hooked;
    /// <summary>The drop chance labels in the tree.</summary>
    readonly HashSet<Label> _labels = new();
    readonly List<Label> _gone = new();
    readonly HashSet<string> _told = new();
    Window? _window;

    public void OnLoad(ModContext ctx)
    {
        _ctx = ctx;
        _settingsFile = Path.Combine(ctx.Directory, "settings.json");
        try { if (File.Exists(_settingsFile)) _settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(_settingsFile)) ?? new(); }
        catch (Exception) { _settings = new(); }
        if (!Enum.IsDefined(_settings.Mode)) _settings.Mode = Mode.Both;
        ctx.AddWindow(Lang.T("Drop Rate"), ToggleWindow);
        ctx.Frame += Tick;
        foreach (var (view, label) in s_owners)
            if (label == null) Once($"{view.Name} has no chance label: its drop chances stay as the game shows them");
    }

    void Tick()
    {
        try
        {
            if (!_hooked && Engine.GetMainLoop() is SceneTree tree)
            {
                _hooked = true;
                tree.NodeAdded += Added;
                Collect(tree.Root);
            }
            foreach (Label label in _labels)
            {
                if (!GodotObject.IsInstanceValid(label) || !label.IsInsideTree()) { _gone.Add(label); continue; }
                if (!label.IsVisibleInTree()) continue;
                if (label is PercentLabel percent) Write(percent);
                else if (label is DoubleFormattedLabel formatted) Write(formatted);
            }
            foreach (Label label in _gone) { _labels.Remove(label); _spots.Remove(label); }
            _gone.Clear();
        }
        catch (Exception e) { Once("the drop rates could not be shown: " + e.Message); }
    }

    void Collect(Node node)
    {
        if (node is PercentLabel or DoubleFormattedLabel) Added(node);
        foreach (Node child in node.GetChildren(includeInternal: true)) Collect(child);
    }

    /// <summary>
    /// Keeps a label that is a drop chance: of a drop table row, a drop icon, a reward icon, a chance row of a skill's
    /// Output table ("Ash 25.00%"), or a loot table's header in the Thieving drops window ("Common (15.00%)").
    /// </summary>
    void Added(Node node)
    {
        if (node is not (PercentLabel or DoubleFormattedLabel) || _labels.Contains((Label)node)) return;
        for (Node? owner = node.GetParent(); owner != null; owner = owner.GetParent())
        {
            bool known = false;
            foreach (var (view, chance) in s_owners)
            {
                if (!view.IsInstanceOfType(owner)) continue;
                known = true;
                if (!ReferenceEquals(chance?.GetValue(owner), node)) continue;
                if (s_iconOf.TryGetValue(view, out PropertyInfo? image) && image?.GetValue(owner) is Control icon)
                    _spots[(Label)node] = new Spot(icon);
                _labels.Add((Label)node);
                return;
            }
            if (known) return;
        }
    }

    /// <summary>The picture of each icon type, which its chance label is centred over.</summary>
    static readonly Dictionary<Type, PropertyInfo?> s_iconOf = new()
    {
        [typeof(DropItemInfoIcon)] = typeof(DropItemInfoIcon).GetProperty("Icon", Private),
        [typeof(InfoIcon)] = typeof(InfoIcon).GetProperty("Icon", Private),
    };

    /// <summary>An icon's chance label: the picture it belongs over, and its place before the mod moved it.</summary>
    sealed class Spot(Control icon)
    {
        public Control Icon { get; } = icon;
        public bool Moved;
        public Vector2 Start;
        public HorizontalAlignment Alignment;
    }

    /// <summary>The icons' chance labels.</summary>
    readonly Dictionary<Label, Spot> _spots = new();

    void Write(PercentLabel label)
    {
        if (label.IsEmpty || label.Value <= 0) return;
        string text = Shown(label.Value, label.Decimals);
        if (label.Text != text) label.Text = text;
        if (_spots.TryGetValue(label, out Spot? spot)) Center(label, spot);
    }

    /// <summary>Centres an icon's chance label over the icon's picture; the percent alone keeps the game's place.</summary>
    void Center(Label label, Spot spot)
    {
        if (_settings.Mode == Mode.Percent)
        {
            if (!spot.Moved) return;
            spot.Moved = false;
            label.HorizontalAlignment = spot.Alignment;
            label.Position = spot.Start;
            return;
        }
        if (!GodotObject.IsInstanceValid(spot.Icon) || !spot.Icon.IsVisibleInTree()) return;
        if (!spot.Moved)
        {
            spot.Moved = true;
            spot.Start = label.Position;
            spot.Alignment = label.HorizontalAlignment;
        }
        label.HorizontalAlignment = HorizontalAlignment.Center;
        Rect2 icon = spot.Icon.GetGlobalRect(), own = label.GetGlobalRect();
        float x = icon.GetCenter().X - own.Size.X / 2;
        if (Math.Abs(own.Position.X - x) > 0.5f) label.GlobalPosition = new Vector2(x, label.GlobalPosition.Y);
    }

    /// <summary>A header or an Output row: the game's text with its percent written the chosen way.</summary>
    void Write(DoubleFormattedLabel label)
    {
        string format = label.FormatString;
        if (label.Value <= 0 || string.IsNullOrEmpty(format)) return;
        Match place = s_percentPlace.Match(format);
        if (!place.Success) return;
        int decimals = place.Groups[1].Value == "" ? 2 : int.Parse(place.Groups[1].Value);
        string text;
        try
        {
            string before = string.Format(Locale.Current, format[..place.Index], label.Value);
            string after = string.Format(Locale.Current, format[(place.Index + place.Length)..], label.Value);
            text = before + Shown(label.Value, decimals) + after;
        }
        catch (FormatException) { return; }   // (a format this mod cannot read: the game's text stays)
        if (label.Text != text) label.Text = text;
    }

    /// <summary>A chance written the chosen way: "0.13%", "1/750" or "0.13% (1/750)".</summary>
    string Shown(double chance, int decimals)
    {
        string percent = chance.ToString($"P{decimals}", Locale.Current);
        // (a drop icon shows chances under 0.01% as "< 0.01%": the rate reads "< 1/10,000" the same way)
        string rate = string.Format(Lang.T("1/{0}"), Denominator(chance));
        return _settings.Mode switch
        {
            Mode.Rate => rate,
            Mode.Both => string.Format(Lang.T("{0} ({1})"), percent, rate),
            _ => percent,
        };
    }

    /// <summary>The N of "1/N": whole from 10 on ("1/1,000"), with one decimal below ("1/1.3").</summary>
    static string Denominator(double chance)
    {
        double n = 1 / chance;
        return n < 9.95 ? n.ToString("#,0.#", Locale.Current) : Math.Round(n).ToString("N0", Locale.Current);
    }

    void ToggleWindow()
    {
        if (_window != null && GodotObject.IsInstanceValid(_window)) { _window.Visible = !_window.Visible; if (_window.Visible) _window.GrabFocus(); return; }
        if (Engine.GetMainLoop() is not SceneTree tree) return;
        _window = new Window { Title = Lang.T("Drop Rate"), Size = new Vector2I(360, 200), Exclusive = false, Transient = true, Unresizable = true };
        _window.CloseRequested += () => _window.Hide();
        var margin = new MarginContainer();
        margin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        foreach (string side in new[] { "left", "right", "top", "bottom" }) margin.AddThemeConstantOverride("margin_" + side, 14);
        var list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 8);
        list.AddChild(new Label { Text = Lang.T("Show drop chances as:") });
        var group = new ButtonGroup();
        foreach (var (mode, text) in new[]
                 {
                     (Mode.Percent, Lang.T("Percent (0.13%)")),
                     (Mode.Rate, Lang.T("Rate (1/750)")),
                     (Mode.Both, Lang.T("Both (0.13% (1/750))")),
                 })
        {
            var box = new CheckBox { Text = text, ButtonGroup = group, ButtonPressed = _settings.Mode == mode };
            Mode chosen = mode;
            box.Toggled += on => { if (on) Choose(chosen); };
            list.AddChild(box);
        }
        margin.AddChild(list);
        _window.AddChild(margin);
        tree.Root.AddChild(_window);
        _window.PopupCentered();
    }

    void Choose(Mode mode)
    {
        if (_settings.Mode == mode) return;
        _settings.Mode = mode;
        try { File.WriteAllText(_settingsFile, JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true })); }
        catch (Exception e) { Once("the choice could not be saved: " + e.Message); }
    }

    void Once(string message)
    {
        if (_told.Add(message)) _ctx.Log(message);
    }
}
