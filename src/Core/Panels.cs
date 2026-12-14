using System.Collections.Generic;
using System.Linq;

namespace ArpitaCore
{
    public enum PanelItemKind { Size, Action, Toggle, Choice }

    /// <summary>One control in an animal's control panel.</summary>
    public sealed class PanelItem
    {
        public PanelItemKind Kind;
        public string Key;          // action id or setting key
        public string Label;
        public string Hint;
        /// <summary>Planned for the next phase: shown, but greyed out with "Coming soon".</summary>
        public bool ComingSoon;
        /// <summary>Only works while the animal is out on the desktop.</summary>
        public bool NeedsOut;
        /// <summary>Choice: the options (stored value = option text, lower case). Toggle/Choice: default.</summary>
        public string[] Options;
        public string Default;
    }

    /// <summary>
    /// What each animal's control panel contains. The same panel opens from the desktop dock
    /// (for animals that are out) and from the select screen (for every animal, out or not),
    /// so e.g. Olly's hang spots can be edited even when only Zorro is out.
    /// </summary>
    public static class Panels
    {
        public const string CallOver = "call";
        public const string Hop = "hop";
        public const string Fact = "fact";
        public const string Study = "study";
        public const string Nap = "nap";
        public const string PerchSetting = "perch";
        public const string FactsSetting = "factEvery";
        public static readonly string[] FactOptions = { "Off", "Rarely", "Sometimes", "Often" };

        public static List<PanelItem> For(PetInfo pet)
        {
            var items = new List<PanelItem>
            {
                new PanelItem { Kind = PanelItemKind.Size, Key = "size", Label = "Size" },
                new PanelItem { Kind = PanelItemKind.Action, Key = CallOver, Label = "Come here!", Hint = pet.CallHint ?? "Runs over to your mouse", NeedsOut = true },
                new PanelItem { Kind = PanelItemKind.Action, Key = Hop, Label = "Do a little hop", NeedsOut = true },
            };
            switch (pet.Id)
            {
                case "olly":
                    items.Add(Soon("hangspots", "Add places to hang", "Click anywhere to add a peg or branch for Olly"));
                    items.Add(Soon("rope", "Re-hang his rope"));
                    items.Add(Soon("poop", "Poop throwing", "Never / Rarely / Sometimes / Often"));
                    break;
                case "quacky":
                    items.Add(Soon("nice", "Say something nice"));
                    items.Add(Soon("nap", "Nap time"));
                    items.Add(Soon("chat", "Talk to Quacky"));
                    break;
                case "zorro":
                    items.Add(Soon("zoomies", "Zoomies!"));
                    items.Add(Soon("fetch", "Play fetch"));
                    items.Add(Soon("belly", "Belly rubs"));
                    break;
                case "bruno":
                    items.Add(Soon("bed", "Nap in his bed"));
                    items.Add(Soon("scratch", "Scratch behind the ears"));
                    items.Add(Soon("fetch", "Play fetch"));
                    break;
                case "atlas":
                    items[1].Hint = "Flies over to your mouse";
                    items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Fact, Label = "Tell me a fun fact", Hint = "He knows a LOT", NeedsOut = true });
                    items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Study, Label = "Study time", Hint = "Reads his little book", NeedsOut = true });
                    items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Nap, Label = "Nap time", Hint = "Shh...", NeedsOut = true });
                    items.Add(new PanelItem { Kind = PanelItemKind.Choice, Key = FactsSetting, Label = "Fun facts", Options = FactOptions, Default = "Sometimes" });
                    items.Add(new PanelItem { Kind = PanelItemKind.Toggle, Key = PerchSetting, Label = "Perch on my windows", Hint = "Off: he stays near the taskbar", Default = "on" });
                    break;
            }
            // Registry animals: their own buttons (graph states), then their looks.
            CompanionSpec spec = Registry.Find(pet.Id);
            if (spec != null)
            {
                if (spec.Graph != null)
                    foreach (PanelAction a in spec.Actions)
                        items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = a.Key, Label = a.Label, Hint = a.Hint, NeedsOut = true });
                foreach (PanelAction t in spec.Toggles)
                    items.Add(new PanelItem { Kind = PanelItemKind.Toggle, Key = t.Key, Label = t.Label, Hint = t.Hint, Default = t.Default });
                if (spec.HasSkins && spec.Implemented)
                    items.Add(new PanelItem
                    {
                        Kind = PanelItemKind.Choice, Key = SkinSetting, Label = "Look",
                        Options = spec.Skins.Select(Registry.SkinLabel).ToArray(), Default = Registry.SkinLabel("default"),
                    });
            }
            return items;
        }

        public const string SkinSetting = "skin";

        /// <summary>The skin chosen for an animal (stored separately from its animation state).</summary>
        public static string SkinOf(AppState state, string id)
        {
            var d = state.SettingsFor(id);
            string label = d.TryGetValue(SkinSetting, out object v) ? v as string : null;
            string skin = Registry.SkinId(label ?? "default");
            CompanionSpec spec = Registry.Find(id);
            return spec != null && spec.Skins.Contains(skin) ? skin : "default";
        }

        private static PanelItem Soon(string key, string label, string hint = null) =>
            new PanelItem { Kind = PanelItemKind.Action, Key = key, Label = label, Hint = hint, ComingSoon = true };
    }
}
