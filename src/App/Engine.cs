using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;
using ArpitaCore;
using OllyCore;
using World = ArpitaCore.World;

namespace ArpitaApp
{
    /// <summary>
    /// Runs the animals that are out on the desktop: one shared, adaptive timer for all of
    /// them (fast only while something moves), one tiny window each, redrawn only when its
    /// picture changes. Pauses during full-screen apps.
    /// </summary>
    internal sealed class Engine : IDisposable
    {
        private readonly AppState state;
        private readonly SpriteLibrary art;
        private readonly Timer timer = new Timer();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly List<DesktopPet> pets = new List<DesktopPet>();
        private readonly Dictionary<DesktopPet, PetView> views = new Dictionary<DesktopPet, PetView>();

        private double dpi = 1;
        private Rectangle primary, workArea;
        private double lastTick, lastScreenCheck, lastFullscreenCheck, lastZ;
        private bool pausedForFullscreen;
        private bool hidden;

        // Atlas: window tops to perch on, and his fun facts (fetched in the background).
        private readonly Perches perches = new Perches();
        private double lastPerchScan;
        private readonly FunFacts facts;
        private readonly Feeds feeds;
        private bool asking;
        private double nextAskAt = 8;
        private readonly SynchronizationContext ui;
        private bool fetching;
        private double nextFetchAt;
        private int fetchFailures;

        // The shared world: sun and moon, snow, homes, treats, parties (and who does what).
        private readonly World world = new World();
        private readonly Director director = new Director();
        private readonly WorldView worldView;
        // The land and water (null state.World "island" = off: they live on the taskbar).
        private readonly Shore shore = new Shore();
        private readonly ShoreView shoreView = new ShoreView();
        private readonly PackView packView;
        private bool island;
        private string decorating;
        private bool wasFront;
        /// <summary>The view went underwater or came back up (or the land was switched on or off).</summary>
        public event Action ViewChanged;
        /// <summary>The little toolbar, which stays above the water.</summary>
        public Func<LayeredWindow> Buttons;
        public bool Underwater => island && shore.Underwater;
        public Shore Shore => shore;

        private double lastWorldCheck = -10, lastShelterScan = -10, lastIconScan = -100;

        public World World => world;
        private readonly BusView busView = new BusView();
        private readonly RocketView rocketView = new RocketView();
        private bool worldHidden;

        /// <summary>Something in the saved state changed (e.g. a fact was told): save soon.</summary>
        public event Action StateDirty;

        /// <summary>Double-click on an animal: open the main screen with them selected.</summary>
        public event Action<string> OpenAnimal;
        /// <summary>Right-click menu → Controls.</summary>
        public event Action<string> OpenControls;
        /// <summary>Right-click menu → Chat.</summary>
        public event Action<string> OpenChat;
        public event Action OpenCottage;
        public bool MoonUp => world.MoonUp;
        /// <summary>Right-click menu → Put away.</summary>
        public event Action<string> PutAwayRequested;

        public Engine(AppState state, SpriteLibrary art)
        {
            this.state = state;
            this.art = art;
            var boopSettings = state.SettingsFor("boop");
            if (boopSettings.TryGetValue("wool_cut_at", out object cut) && double.TryParse(Convert.ToString(cut, System.Globalization.CultureInfo.InvariantCulture), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double timestamp))
                world.Animals.CutAt = timestamp;
            world.Animals.OnCut = t => { boopSettings["wool_cut_at"] = t; StateDirty?.Invoke(); };
            facts = new FunFacts(state.SettingsFor("atlas"));
            world.Voice.Feeds = feeds = new Feeds(state.SettingsFor("feeds"));
            world.Voice.Setting = id => state.SettingsFor(id).TryGetValue(Personality.ChattySetting, out object v) && v is string sv ? sv : "Sometimes";
            ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = Math.Max(1.0, g.DpiX / 96.0);
            RefreshScreen();
            worldView = new WorldView(() => state.AlwaysOnTop) { BatterySaver = () => state.BatterySaver };
            Family.NextOutfit = id =>
            {
                List<string> looks = Looks.Of(id);
                int at = looks.IndexOf(Panels.SkinOf(state, id));
                state.SettingsFor(id)[Panels.SkinSetting] = Registry.SkinLabel(looks[(at + 1) % looks.Count]);
                ApplySettings(); StateDirty?.Invoke();
            };
            packView = new PackView(() => Context(Cursor.Position), () => primary, () => dpi);
            foreach (string t in new[] { "ball", "stick", "toy" }) { Frame f = SpriteLibrary.Prop(t); if (f != null) Pack.Sizes[t] = new[] { f.W, f.H }; }
            shoreView.Art.Decorations = state.OceanDecorations;
            shore.SetPlace(Places.Parse(state.Place));
            shore.PlaceChanged += () => { state.Place = Places.Key(shore.Place); StateDirty?.Invoke(); ViewChanged?.Invoke(); };
            shoreView.SeaClicked += PlaceDecoration;
            shoreView.WonderClicked += what => { world.Wonders.Click(what, Context(Cursor.Position), pets); WakeUp(); };
            if (state.SettingsFor("world").TryGetValue("garden", out object gd) && gd is string gs && gs.Split('|') is string[] gp && gp.Length == 2 && int.TryParse(gp[0], out int grown)) { world.Wonders.Garden = Math.Max(0, Math.Min(Wonders.Bloom, grown)); world.Wonders.Watered = gp[1]; }
            world.Wonders.Notes = () => CottageVault.Opened != null && CottageVault.Opened.Lines.TryGetValue("bottle", out List<string> notes) ? notes : null;
            if (state.SettingsFor("world").TryGetValue("pond", out object pd) && pd is string ps) world.Wonders.Pond.Saved = ps;
            world.Wonders.Pond.Changed = () => { state.SettingsFor("world")["pond"] = world.Wonders.Pond.Saved; StateDirty?.Invoke(); };
            world.Wonders.Changed = () => { state.SettingsFor("world")["garden"] = world.Wonders.Garden + "|" + world.Wonders.Watered; StateDirty?.Invoke(); };
            worldView.BedDragged = (h, dx) => { h.X += dx / dpi; world.BedX = h.X; WakeUp(); };
            if (CottageVault.HasPack) worldView.CottageClicked = () => OpenCottage?.Invoke();
            worldView.BedDropped = h => { state.SettingsFor("world")["bedX"] = h.X; StateDirty?.Invoke(); };
            if (state.SettingsFor("world").TryGetValue("bedX", out object bx) && bx is double bd) world.BedX = bd;
            ApplyWorldSettings();
            timer.Tick += Tick;
            timer.Interval = Scheduler.PausedMs;
            lastTick = Now;
            timer.Start();
        }

        public double Dpi => dpi;
        private double Now => clock.Elapsed.TotalSeconds;

        // ---------- Coordinates (core: y-up points; Windows: y-down pixels) ----------

        private bool RefreshScreen()
        {
            Screen s = Screen.PrimaryScreen;
            bool changed = s.Bounds != primary || s.WorkingArea != workArea;
            primary = s.Bounds;
            workArea = s.WorkingArea;
            return changed;
        }

        private double TaskbarTop => Math.Max(0, primary.Bottom - workArea.Bottom) / dpi;

        private PetContext Context(Point cursorPx) => new PetContext
        {
            Screen = new RectD(0, 0, primary.Width / dpi, primary.Height / dpi),
            FloorY = island ? shore.LandY : TaskbarTop,
            Shore = island ? shore : null,
            Cursor = new Vec((cursorPx.X - primary.X) / dpi, (primary.Bottom - cursorPx.Y) / dpi),
            Now = Now,
            Pets = pets,
            World = world,
        };

        // ---------- The world ----------

        private string WorldSetting(string key, string def) =>
            state.SettingsFor("world").TryGetValue(key, out object v) && v is string sv ? sv : def;

        /// <summary>Reads the world settings and the clock (sun/moon, Christmas, snow showers, homes).</summary>
        private void ApplyWorldSettings()
        {
            DateTime t = DateTime.Now;
            world.HomesOn = WorldSetting("homes", "on") != "off";
            world.BirdhouseSide = WorldSetting("birdhouse", "right");
            bool on = WorldSetting("island", "on") != "off";
            if (on != island)
            {
                island = on;
                if (!island) { shore.SetUnderwater(false); shoreView.HideAll(); foreach (PetView v in views.Values) v.SetOnTop(state.AlwaysOnTop); worldView.SetOnTop(state.AlwaysOnTop); }
                foreach (DesktopPet p in pets) p.EndErrand();
                ViewChanged?.Invoke();
            }
            world.SeasonMode = WorldSetting("christmas", "auto");
            world.SignOn = WorldSetting("sign", "on") != "off";
            if (world.Outside != null && (DateTime.UtcNow - world.Outside.AtUtc > TimeSpan.FromHours(3) || WorldSetting("town", "") == "")) world.Outside = null;      // too old to trust
            world.SetTime(t, WorldSetting("daynight", "real"));
            world.Shower = t.Minute % 8 < 4;
            world.Look = Seasons.At(world.SeasonMode, t);
            world.SnowFloor = island ? world.Look.Snow : 0;
            world.Drifting = !world.Raining && !world.Flakes && World.DriftingAt(t, world.Look, world.MoonUp);
            world.Snowing = World.SnowingAt(t, world.Christmas);
            world.Flurries = island && Places.AlwaysSnowing(shore.Place);      // light snow is always falling in the Arctic
        }

        /// <summary>Roofs for the snow: open windows above the taskbar, and the taskbar's app buttons.</summary>
        private void ScanShelters(double now)
        {
            if (now - lastShelterScan < 2) return;
            lastShelterScan = now;
            perches.Refresh(primary, dpi);
            var spans = new List<Span>();
            foreach (Rectangle r in perches.Windows)
            {
                if (r.Bottom <= primary.Top || r.Top >= workArea.Bottom - 20) continue;
                spans.Add(new Span { Kind = "window", X1 = (Math.Max(r.Left, primary.Left) - primary.X) / dpi, X2 = (Math.Min(r.Right, primary.Right) - primary.X) / dpi });
            }
            if (now - lastIconScan > 30)
            {
                lastIconScan = now;
                var taskbar = new Rectangle(primary.X, workArea.Bottom, primary.Width, Math.Max(1, primary.Bottom - workArea.Bottom));
                if (taskbar.Height > 8) TaskbarIcons.RefreshAsync(taskbar);
            }
            foreach (Rectangle r in TaskbarIcons.Last)
                spans.Add(new Span { Kind = "icon", X1 = (r.Left - primary.X) / dpi, X2 = (r.Right - primary.X) / dpi });
            world.Shelters = spans;
        }

        /// <summary>Which world they're in, and whether they're on the way to another (src/Core/Places.cs).</summary>
        public WorldPlace Place => shore.Place;
        public bool Travelling => island && shore.Travelling;
        /// <summary>The left (-1) and right (+1) arrows: everyone off to the next world. False when it can't be now.</summary>
        public bool Travel(int dir)
        {
            if (!island || world.PartyOn || !shore.Go(dir, pets)) return false;
            world.Treats.Clear();
            ViewChanged?.Invoke(); WakeUp();
            return true;
        }

        /// <summary>The go-down / come-up button: floods the screen, or drains it again.</summary>
        public void ToggleUnderwater()
        {
            if (!island) { state.SettingsFor("world")["island"] = "on"; StateDirty?.Invoke(); ApplyWorldSettings(); }
            shore.SetUnderwater(!shore.Underwater);
            if (!shore.Underwater) decorating = null;
            ViewChanged?.Invoke();
            WakeUp();
        }

        /// <summary>Pick a decoration; the next click on the seabed puts it there. null = stop.</summary>
        public void Decorate(string kind)
        {
            decorating = kind;
            if (kind != null && !Underwater) ToggleUnderwater();
            WakeUp();
        }
        public void ClearDecorations() { state.OceanDecorations.Clear(); shoreView.Art.DecorationsChanged(); StateDirty?.Invoke(); WakeUp(); }

        private void PlaceDecoration(Point px)
        {
            if (decorating == null || shore.Flood < 0.95) return;
            double up = (primary.Bottom - px.Y) / dpi - shore.Bottom;
            state.OceanDecorations.Add(new Dictionary<string, object> { ["kind"] = decorating, ["x"] = MathUtil.Clamp((px.X - primary.X) * 1280.0 / primary.Width, 32, 1248), ["y"] = Scenery.SavedY(MathUtil.Clamp(up, 8, 98)) });
            decorating = null;
            shoreView.Art.DecorationsChanged();
            StateDirty?.Invoke();
            WakeUp();
        }

        /// <summary>Party! Everyone lines up and marches across the screen.</summary>
        public void StartParty()
        {
            // Underwater the party is at Club Arpita (if anyone's down there to go).
            bool club = false;
            if (Underwater) foreach (DesktopPet p in pets) if (p.Errand is Swim s && s.Submerged && Shore.Of(p.Info.Id) != Habitat.Paddler) { s.GoClub(); club = true; }
            if (club) { WakeUp(); return; }
            if (Underwater) ToggleUnderwater();
            shore.EveryoneOut = island;
            world.PartyRequested = true;
            WakeUp();
        }

        /// <summary>A special day: one of them says so, and everyone parades. False if nobody's out to do it.</summary>
        public bool Celebrate(string greeting, bool party = true)
        {
            if (hidden || pausedForFullscreen || Underwater || pets.Count == 0) return false;
            DesktopPet who = pets.Find(p => p.Info.Id == "manny") ?? pets.Find(p => p.Info.Id == "arpita") ?? pets[0];
            if (party) StartParty();
            who.Say(greeting, 8);
            return true;
        }

        /// <summary>Drops a treat where she let go of it (screen pixels).</summary>
        public void DropTreat(string food, Point px)
        {
            if (Underwater) ToggleUnderwater();      // treats are for the beach
            double x = (px.X - primary.X) / dpi, y = (primary.Bottom - px.Y) / dpi;
            var ctx = Context(Cursor.Position);
            x = MathUtil.Clamp(x, ctx.Screen.MinX + 10, ctx.Screen.MaxX - 10);
            world.DropTreat(food, x, Math.Max(ctx.FloorY, y));
            WakeUp();
        }

        /// <summary>Saves a postcard of the animals right now; returns the file (or null).</summary>
        public string SavePostcard()
        {
            try
            {
                var ctx = Context(Cursor.Position);
                DateTime when = DateTime.Now;
                using (Bitmap card = Postcard.Render(world, pets, art, ctx.Screen, ctx.FloorY, when, island ? shore : null, state.OceanDecorations))
                    return Postcard.Save(card, when);
            }
            catch (Exception ex)
            {
                Log.Write("Postcard failed: " + ex);
                return null;
            }
        }

        // ---------- Bringing animals in and out ----------

        /// <summary>Makes the desktop match state.Out (called after any change).</summary>
        public void Sync()
        {
            var ctx = Context(Cursor.Position);
            foreach (string id in state.Out)
            {
                DesktopPet here = pets.Find(p => p.Info.Id == id && p.Activity != PetActivity.Leaving && !p.Done);
                if (here?.Errand is IRideHome) here.EndErrand();         // changed her mind: he can stay
                if (here != null) continue;
                PetInfo info = Roster.Find(id);
                if (info == null) continue;
                double x = Rng.Range(ctx.Screen.MinX + 120, Math.Max(ctx.Screen.MinX + 121, ctx.Screen.MaxX - 260));
                DesktopPet pet;
                if (id == "atlas")
                {
                    var atlas = new AtlasPet(info, art.Get(id), () => state.SizeOf(info.Id), x, ctx.Screen.MaxY, facts,
                        (key, def) => state.SettingsFor("atlas").TryGetValue(key, out object v) && v is string sv ? sv : def);
                    atlas.Spoke += () => StateDirty?.Invoke();
                    pet = atlas;
                }
                else if (Registry.Find(id)?.Graph != null)
                {
                    var gp = new GraphPet(info, art.Get(id), () => state.SizeOf(info.Id), x, Registry.Find(id));
                    string pid = info.Id;
                    gp.Setting = (key, def) => state.SettingsFor(pid).TryGetValue(key, out object v) && v is string sv ? sv : def;
                    pet = gp;
                }
                else if (id == "zorro" || id == "bruno")
                    pet = new DogPet(info, art.Get(id), () => state.SizeOf(info.Id), x, (key, def) => state.SettingsFor(info.Id).TryGetValue(key, out object v) && v is string sv ? sv : def);
                else pet = new StandInPet(info, art.Get(id), () => state.SizeOf(info.Id), x);
                pets.Add(pet);
                views[pet] = new PetView(this, pet);
            }
            foreach (DesktopPet p in pets)
                if (!state.IsOut(p.Info.Id) && p.Activity != PetActivity.Leaving && !(p.Errand is IRideHome) && !Family.CallBus(p, ctx, pets)) p.Leave(ctx);
            WakeUp();
        }

        public void PetAction(string id, string action)
        {
            DesktopPet pet = pets.Find(p => p.Info.Id == id && p.Activity != PetActivity.Leaving);
            if (pet == null) return;
            var ctx = Context(Cursor.Position);
            if (id == "inky" && action == "cave" && !Underwater) ToggleUnderwater();
            if (world.Animals.Command(id, action, ctx, pets, state.OceanDecorations)) { WakeUp(); return; }
            if (pet is DogPet dog && DogAction(dog, action, ctx)) { WakeUp(); return; }
            if (island && action != Panels.Hop && action != Panels.CallOver && pet is GraphPet g && Shore.Of(id) == Habitat.Diver && action == "float") { pet.EndErrand(); pet.Give(new Swim()); WakeUp(); return; }
            if (action == Panels.Club)
            {
                if (!Underwater) ToggleUnderwater();
                if (!(pet.Errand is Swim)) { pet.EndErrand(); pet.Give(new Swim()); }
                (pet.Errand as Swim)?.GoClub();
                WakeUp(); return;
            }
            if (action.StartsWith(Personality.TrickPrefix))
            {
                string key = action.Substring(Personality.TrickPrefix.Length);
                if (world.Voice.RunTrick(pet, key, DateTime.Now) && Personality.Tricks[id].Find(t => t.Key == key).Hearts) world.Hearts(pet.Pos.X, pet.Pos.Y + pet.HeightPt * 0.6, 6);
                WakeUp(); return;
            }
            if (pet.Info.IsPerson && Wonders.Is(action)) { world.Wonders.Click(action, ctx, pets, pet); WakeUp(); return; }
            if (id == Arpita.Id && action != Panels.CallOver)
            {
                if (Shore.InWater(pet)) pet.Say("Let me swim for a sec! Hehe.", 2.5);
                else if (!Arpita.Start(action, pet, ctx, pets)) pet.Say(action == "home" ? "My cottage isn't out right now!" : action == "ride" ? "Where's Manny?!" : action == "deer" ? "Where's my Teddy?!" : "Where is everybody?!", 2.5);
                WakeUp(); return;
            }
            if (id == "clover" && action == "ufo")
            {
                if (Underwater) ToggleUnderwater();       // there has to be a sky for it to come out of
                world.UfoWanted = true; WakeUp(); return;
            }
            if (Family.Is(id) && action != Panels.CallOver && action != Panels.Found) { Family.Do(action, pet, ctx, pets); WakeUp(); return; }
            if (id == Manav.Id && action != Panels.CallOver) { Manav.Do(action, pet, ctx, pets); WakeUp(); return; }
            switch (action)
            {
                case Panels.CallOver: if (pet.Errand is Swim sw) sw.Call(ctx.Cursor.X); else { if (pet.Errand is CoupleHalf || pet.Errand is Adore || pet.Errand is GatherPart || pet.Errand is Boo) pet.EndErrand(); pet.CallTo(ctx.Cursor.X); } break;
                case Panels.Hop: pet.Hop(); break;
                case Panels.Fact: (pet as AtlasPet)?.TellFact(); break;
                case Panels.Study: (pet as AtlasPet)?.StudyTime(); break;
                case Panels.Nap: if (pet is AtlasPet owl) owl.NapTime(); else { pet.EndErrand(); pet.Give(Director.HomeVisit(pet, ctx, true, "nap")); } break;
                case Panels.Found: world.Voice.TellFound(pet); break;
                default: (pet as GraphPet)?.Trigger(action); break;   // registry animals: graph states
            }
            WakeUp();
        }

        /// <summary>From Arpita's menu: something for the two of them.</summary>
        private void CoupleAction(string what)
        {
            DesktopPet him = pets.Find(p => p.Info.Id == Manav.Id && !p.Done);
            if (him != null) Manav.Do(what, him, Context(Cursor.Position), pets);
            WakeUp();
        }

        /// <summary>The dogs' own buttons and menu items.</summary>
        private bool DogAction(DogPet d, string action, PetContext ctx)
        {
            Pack pack = world.Pack;
            switch (action)
            {
                case Panels.Hop: case "pet": d.Pet(); return true;
                case "belly": d.BellyRub(); return true;
                case "zoomies": d.EndErrand(); if (d.InBed) d.LetOut(); d.Zoomies(); return true;
                case "fight": pack.PlayFight(d); return true;
                case "leash": d.ToggleLeash(); return true;
                case "bed": if (d.InBed) d.LetOut(); else d.PutInBed(); return true;
                case "potty": d.Potty(); return true;
                case "ball": case "stick": pack.Throw(action, ctx.Cursor); return true;
                case "toy": pack.GiveToy(); return true;
                case "scoop": pack.ScoopAll(); return true;
            }
            return false;
        }

        public void SetHidden(bool value)
        {
            hidden = value;
            if (hidden) { foreach (PetView v in views.Values) v.Hide(); worldView.Hide(); shoreView.HideAll(); packView.Hide(); }
            else foreach (PetView v in views.Values) v.Invalidate();
            WakeUp();
        }

        public void ApplySettings()
        {
            // Skins: swap the artwork in place (same frames geometry, so position and animation carry on).
            foreach (DesktopPet p in pets)
            {
                string now = world.Animals.VariantOf(p);
                SpriteSet set = now == "default" ? art.Get(p.Info.Id) : art.Variant(p.Info.Id, now);
                if (!ReferenceEquals(p.Sprites, set)) { p.Sprites = set; views[p].Invalidate(); }
            }
            ApplyWorldSettings();
            if (!island) { foreach (PetView v in views.Values) v.SetOnTop(state.AlwaysOnTop); worldView.SetOnTop(state.AlwaysOnTop); }
            WakeUp();
        }

        /// <summary>Run the next tick right away (after a click or a change).</summary>
        public void WakeUp()
        {
            timer.Interval = Scheduler.FastMs;
        }

        // ---------- The loop ----------

        private void Tick(object sender, EventArgs e)
        {
            try
            {
                double now = Now;
                double dt = Math.Min(0.25, now - lastTick);   // cap after sleep/resume
                lastTick = now;

                if (now - lastScreenCheck > 2)
                {
                    lastScreenCheck = now;
                    if (RefreshScreen()) foreach (PetView v in views.Values) v.Invalidate();
                }
                if (now - lastFullscreenCheck > 1)
                {
                    lastFullscreenCheck = now;
                    bool fs = state.HideInFullscreen && pets.Count > 0 && NativeExtra.ForegroundIsFullscreen();
                    if (fs != pausedForFullscreen)
                    {
                        pausedForFullscreen = fs;
                        foreach (PetView v in views.Values) { if (fs) v.Hide(); else v.Invalidate(); }
                        if (fs) { worldView.Hide(); shoreView.HideAll(); packView.Hide(); }
                    }
                }
                if (now - lastZ > 3 && !hidden && !pausedForFullscreen && !island)
                {
                    lastZ = now;
                    worldView.ReassertZOrder();          // homes first, so the animals end up in front
                    foreach (PetView v in views.Values) v.ReassertZOrder();
                }

                bool paused = hidden || pausedForFullscreen;
                AtlasPet atlasOut = null;
                foreach (DesktopPet p in pets) if (p is AtlasPet a && !a.Done) atlasOut = a;
                if (atlasOut != null) AtlasHousekeeping(atlasOut, now, paused);
                if (!paused && now >= nextAskAt) LookThingsUp(now);
                if (!paused && now >= nextWeatherAt) LookOutside(now);

                bool showing = pets.Count > 0 || island;
                if (!paused && showing)
                {
                    if (island) { shore.Resize(primary.Width / dpi, primary.Height / dpi, TaskbarTop); shore.Update(dt, Context(Cursor.Position), pets); }
                    var ctx = Context(Cursor.Position);
                    world.Pack.MouseBusy = (Control.MouseButtons & MouseButtons.Left) != 0;
                    ctx.Perches = atlasOut != null ? perches.Current : (IReadOnlyList<Surface>)new Surface[0];
                    if (now - lastWorldCheck > 1) { lastWorldCheck = now; ApplyWorldSettings(); }
                    if (world.Snowing && !island) ScanShelters(now);
                    else if (island && world.Shelters.Count > 0) world.Shelters = new List<Span>();
                    if (island && atlasOut != null && world.Cottage != null && !Underwater) ctx.Perches = HousePerches(ctx.Perches);
                    // On the way to another world everyone walks (or swims) along while the scenery slides past.
                    if (island && shore.Travelling)
                    {
                        world.Wonders.Update(dt, ctx, pets);      // the bridge and the igloo slide past with the land
                        foreach (DesktopPet p in pets)
                        {
                            if (p.Done) continue;
                            p.FacingRight = shore.TravelDir > 0;
                            p.Pose(Shore.InWater(p) ? p.CurrentClip : p.Show("run", "scurry", "hop", "waddle", "slither", "walk", "idle"), dt);
                        }
                    }
                    else director.Update(dt, ctx, pets);
                    // Movement in small steps for smoothness, at most 4 per tick.
                    double remaining = island && shore.Travelling ? 0 : dt;
                    int steps = 0;
                    while (remaining > 1e-6 && steps < 4)
                    {
                        double step = Math.Min(remaining, 1.0 / 30);
                        foreach (DesktopPet p in pets.ToArray()) p.Tick(step, ctx);
                        world.Animals.Update(step, ctx, pets, state.OceanDecorations,
                            (p, v) => p.Sprites = v == "default" ? art.Get(p.Info.Id) : art.Variant(p.Info.Id, v));
                        remaining -= step;
                        steps++;
                    }
                    if (island) world.Wonders.KeepOff(dt, ctx, pets);
                    foreach (DesktopPet p in pets) p.Settle(dt, !(p.Errand?.Hides == true || p.Errand is Visit inn && inn.Indoors || world.Wonders.Pulling && p is DogPet));
                    for (int i = pets.Count - 1; i >= 0; i--)
                    {
                        DesktopPet p = pets[i];
                        if (p.Done)
                        {
                            views[p].Dispose();
                            views.Remove(p);
                            pets.RemoveAt(i);
                        }
                        else views[p].Render(primary, dpi);
                    }
                    worldView.Render(world, ctx, primary, dpi, now, dt);
                    busView.Render(pets.Find(p => p.Errand is BusRide && !p.Done)?.Errand as BusRide, primary, dpi, now);
                    rocketView.Render(pets.Find(p => p.Errand is RocketRide && !p.Done)?.Errand as RocketRide, primary, dpi);
                    packView.Render(world, ctx.FloorY, island, island && shore.Flood > 0.3);
                    if (island) { shoreView.InkyOut = pets.Exists(p => p.Info.Id == "inky" && !p.Done); shoreView.Render(shore, world, primary, dpi, decorating != null); Arrange(); }
                    if (world.Pack.Tug.HasValue) { Vec t = world.Pack.Tug.Value; Native.SetCursorPos(primary.X + (int)Math.Round(t.X * dpi), primary.Bottom - (int)Math.Round(t.Y * dpi)); }
                }

                if (paused || !showing) { busView.Hide(); rocketView.Hide(); }
                if (!showing && !worldHidden) { worldView.Hide(); worldHidden = true; }
                if (showing) worldHidden = false;

                bool anyFast = false;
                foreach (DesktopPet p in pets) if (p.WantsFastTicks || p.Errand != null) { anyFast = true; break; }
                if (pets.Count > 0 && (worldView.Busy(world) || world.Pack.Busy)) anyFast = true;
                // Moving the whole sea is the heaviest thing we do, and 30 times a second is plenty for water.
                bool water = island && (shore.Flood > 0 || shore.Bits.Count > 0);
                int interval = Scheduler.IntervalMs(showing, anyFast || water, paused, state.BatterySaver || water);
                if (timer.Interval != interval) timer.Interval = interval;
            }
            catch (Exception ex)
            {
                Log.Write("Engine tick error: " + ex);
            }
        }

        /// <summary>Puts everything in the right order: water in front, then the land and whoever is on it, front to back.
        /// On the desktop it's all behind her apps; while flooded it's all in front of them.</summary>
        private static bool InClub(DesktopPet p) => p.Errand is Swim s && s.Inside;
        private void Arrange()
        {
            bool front = shore.Underwater || shore.Flood > 0;
            var order = new List<LayeredWindow>();
            if (front) order.Add(Buttons?.Invoke());      // never lose the way back up
            foreach (PetView v in views.Values) order.Add(v.SpeechWin);
            order.AddRange(packView.Leashes);
            order.Add(worldView.Fx);
            shoreView.AddFront(order);
            foreach (DesktopPet p in pets) if (Shore.InWater(p) && p.Errand is Ride) views[p].AddTo(order);      // Quacky on Arpa's back
            foreach (DesktopPet p in pets) if (Shore.InWater(p) && !(p.Errand is Ride) && !InClub(p)) views[p].AddTo(order);
            order.Add(shoreView.Win("clubfront"));
            foreach (DesktopPet p in pets) if (InClub(p)) views[p].AddTo(order);
            shoreView.AddBack(order);
            List<ShoreArt.Thing> things = ShoreArt.Things(shore, world, pets);
            var flying = new List<LayeredWindow>();
            foreach (DesktopPet p in pets) if (p.Errand is BusRide && busView.Shown) { PetView v = views[p]; flying.Add(v.SpeechWin); busView.AddTo(flying, () => v.AddTo(flying)); }       // in front of her apps, so she sees it
            foreach (DesktopPet p in pets) if (p.Errand is RocketRide && rocketView.Shown) { PetView v = views[p]; flying.Add(v.SpeechWin); rocketView.AddTo(flying); v.AddTo(flying); }
            for (int i = things.Count - 1; i >= 0; i--)
            {
                ShoreArt.Thing t = things[i];
                if (t.Home != null) order.Add(worldView.HomeWin(t.Home));
                else if (t.Wonder != null) order.Add(shoreView.WonderWin(t.Wonder));
                else if (t.Pet != null)
                {
                    // Up on her windows, Atlas may sit in front of them (if she lets the animals be on top).
                    if (!front && state.AlwaysOnTop && t.Pet is AtlasPet a && (a.IsPerched && a.PerchWindow > 0 || a.Activity == PetActivity.Flying || a.Activity == PetActivity.Arriving)) { views[t.Pet].AddTo(flying); flying.Add(views[t.Pet].SpeechWin); }
                    else if (!(t.Pet.Errand is IRideHome)) views[t.Pet].AddTo(order);
                }
                else order.Add(packView.Win((object)t.Toy ?? (object)t.Poop ?? t.Fight));
            }
            order.Add(shoreView.Win("land"));
            shoreView.AddWonders(order, "sky");
            if (!front) order.Add(worldView.Sky);      // the sun and moon cross the sky behind everything
            order.RemoveAll(w => w == null || flying.Contains(w));
            LayeredWindow.Arrange(order, front);
            LayeredWindow.Arrange(flying, true);
            if (front != wasFront) { wasFront = front; ViewChanged?.Invoke(); }      // the buttons come back in front of the water
        }

        /// <summary>Atlas likes Arpita's roof and the top of the birdhouse as much as her windows.</summary>
        private IReadOnlyList<Surface> HousePerches(IReadOnlyList<Surface> windows)
        {
            var all = new List<Surface>(windows);
            Home h = world.Cottage, b = world.Homes.Find(x => x.Kind.Kind == "birdhouse");
            double y = shore.LandY + Shore.CottageLane;
            all.Add(new Surface { Id = -1, Left = h.X - 66, X1 = h.X - 66, X2 = h.X + 50, Y = y + 94 * h.Kind.Scale });
            if (b != null) all.Add(new Surface { Id = -2, Left = b.X - 40, X1 = b.X - 40, X2 = b.X + 40, Y = y + b.Lift + 32 * b.Kind.Scale });
            return all;
        }

        public int AnimalsOnScreen => pets.Count;

        // ---------- Things the animals look up online (Art/feeds.json) ----------

        // ---------- The real weather (Weather.cs) ----------

        private double nextWeatherAt = 3;
        private bool askingWeather;

        /// <summary>Ask again now (she chose a town).</summary>
        public void RefreshWeather() { world.Outside = null; nextWeatherAt = 0; WakeUp(); }

        private void LookOutside(double now)
        {
            nextWeatherAt = now + 30 * 60;
            var set = state.SettingsFor("world");
            string town = WorldSetting("town", "");
            double? lat = Json.Num(Json.Get(set, "lat")), lon = Json.Num(Json.Get(set, "lon"));
            if (askingWeather || town == "" || lat == null || lon == null) return;
            askingWeather = true;
            var place = new Weather.Place { Name = town, Lat = lat.Value, Lon = lon.Value };
            bool metric = System.Globalization.RegionInfo.CurrentRegion.IsMetric;
            Task.Run(() => Weather.Ask(place, metric)).ContinueWith(t => ui.Post(_ =>
            {
                askingWeather = false;
                Weather got = t.Status == TaskStatus.RanToCompletion ? t.Result : null;
                if (got == null) nextWeatherAt = Now + 5 * 60;                 // offline: try again soon
                else if (WorldSetting("town", "") == town) world.Outside = got;
                else nextWeatherAt = 0;                                          // she changed it meanwhile
                WakeUp();
            }, null));
        }

        private void LookThingsUp(double now)
        {
            nextAskAt = now + 60;
            if (asking) return;
            Feed f = feeds.Due(pets.Where(p => !p.Done).Select(p => p.Info.Id), DateTime.UtcNow);
            if (f == null) return;
            asking = true;
            Task.Run(() => Feeds.Fetch(f)).ContinueWith(t => ui.Post(_ =>
            {
                asking = false;
                feeds.Accept(f, t.Status == TaskStatus.RanToCompletion ? t.Result : new List<string>(), DateTime.UtcNow);
                StateDirty?.Invoke();
                nextAskAt = Now + 5;      // another one may be due
            }, null));
        }

        // ---------- Atlas ----------

        private void AtlasHousekeeping(AtlasPet atlas, double now, bool paused)
        {
            if (!paused)
            {
                // Window tops to perch on: a full scan about once a second, and his own window every frame.
                if (now - lastPerchScan > 1.0) { lastPerchScan = now; perches.Refresh(primary, dpi); }
                else if (atlas.PerchWindow != 0) perches.Follow(atlas.PerchWindow, primary, dpi);
            }

            // His very first hello, once he's landed.
            var store = state.SettingsFor("atlas");
            if (atlas.HasLanded && !(store.TryGetValue("greeted", out object g) && g is bool gb && gb))
            {
                store["greeted"] = true;
                atlas.Greet();
                StateDirty?.Invoke();
            }

            // Keep a few new facts queued up. Small, occasional requests in the background.
            bool newDay = facts.FetchedDay != FunFacts.DayKey(DateTime.Now);
            if (!fetching && now >= nextFetchAt && (facts.WantsMore || newDay))
            {
                fetching = true;
                DateTime today = DateTime.Now;
                Task.Run(() => FunFacts.FetchAsync(today, newDay)).ContinueWith(t =>
                {
                    List<Fact> got = t.Status == TaskStatus.RanToCompletion ? t.Result : new List<Fact>();
                    ui.Post(_ =>
                    {
                        fetching = false;
                        // A day with no "on this day" results (offline) is retried later, not marked done.
                        bool gotDay = newDay && got.Exists(f => f.Source == "onthisday");
                        int added = facts.Accept(got, gotDay ? FunFacts.DayKey(today) : null);
                        if (got.Count == 0) fetchFailures++; else fetchFailures = 0;
                        // Offline: try again in 5, 10, 20... up to 60 minutes. Online: a short rest between batches.
                        nextFetchAt = Now + (got.Count == 0 ? Math.Min(3600, 300 * Math.Pow(2, fetchFailures - 1)) : 20);
                        if (added > 0) StateDirty?.Invoke();
                    }, null);
                });
            }
        }

        public void Dispose()
        {
            timer.Stop();
            timer.Dispose();
            foreach (PetView v in views.Values) v.Dispose();
            views.Clear();
            worldView.Dispose();
            shoreView.Dispose();
            packView.Dispose();
            busView.Dispose(); rocketView.Dispose();
            pets.Clear();
        }

        // ================= One animal's window =================

        private sealed class PetView : IDisposable
        {
            private readonly Engine engine;
            private readonly DesktopPet pet;
            private readonly LayeredWindow win = new LayeredWindow(false);
            private Frame lastFrame;
            private bool lastFacing;
            private double lastScale;
            private Point lastPos = new Point(int.MinValue, 0);
            private readonly Dictionary<Frame, Bitmap> cache = new Dictionary<Frame, Bitmap>();
            private readonly ContextMenuStrip menu = new ContextMenuStrip();

            public PetView(Engine engine, DesktopPet pet)
            {
                this.engine = engine;
                this.pet = pet;
                win.Text = pet.Info.Name;
                win.SetOnTop(engine.state.AlwaysOnTop);
                if (pet is DogPet dog) DogMouse(dog);
                else win.MouseClick += (s, e) =>
                {
                    if (e.Button == MouseButtons.Left)
                    {
                        if (engine.world.Animals.Click(pet, engine.Context(Cursor.Position), engine.pets))
                        { engine.WakeUp(); return; }
                        // A click wakes them from a nap, gets them off a perch, ends a ride...
                        if (pet.Errand != null) { if (!pet.Errand.EndsOnClick) { pet.Errand.Clicked(pet, engine.Context(Cursor.Position)); return; } pet.EndErrand(); }
                        pet.Hop();
                        engine.world.Voice.Clicked(pet);
                        engine.WakeUp();
                    }
                };
                if (!(pet is DogPet)) win.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) engine.OpenAnimal?.Invoke(pet.Info.Id); };
                menu.Items.Add("Chat with " + pet.Info.Name + "…", null, (s, e) => engine.OpenChat?.Invoke(pet.Info.Id));
                menu.Items.Add(pet.Info.Name + "'s controls…", null, (s, e) => engine.OpenControls?.Invoke(pet.Info.Id));
                if (pet is AtlasPet)
                    menu.Items.Add("Tell me a fun fact", null, (s, e) => engine.PetAction(pet.Info.Id, Panels.Fact));
                if (pet is DogPet dg) DogMenu(dg);
                foreach (PanelItem it in Panels.For(pet.Info)) if (it.Kind == PanelItemKind.Action && (it.Key == Panels.Found || new[] { "inky", "boop", "teddy" }.Contains(pet.Info.Id) && Registry.Find(pet.Info.Id)?.Actions.Exists(a => a.Key == it.Key) == true || it.Key.StartsWith(Personality.TrickPrefix) || pet.Info.IsPerson && it.Key != Panels.CallOver && it.Key != Panels.Chat)) { string k = it.Key; menu.Items.Add(it.Label, null, (s, e) => engine.PetAction(pet.Info.Id, k)); }
                if (pet.Info.Id == Arpita.Id)
                {
                    var us = new ToolStripMenuItem("With Manav");
                    foreach (string[] t in Manav.Together) { string k = t[0]; us.DropDownItems.Add(t[1], null, (s, e) => engine.CoupleAction(k)); }
                    menu.Items.Add(us);
                    menu.Opening += (s, e) => us.Visible = engine.pets.Exists(p => p.Info.Id == Manav.Id && !p.Done);
                }
                if (pet.Info.IsPerson)
                {
                    var here = new ToolStripMenuItem(Wonders.HereName); menu.Items.Add(here);
                    menu.Opening += (s, e) => { here.Text = Wonders.HereName; here.DropDownItems.Clear(); foreach (string[] t in Wonders.HereToDo()) { string k = t[0]; here.DropDownItems.Add(t[1], null, (s2, e2) => { engine.world.Wonders.Click(k, engine.Context(Cursor.Position), engine.pets, pet); engine.WakeUp(); }); } };
                    here.DropDownItems.Add("…");
                }
                if (pet.Info.IsPerson)
                {
                    var fam = new ToolStripMenuItem("With the family");
                    foreach (Family.Doing d in Family.Together.Where(x => x.At == null)) { string k = d.Key; fam.DropDownItems.Add(d.Title, null, (s, e) => { if (!Family.Start(k, engine.Context(Cursor.Position), engine.pets)) pet.Say("We need everybody for that!", 2.5); engine.WakeUp(); }); }
                    menu.Items.Add(fam);
                    menu.Opening += (s, e) => fam.Visible = engine.pets.Exists(p => Family.Is(p.Info.Id) && !p.Done);
                }
                List<string> looks = Looks.Of(pet.Info.Id);
                if (looks.Count > 1)
                {
                    var look = new ToolStripMenuItem("Look");
                    foreach (string l in looks)
                    {
                        string mine = l;
                        look.DropDownItems.Add(new ToolStripMenuItem(pet.Info.Id == "teddy" && l == "default" ? "Spotted" : Registry.SkinLabel(l), null, (s, e) => { engine.state.SettingsFor(pet.Info.Id)[Panels.SkinSetting] = Registry.SkinLabel(mine); engine.ApplySettings(); engine.StateDirty?.Invoke(); }) { Tag = l });
                    }
                    look.DropDownOpening += (s, e) => { foreach (ToolStripMenuItem i in look.DropDownItems) i.Checked = (string)i.Tag == Panels.SkinOf(engine.state, pet.Info.Id); };
                    menu.Items.Add(look);
                }
                menu.Items.Add("Come here!", null, (s, e) => engine.PetAction(pet.Info.Id, Panels.CallOver));
                menu.Items.Add("Put " + pet.Info.Name + " away", null, (s, e) => engine.PutAwayRequested?.Invoke(pet.Info.Id));
                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("Open Arpita's Animals", null, (s, e) => engine.OpenAnimal?.Invoke(pet.Info.Id));
                win.ContextMenuStrip = menu;
            }

            /// <summary>Click to pet, double-click for belly rubs, drag to pick him up (drop him on his bed and he stays there).</summary>
            private void DogMouse(DogPet dog)
            {
                bool down = false; Vec start = default(Vec);
                win.MouseDown += (s, e) =>
                {
                    if (e.Button != MouseButtons.Left) return;
                    if (e.Clicks >= 2) { dog.BellyRub(); engine.WakeUp(); return; }
                    down = true; start = engine.Context(Cursor.Position).Cursor;
                };
                win.MouseMove += (s, e) =>
                {
                    if (!down || dog.IsHeld) return;
                    Vec c = engine.Context(Cursor.Position).Cursor;
                    if (c.DistanceTo(start) > 5) { dog.PickUp(c); engine.WakeUp(); }
                };
                win.MouseUp += (s, e) =>
                {
                    if (e.Button != MouseButtons.Left || !down) return;
                    down = false;
                    if (dog.IsHeld)
                    {
                        PetContext c = engine.Context(Cursor.Position);
                        Home bed = engine.world.HomeOf(dog.Info.Id);
                        double lane = c.Shore != null ? Shore.HomeLane : 0;
                        if (bed != null && Math.Abs(c.Cursor.X - bed.X) < bed.WidthPt / 2 + 12 && c.Cursor.Y < c.FloorY + lane + 80) dog.PutInBed(); else dog.LetGo();
                    }
                    else dog.Pet();
                    engine.WakeUp();
                };
            }

            private void DogMenu(DogPet dog)
            {
                string id = dog.Info.Id;
                var leash = new ToolStripMenuItem("Walkies (leash on)", null, (s, e) => engine.PetAction(id, "leash"));
                var bed = new ToolStripMenuItem("Put in bed", null, (s, e) => engine.PetAction(id, "bed"));
                menu.Items.Add(dog.IsZorro ? "Belly rubs" : "Scratches", null, (s, e) => engine.PetAction(id, "belly"));
                menu.Items.Add(leash); menu.Items.Add(bed);
                menu.Items.Add(dog.IsZorro ? "Zoomies!" : "Zoomies (rare!)", null, (s, e) => engine.PetAction(id, "zoomies"));
                menu.Items.Add("Play fight", null, (s, e) => engine.PetAction(id, "fight"));
                menu.Items.Add("Throw the ball", null, (s, e) => engine.PetAction(id, "ball"));
                menu.Items.Add("Throw a stick", null, (s, e) => engine.PetAction(id, "stick"));
                menu.Items.Add("Rope toy", null, (s, e) => engine.PetAction(id, "toy"));
                menu.Items.Add("Potty break", null, (s, e) => engine.PetAction(id, "potty"));
                var scoop = new ToolStripMenuItem("Scoop up after them", null, (s, e) => engine.PetAction(id, "scoop"));
                menu.Items.Add(scoop);
                menu.Opening += (s, e) => { leash.Text = dog.Leashed ? "Take the leash off" : "Walkies (leash on)"; bed.Text = dog.InBed ? "Let out of bed" : "Put in bed"; scoop.Enabled = engine.world.Pack.Poops.Count > 0; };
                menu.Items.Add(new ToolStripSeparator());
            }

            public LayeredWindow SpeechWin => bubbleKey != null ? bubbleWin : null;
            /// <summary>Adds this animal's windows, front first.</summary>
            public void AddTo(List<LayeredWindow> order) { if (ufoShown) order.Add(ufoWin); order.Add(win); }

            // Speech bubble
            private LayeredWindow bubbleWin;
            private int bubbleFor = -1;

            public void SetOnTop(bool v) { win.SetOnTop(v); bubbleWin?.SetOnTop(v); }
            public void ReassertZOrder() { win.ReassertZOrder(); bubbleWin?.ReassertZOrder(); }
            public void Hide() { win.HideWindow(); bubbleWin?.HideWindow(); ufoWin?.HideWindow(); bubbleKey = null; lastFrame = null; }

            // ---- UFO (Arpa's UFO mode): saucer + see-through beam in its own click-through window ----
            private LayeredWindow ufoWin;
            private bool ufoShown;

            private void RenderUfo(Rectangle primary, double dpi)
            {
                var gp = pet as GraphPet;
                GraphPet.UfoInfo u = gp?.Ufo;
                if (u == null)
                {
                    if (ufoShown) { ufoWin.HideWindow(); ufoShown = false; }
                    return;
                }
                if (ufoWin == null)
                {
                    ufoWin = new LayeredWindow(true) { Text = "UFO" };
                    ufoWin.SetOnTop(engine.state.AlwaysOnTop);
                }
                double k = 3 * dpi;                                   // chunky pixels, a bit bigger than the animals
                int s = Math.Max(1, (int)Math.Round(k));
                int cx = (int)Math.Round(primary.X + u.X * dpi);
                int cy = (int)Math.Round(primary.Bottom - u.Y * dpi);
                int beamEnd = (int)Math.Round(primary.Bottom - u.BeamTo * dpi);
                int beamPx = u.Beam ? Math.Max(0, (beamEnd - cy) / s - (Ufo.SaucerH - Ufo.CenterY)) : 0;
                using (Bitmap b = Ufo.Render(beamPx, k, u.Time, out int w, out int _))
                    ufoWin.SetContent(b, cx - w * s / 2, cy - Ufo.CenterY * s);
                ufoShown = true;
            }

            private string bubbleKey;
            private Size bubbleSize;
            private int[] idleBounds;

            /// <summary>Shows Atlas's bubble over his head (or below him near the top of the screen).
            /// Only redraws when the words or the tail position change; otherwise it just moves.</summary>
            private void RenderBubble(int left, int top, double scale, Rectangle screen, double dpi)
            {
                var atlas = pet as AtlasPet;
                // Atlas reads out facts; everyone else says short things (and so does he).
                bool fact = atlas?.SpeechText != null;
                string text = fact ? atlas.SpeechText : pet.SpeechLine, lead = fact ? atlas.SpeechLead : pet.SpeechHead;
                int said = fact ? atlas.SpeechId : -pet.SpeechCount;
                if (text == null)
                {
                    if (bubbleKey != null) { bubbleWin?.HideWindow(); bubbleKey = null; }
                    return;
                }
                if (bubbleWin == null)
                {
                    bubbleWin = new LayeredWindow(false) { Text = pet.Info.Name + " says" };
                    bubbleWin.SetOnTop(engine.state.AlwaysOnTop);
                    bubbleWin.MouseClick += (s, e) => { atlas?.DismissSpeech(); pet.Hush(); engine.WakeUp(); };
                }
                if (idleBounds == null) idleBounds = pet.Sprites.Get("idle").Frames[0].OpaqueBounds();
                int headTop = top + (int)(idleBounds[1] * scale);
                int feet = top + (int)((idleBounds[1] + idleBounds[3]) * scale);
                int cx = left + (int)((idleBounds[0] + idleBounds[2] / 2.0) * scale);

                if (bubbleFor != said)
                {
                    using (Bitmap probe = Bubble.Render(lead, text, dpi, true)) bubbleSize = probe.Size;
                    bubbleFor = said;
                }
                int bw = bubbleSize.Width, bh = bubbleSize.Height;
                bool down = headTop - bh - 2 >= screen.Top + 4;
                int by = down ? headTop - bh - 2 : feet + 2;
                int bx = Math.Max(screen.Left + 4, Math.Min(screen.Right - bw - 4, cx - bw / 2));
                int tail = cx - bx;
                string key = said + "|" + down + "|" + tail / 4;
                if (key != bubbleKey)
                {
                    using (Bitmap b = Bubble.Render(lead, text, dpi, down, tail)) bubbleWin.SetContent(b, bx, by);
                    bubbleKey = key;
                }
                else bubbleWin.MoveTo(bx, by);
            }
            public void Invalidate() { lastFrame = null; ClearCache(); }

            public void Render(Rectangle primary, double dpi)
            {
                double scale = pet.Scale * dpi;
                // In the fight cloud, or on the land while we're underwater: nothing to see.
                bool gone = (pet as DogPet)?.Hidden == true || pet.Errand is Visit { Indoors: true } || pet.Errand?.Hides == true || engine.world.Wonders.Pulling && pet is DogPet || engine.island && engine.shore.Flood >= 0.97 && !Shore.InWater(pet) && !(pet.Errand is IRideHome);
                if (gone)
                {
                    if (lastFrame != null) { win.HideWindow(); lastFrame = null; ufoWin?.HideWindow(); }
                    if ((pet as DogPet)?.Hidden == true) RenderBubble((int)Math.Round(primary.X + pet.Pos.X * dpi - 30 * scale), (int)Math.Round(primary.Bottom - pet.Pos.Y * dpi - 60 * scale), scale, primary, dpi);
                    else if (bubbleKey != null) { bubbleWin?.HideWindow(); bubbleKey = null; }
                    return;
                }
                Frame f = engine.art.Pose(pet, engine.world.Look.Hat, out double ax, out double ground);      // Santa hats at Christmas, witch hats at Halloween
                int left = (int)Math.Round(primary.X + (pet.Pos.X + pet.Slip.X) * dpi - ax * scale);
                int top = (int)Math.Round(primary.Bottom - (pet.Pos.Y + pet.Slip.Y) * dpi - ground * scale);
                if (!ReferenceEquals(f, lastFrame) || pet.FacingRight != lastFacing || scale != lastScale)
                {
                    if (scale != lastScale || cache.Count > 220) ClearCache();
                    if (!cache.TryGetValue(f, out Bitmap bmp))
                    {
                        bmp = SpriteLibrary.ToBitmap(f.Px, f.W, f.H, scale);
                        cache[f] = bmp;
                    }
                    win.SetContent(bmp, left, top);
                    lastFrame = f;
                    lastFacing = pet.FacingRight;
                    lastScale = scale;
                    lastPos = new Point(left, top);
                }
                else if (left != lastPos.X || top != lastPos.Y)
                {
                    win.MoveTo(left, top);
                    lastPos = new Point(left, top);
                }
                RenderBubble(left, top, scale, primary, dpi);
                if (pet is GraphPet) RenderUfo(primary, dpi);
            }

            private void ClearCache()
            {
                foreach (Bitmap b in cache.Values) b.Dispose();
                cache.Clear();
            }

            public void Dispose()
            {
                win.HideWindow();
                win.Dispose();
                bubbleWin?.HideWindow();
                bubbleWin?.Dispose();
                ufoWin?.HideWindow();
                ufoWin?.Dispose();
                menu.Dispose();
                ClearCache();
            }
        }
    }
}
