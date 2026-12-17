using System;
using System.Collections.Generic;

namespace ArpitaCore
{
    public enum BringOutResult { Ok, AlreadyOut, Full, Unknown }

    /// <summary>
    /// The logic behind the character select screen: roster order, favorites, who's out,
    /// the five-animal limit. No drawing here, so it can be unit tested.
    /// </summary>
    public sealed class SelectModel
    {
        private readonly AppState state;

        /// <summary>Raised whenever anything on the screen should update.</summary>
        public event Action Changed;
        /// <summary>Raised when an animal is brought out (true) or put away (false).</summary>
        public event Action<string, bool> OutChanged;

        public SelectModel(AppState state) { this.state = state; People = Selected.IsPerson; }

        /// <summary>Which page is open: the animals, or the people (Arpita, and whoever joins her).</summary>
        public bool People { get; private set; }
        public void ShowPage(bool people)
        {
            if (People == people && !state.FavoritesOnly) return;
            People = people;
            state.FavoritesOnly = false;
            Changed?.Invoke();
        }

        public AppState State => state;
        public PetInfo Selected => Roster.Find(state.Selected) ?? Roster.All[0];
        public int OutCount => state.Out.Count;
        /// <summary>No room for one more of the kind that's on this page.</summary>
        public bool IsFull => state.IsFull(People);

        /// <summary>This page's slots in display order: favorites first, then the rest
        /// (roster order within each group). Null = empty "coming soon" slot.
        /// With the Favorites filter on, everyone hearted is shown, animals and people.</summary>
        public PetInfo[] Slots()
        {
            var list = new List<PetInfo>();
            foreach (PetInfo p in Roster.All) if (state.IsFavorite(p.Id) && (state.FavoritesOnly || p.IsPerson == People)) list.Add(p);
            if (!state.FavoritesOnly)
                foreach (PetInfo p in Roster.All) if (!state.IsFavorite(p.Id) && p.IsPerson == People) list.Add(p);
            var slots = new PetInfo[Roster.SlotsFor(list.Count, People && !state.FavoritesOnly)];
            for (int i = 0; i < slots.Length && i < list.Count; i++) slots[i] = list[i];
            return slots;
        }

        public void Select(string id)
        {
            if (Roster.Find(id) == null || state.Selected == id) return;
            state.Selected = id;
            Changed?.Invoke();
        }

        public void ToggleFavorite(string id)
        {
            if (Roster.Find(id) == null) return;
            if (!state.Favorites.Remove(id)) state.Favorites.Add(id);
            Changed?.Invoke();
        }

        public void SetFavoritesOnly(bool on)
        {
            if (state.FavoritesOnly == on) return;
            state.FavoritesOnly = on;
            Changed?.Invoke();
        }

        public BringOutResult BringOut(string id)
        {
            if (Roster.Find(id) == null) return BringOutResult.Unknown;
            if (state.IsOut(id)) return BringOutResult.AlreadyOut;
            if (state.IsFull(Roster.Find(id).IsPerson)) return BringOutResult.Full;
            state.Out.Add(id);
            OutChanged?.Invoke(id, true);
            Changed?.Invoke();
            return BringOutResult.Ok;
        }

        public bool PutAway(string id)
        {
            if (!state.Out.Remove(id)) return false;
            OutChanged?.Invoke(id, false);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Brings out everybody on this page that there's room for: favorites first, then roster order.</summary>
        public int BringEveryoneOut()
        {
            var order = new List<PetInfo>();
            foreach (PetInfo p in Roster.All) if (state.IsFavorite(p.Id)) order.Add(p);
            foreach (PetInfo p in Roster.All) if (!state.IsFavorite(p.Id)) order.Add(p);
            int n = 0;
            foreach (PetInfo p in order)
            {
                if (IsFull) break;
                if (state.IsOut(p.Id) || p.IsPerson != People) continue;
                state.Out.Add(p.Id);
                OutChanged?.Invoke(p.Id, true);
                n++;
            }
            if (n > 0) Changed?.Invoke();
            return n;
        }

        public int PutEveryoneAway()
        {
            var ids = new List<string>(state.Out);
            foreach (string id in ids)
            {
                state.Out.Remove(id);
                OutChanged?.Invoke(id, false);
            }
            if (ids.Count > 0) Changed?.Invoke();
            return ids.Count;
        }

        public void SetSize(string id, double size)
        {
            if (Roster.Find(id) == null) return;
            state.Sizes[id] = Math.Max(AppState.MinSize, Math.Min(AppState.MaxSize, size));
            Changed?.Invoke();
        }

        /// <summary>An animal's own setting (from its control panel), e.g. Atlas's fun-fact frequency.</summary>
        public string PetSetting(string id, string key, string fallback)
        {
            var d = state.SettingsFor(id);
            return d.TryGetValue(key, out object v) && v is string s ? s : fallback;
        }

        public void SetPetSetting(string id, string key, string value)
        {
            if (Roster.Find(id) == null) return;
            state.SettingsFor(id)[key] = value;
            Changed?.Invoke();
        }

        /// <summary>The friendly explanation shown when she tries to bring out a sixth animal.</summary>
        public static string FullMessage =>
            "Only " + AppState.MaxOut + " animals and " + AppState.MaxPeople + " people can play at once. Put one away first!";
    }
}
