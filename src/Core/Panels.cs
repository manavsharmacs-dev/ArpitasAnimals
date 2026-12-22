using System.Collections.Generic;
using System.Linq;

namespace ArpitaCore
{
    public enum PanelItemKind { Size, Action, Toggle, Choice, Slider }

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
        /// <summary>Opens the chat window (PetChat).</summary>
        public const string Chat = "chat";
        /// <summary>Down to Club Arpita (the ones who can swim underwater).</summary>
        public const string Club = "club";
        public const string Hop = "hop";
        public const string Fact = "fact";
        public const string Study = "study";
        public const string Nap = "nap";
        /// <summary>Something it looked up online (Art/feeds.json).</summary>
        public const string Found = "found";
        public const string PerchSetting = "perch";
        public const string FactsSetting = "factEvery";
        public static readonly string[] FactOptions = { "Off", "Rarely", "Sometimes", "Often" };

        /// <summary>What anybody can do in the world she's in (skating, the bonfire…).</summary>
        public static List<PanelItem> InThisWorld() => Wonders.HereToDo().Select(t => new PanelItem { Kind = PanelItemKind.Action, Key = t[0], Label = t[1], NeedsOut = true }).ToList();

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
                case Arpita.Id:
                    items.RemoveAt(2);
                    foreach (string[] t in Arpita.Things) items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = t[0], Label = t[1], Hint = t[2], NeedsOut = true });
                    break;
                case Manav.Id:
                    items.RemoveAt(2);
                    foreach (string[] t in Manav.Things) items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = t[0], Label = t[1], Hint = t[2], NeedsOut = true });
                    break;
                case Family.Arpit: case Family.Antra: case Family.Mama: case Family.Papa: case Family.Diya: case Family.Tierra:
                    items.RemoveAt(2);
                    foreach (string[] t in Family.Things(pet.Id)) items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = t[0], Label = t[1], Hint = t[2], NeedsOut = true });
                    break;
                case "olly":
                    items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Nap, Label = "Hammock time", Hint = "Do not disturb", NeedsOut = true });
                    break;
                case "quacky":
                    items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Found, Label = "Say something nice", Hint = "He looks up new ones", NeedsOut = true });
                    items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Nap, Label = "Nap time", Hint = "Off to his birdhouse", NeedsOut = true });
                    break;
                case "zorro":
                case "bruno":
                    bool z = pet.Id == "zorro";
                    items[2].Label = "Pet him"; items[2].Hint = "Or just click him";
                    items.Add(Dog("belly", z ? "Belly rubs" : "Scratches", "Or double-click him"));
                    items.Add(Dog("zoomies", z ? "Zoomies!" : "Zoomies (rare!)", z ? "As if he needs asking" : "Very rare"));
                    items.Add(Dog("ball", "Throw the ball", "You can grab it and fling it yourself too"));
                    items.Add(Dog("stick", "Throw a stick", "Whoever gets there first brings it back"));
                    items.Add(Dog("toy", "Rope toy", "Bruno's favorite. Zorro steals it"));
                    items.Add(Dog("fight", "Play fight", "Click the cloud to break it up"));
                    items.Add(Dog("leash", "Leash on / off", "Walkies! He follows your mouse"));
                    items.Add(Dog("bed", "In bed / out of bed", "Or carry him there"));
                    items.Add(Dog("potty", "Potty break", "Click it to scoop it"));
                    foreach (Trait t in DogTraits.All) items.Add(new PanelItem { Kind = PanelItemKind.Slider, Key = DogTraits.Prefix + t.Key, Label = t.Title });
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
            }
            bool dog = pet.Id == "zorro" || pet.Id == "bruno";
            if (!dog && pet.Id != "quacky" && pet.Id != "atlas" && (Feeds.For(pet.Id) || pet.Id == "sprout"))
                items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Found, Label = pet.Id == "bubbles" ? "Tell me a joke" : pet.Id == "sprout" ? "What's the weather?" : "Tell me something", Hint = pet.Id == "sprout" ? "Put your town in Settings" : "Looked up fresh online", NeedsOut = true });
            if (Shore.Of(pet.Id) == Habitat.Swimmer || Shore.Of(pet.Id) == Habitat.Diver)
                items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Club, Label = "Go to the club", Hint = "Dancing at Club Arpita", NeedsOut = true });
            if (Personality.Tricks.TryGetValue(pet.Id, out var tricks))
                foreach (Personality.Trick t in tricks) items.Add(new PanelItem { Kind = PanelItemKind.Action, Key = Personality.TrickPrefix + t.Key, Label = t.Title, Hint = t.Hint, NeedsOut = true });
            List<string> looks = Looks.Of(pet.Id);
            if (looks.Count > 1)
                items.Add(new PanelItem { Kind = PanelItemKind.Choice, Key = SkinSetting, Label = "Look", Options = looks.Select(s => pet.Id == "teddy" && s == "default" ? "Spotted" : Registry.SkinLabel(s)).ToArray(), Default = pet.Id == "teddy" ? "Spotted" : Registry.SkinLabel("default") });
            // The dogs have a whole page of sliders, and Atlas has his facts.
            if (!dog && pet.Id != "atlas")
                items.Add(new PanelItem { Kind = PanelItemKind.Choice, Key = Personality.ChattySetting, Label = "Talks", Options = Personality.ChattyOptions, Default = "Sometimes" });
            items.Insert(1, new PanelItem { Kind = PanelItemKind.Action, Key = Chat, Label = "Chat", Hint = "Ask " + pet.Name + " anything" });
            return items;
        }

        public const string SkinSetting = "skin";

        /// <summary>The skin chosen for an animal (stored separately from its animation state).</summary>
        public static string SkinOf(AppState state, string id)
        {
            var d = state.SettingsFor(id);
            string label = d.TryGetValue(SkinSetting, out object v) ? v as string : null;
            string skin = Registry.SkinId(label ?? "default");
            if (id == "teddy" && skin == "spotted") return "default";
            return Looks.Of(id).Contains(skin) ? skin : "default";
        }

        private static PanelItem Dog(string key, string label, string hint) => new PanelItem { Kind = PanelItemKind.Action, Key = key, Label = label, Hint = hint, NeedsOut = true };

        private static PanelItem Soon(string key, string label, string hint = null) =>
            new PanelItem { Kind = PanelItemKind.Action, Key = key, Label = label, Hint = hint, ComingSoon = true };
    }
}
