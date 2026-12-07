// Signatures of the game types the mod uses, so it can be built without the game installed.
using System;
using System.Globalization;
using Godot;

namespace GamesByMalcs.Melvor2
{
    public class Game
    {
    }

    public partial class DropItemInfoIcon : MarginContainer
    {
        protected Localization.PercentLabel ChanceLabel => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Localization
{
    public static class Locale
    {
        public static CultureInfo Current => throw null!;
    }

    public abstract partial class BaseLocalizedLabel : Label
    {
    }

    public abstract partial class BaseFormattedLabel : BaseLocalizedLabel
    {
        public string FormatString => throw null!;
    }

    public partial class DoubleFormattedLabel : BaseFormattedLabel
    {
        public double Value => throw null!;
    }

    public partial class PercentLabel : BaseLocalizedLabel
    {
        public double Value => throw null!;
        public int Decimals => throw null!;
        public bool IsEmpty => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Components.ItemOpening
{
    public partial class ItemDropView : HBoxContainer
    {
        Localization.PercentLabel DropChance => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Components.CombatLoot
{
    public partial class CurrencyDropView : HBoxContainer
    {
        Localization.PercentLabel DropChance => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.InfoIcons
{
    public partial class InfoIcon : MarginContainer
    {
        protected Localization.PercentLabel ChanceLabel => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.Entities.Thieving
{
    public partial class ViewThievingDropsModal : PanelContainer
    {
        Localization.DoubleFormattedLabel CurrencyChanceDoubleLabel => throw null!;
        Localization.DoubleFormattedLabel CommonDoubleLabel => throw null!;
        Localization.DoubleFormattedLabel RareDoubleLabel => throw null!;
    }
}

namespace GamesByMalcs.Melvor2.InfoTables
{
    public partial class ProducesItemRow : PanelContainer
    {
        Localization.DoubleFormattedLabel Chance => throw null!;
    }

    public partial class ProducesCurrencyRow : PanelContainer
    {
        Localization.DoubleFormattedLabel Chance => throw null!;
    }
}
