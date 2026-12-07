using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using GamesByMalcs.Melvor2;
using GamesByMalcs.Melvor2.Components.CombatLoot;
using GamesByMalcs.Melvor2.Components.ItemOpening;
using GamesByMalcs.Melvor2.InfoIcons;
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
    };

    ModContext _ctx = null!;
    string _settingsFile = "";
    Settings _settings = new();
    bool _hooked;
    /// <summary>The drop chance labels in the tree.</summary>
    readonly HashSet<PercentLabel> _labels = new();
    readonly List<PercentLabel> _gone = new();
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
            foreach (PercentLabel label in _labels)
            {
                if (!GodotObject.IsInstanceValid(label) || !label.IsInsideTree()) { _gone.Add(label); continue; }
                if (label.IsVisibleInTree()) Write(label);
            }
            foreach (PercentLabel label in _gone) _labels.Remove(label);
            _gone.Clear();
        }
        catch (Exception e) { Once("the drop rates could not be shown: " + e.Message); }
    }

    void Collect(Node node)
    {
        if (node is PercentLabel label) Added(label);
        foreach (Node child in node.GetChildren(includeInternal: true)) Collect(child);
    }

    /// <summary>Keeps a percent label that is the drop chance of a drop table row, a drop icon or a reward icon.</summary>
    void Added(Node node)
    {
        if (node is not PercentLabel label || _labels.Contains(label)) return;
        for (Node? owner = label.GetParent(); owner != null; owner = owner.GetParent())
            foreach (var (view, chance) in s_owners)
                if (view.IsInstanceOfType(owner))
                {
                    if (ReferenceEquals(chance?.GetValue(owner), label)) _labels.Add(label);
                    return;
                }
    }

    void Write(PercentLabel label)
    {
        if (label.IsEmpty || label.Value <= 0) return;
        string percent = label.Value.ToString($"P{label.Decimals}", Locale.Current);
        // (a drop icon shows chances under 0.01% as "< 0.01%": the rate reads "< 1/10,000" the same way)
        string rate = string.Format(Lang.T("1/{0}"), Denominator(label.Value));
        string text = _settings.Mode switch
        {
            Mode.Rate => rate,
            Mode.Both => string.Format(Lang.T("{0} ({1})"), percent, rate),
            _ => percent,
        };
        if (label.Text != text) label.Text = text;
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
