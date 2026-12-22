using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
    public static class RegistryTests
    {
        [Test]
        public static void RegistryHasElevenCompanionsWithAtLeastFourSkinsEach()
        {
            Assert.Equal(15, Registry.All.Count);   // the manual's 11 + Clover, Inky, Boop and Teddy
            foreach (CompanionSpec s in Registry.All.Values)
            {
                if (s.Id != "inky" && s.Id != "boop") Assert.True(s.Skins.Count >= 4, s.Id + " needs default + 3 skins");
                Assert.Equal("default", s.Skins[0], s.Id);
                foreach (string common in new[] { "idle", "sleep", "happy", "curious", "startled", "pet_reaction" })
                    Assert.True(s.Animations.ContainsKey(common), s.Id + " missing " + common);
            }
            Assert.False(Registry.Find("noodle").Animations.ContainsKey("blink"), "snakes don't blink");
            Assert.True(Registry.Find("sheldon").Implemented);
        }

        [Test]
        public static void BehaviourGraphsOnlyPointAtRealStatesAndClips()
        {
            foreach (CompanionSpec s in Registry.All.Values.Where(x => x.Graph != null))
            {
                Graph g = s.Graph;
                Assert.True(g.Nodes.ContainsKey(g.Start), s.Id + " start");
                foreach (GraphNode n in g.Nodes.Values)
                {
                    Assert.True(s.Animations.ContainsKey(n.Clip), s.Id + "." + n.Name + " plays unknown clip " + n.Clip);
                    Assert.True(n.Next.Count > 0, s.Id + "." + n.Name + " is a dead end");
                    foreach (var nx in n.Next) Assert.True(g.Nodes.ContainsKey(nx.Key), s.Id + "." + n.Name + " → " + nx.Key);
                }
                foreach (var ev in g.Events) foreach (string to in ev.Value.Values) Assert.True(g.Nodes.ContainsKey(to), s.Id + " event " + ev.Key + " → " + to);
                foreach (PanelAction a in s.Actions) if (s.Id != "inky" && s.Id != "boop" && s.Id != "teddy") Assert.True(g.Nodes.ContainsKey(a.Key), s.Id + " action " + a.Key);
            }
        }

        [Test]
        public static void SkinLabelsRoundTrip()
        {
            Assert.Equal("Sunset Pink", Registry.SkinLabel("sunset_pink"));
            Assert.Equal("sunset_pink", Registry.SkinId("Sunset Pink"));
            var st = new AppState();
            Assert.Equal("default", Panels.SkinOf(st, "sheldon"));
            st.SettingsFor("sheldon")[Panels.SkinSetting] = "Galaxy";
            Assert.Equal("galaxy", Panels.SkinOf(st, "sheldon"));
            st.SettingsFor("sheldon")[Panels.SkinSetting] = "Rainbow";   // unknown → default
            Assert.Equal("default", Panels.SkinOf(st, "sheldon"));
        }

        [Test]
        public static void AtlasUsesHandWrittenControllerWithRegistrySkins()
        {
            CompanionSpec atlas = Registry.Find("atlas");
            Assert.True(atlas.Implemented);
            Assert.True(atlas.HasSkins);
            Assert.True(atlas.Graph == null, "Atlas must keep AtlasPet");
            Assert.Equal(4, atlas.Skins.Count);
            Assert.True(Panels.For(Roster.Find("atlas")).Any(i => i.Key == Panels.SkinSetting));
            Assert.Equal("olly,quacky,zorro,bruno,atlas,sheldon,bubbles,bandit,noodle,mochi,gilly,sprout,pebble,pudding,tater,clover,inky,boop,teddy,arpita,manny,arpit,antra,mama,papa,diya,tierra", string.Join(",", Roster.All.Select(p => p.Id)));
        }
    }

    public static class SheldonTests
    {
        // ---------- helpers ----------

        private static string ArtDir()
        {
            string d = AppContext.BaseDirectory;
            for (int i = 0; i < 8 && d != null; i++, d = Path.GetDirectoryName(d))
            {
                string p = Path.Combine(d, "src", "App", "Art");
                if (Directory.Exists(p)) return p;
            }
            throw new DirectoryNotFoundException("src/App/Art");
        }

        /// <summary>Stand-in artwork with the registry's frame counts and timings (tests can't decode PNGs).</summary>
        private static SpriteSet FakeArt(CompanionSpec spec, uint color = 0xFF9A6236)
        {
            var set = new SpriteSet { GroundRow = 48, AnchorX = 30.5 };
            foreach (var a in spec.Animations)
            {
                var frames = Enumerable.Range(0, a.Value.Frames).Select(i =>
                {
                    var px = new uint[60 * 50];
                    for (int y = 30; y < 48; y++) for (int x = 14; x < 46; x++) px[y * 60 + x] = color;
                    px[0] = 0xFF000000u | (uint)i;   // keep frames distinct
                    return new Frame(60, 50, px);
                }).ToArray();
                set.Add(a.Key, new Clip(frames, a.Value.FrameMs / 1000.0));
            }
            return set;
        }

        private static GraphPet Make(double x = 600)
        {
            CompanionSpec spec = Registry.Find("sheldon");
            return new GraphPet(Roster.Find("sheldon"), FakeArt(spec), () => 1.0, x, spec);
        }

        private static PetContext World(List<DesktopPet> pets, double now) => new PetContext
        {
            Screen = new RectD(0, 0, 1366, 768), FloorY = 40, Cursor = new Vec(683, 400), Now = now, Pets = pets,
        };

        private static double Run(List<DesktopPet> pets, double from, double seconds, Action<double> each = null)
        {
            double t = from;
            for (; t < from + seconds; t += 1.0 / 30)
            {
                var ctx = World(pets, t);
                foreach (DesktopPet p in pets.ToArray()) p.Update(1.0 / 30, ctx);
                each?.Invoke(t);
            }
            return t;
        }

        private static int PngWidth(byte[] b) => (b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19];
        private static int PngHeight(byte[] b) => (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];

        // ---------- art ----------

        [Test]
        public static void ArtCoversEveryRegistryAnimationAtNativeSize()
        {
            CompanionSpec spec = Registry.Find("sheldon");
            string dir = ArtDir();
            var meta = Json.Obj(Json.Parse(File.ReadAllText(Path.Combine(dir, "sheldon.json"))));
            Assert.Equal(60, (int)Json.Num(Json.Get(meta, "cellW")).Value);
            Assert.Equal(50, (int)Json.Num(Json.Get(meta, "cellH")).Value);
            Assert.Equal(48, (int)Json.Num(Json.Get(meta, "groundY")).Value, "same ground row as Zorro & Bruno");
            var anims = Json.Obj(Json.Get(meta, "anims"));
            foreach (var a in spec.Animations)
            {
                Assert.True(anims.ContainsKey(a.Key), "no art for " + a.Key);
                Assert.Equal(a.Value.Frames, (int)Json.Num(Json.Get(Json.Obj(anims[a.Key]), "frames")).Value, a.Key);
                byte[] png = File.ReadAllBytes(Path.Combine(dir, "sheldon", a.Key + ".png"));
                Assert.Equal(60 * a.Value.Frames, PngWidth(png), a.Key + " strip width");
                Assert.Equal(50, PngHeight(png), a.Key + " strip height");
            }
            var pals = Json.Obj(Json.Get(meta, "palettes"));
            foreach (string skin in spec.Skins) Assert.True(pals.ContainsKey(skin), "no palette for skin " + skin);
        }

        [Test]
        public static void SkinsAreExactColourSwapsOfTheSameFrames()
        {
            CompanionSpec spec = Registry.Find("sheldon");
            SpriteSet art = FakeArt(spec);
            SpriteSet galaxy = art.Recolored(new Dictionary<uint, uint> { [0xFF9A6236] = 0xFF3B3F8F });
            Frame a = art.Get("walk").Frames[3], b = galaxy.Get("walk").Frames[3];
            Assert.Equal(a.W, b.W);
            Assert.Equal(a.H, b.H);
            Assert.Equal(0xFF3B3F8Fu, b.Px[40 * 60 + 20]);
            Assert.Equal(0u, b.Px[5 * 60 + 5], "transparent stays transparent");
            Assert.Equal(a.Px[0], b.Px[0], "unmapped colours untouched");
            Assert.Equal(art.Get("walk").SecondsPerFrame, galaxy.Get("walk").SecondsPerFrame);
            Assert.Equal(art.GroundRow, galaxy.GroundRow);
        }

        // ---------- behaviour ----------

        [Test]
        public static void ShellSequenceFollowsTheTransitionGraph()
        {
            var sheldon = Make();
            var pets = new List<DesktopPet> { sheldon };
            double t = Run(pets, 0, 1);
            Assert.True(sheldon.Trigger("retract"));
            var seen = new List<string> { "retract" };
            Run(pets, t, 120, _ => { if (seen[seen.Count - 1] != sheldon.State) seen.Add(sheldon.State); });

            var allowed = new Dictionary<string, string[]>
            {
                ["retract"] = new[] { "hidden" },
                ["hidden"] = new[] { "peek", "emerge" },
                ["peek"] = new[] { "hidden", "emerge" },
                ["emerge"] = new[] { "idle" },
            };
            for (int i = 0; i + 1 < seen.Count; i++)
                if (allowed.TryGetValue(seen[i], out string[] ok))
                    Assert.True(ok.Contains(seen[i + 1]), "bad transition " + seen[i] + " → " + seen[i + 1] + " in " + string.Join(",", seen));
            Assert.Equal("hidden", seen[1]);
            Assert.True(seen.Contains("emerge") && seen.IndexOf("idle") > seen.IndexOf("emerge"), "came back out: " + string.Join(",", seen));
        }

        [Test]
        public static void RetractTakesItsRegistryTime()
        {
            var sheldon = Make();
            var pets = new List<DesktopPet> { sheldon };
            double t = Run(pets, 0, 1);
            sheldon.Trigger("retract");
            double start = t, end = -1;
            Run(pets, t, 3, now => { if (end < 0 && sheldon.State != "retract") end = now; });
            Assert.Near(6 * 0.120, end - start, 0.07);   // 6 frames × 120 ms
        }

        [Test]
        public static void ClickingTheShellMakesHimPeekAndRowdyDogsMakeHimHide()
        {
            var sheldon = Make(600);
            var pets = new List<DesktopPet> { sheldon };
            double t = Run(pets, 0, 1);
            sheldon.Trigger("hidden");
            sheldon.Hop();   // a click
            Assert.Equal("peek", sheldon.State);

            sheldon.Trigger("idle");
            sheldon.Hop();
            Assert.Equal("happy", sheldon.State);

            // Zorro chasing Quacky right past him
            sheldon.Trigger("idle");
            var zorro = new StandInPet(Roster.Find("zorro"), Art.Olly(), () => 1.0, 640);
            var quacky = new StandInPet(Roster.Find("quacky"), Art.Quacky(), () => 1.0, 700);
            pets.Add(zorro); pets.Add(quacky);
            bool hid = false;
            Run(pets, t, 600, _ => { if (zorro.Activity == PetActivity.Chasing && sheldon.State == "retract") hid = true; });
            Assert.True(hid, "hid in his shell when the chase came by");
        }

        [Test]
        public static void SwitchingSkinKeepsPositionStateAndAnimation()
        {
            var sheldon = Make(500);
            var pets = new List<DesktopPet> { sheldon };
            double t = Run(pets, 0, 1);
            sheldon.Trigger("walk");
            t = Run(pets, t, 1.3);
            var before = (sheldon.Pos, sheldon.State, sheldon.CurrentClip, sheldon.FacingRight, sheldon.CurrentFrame.Px[0]);
            sheldon.Sprites = sheldon.Sprites.Recolored(new Dictionary<uint, uint> { [0xFF9A6236] = 0xFF6F7A34 });
            var after = (sheldon.Pos, sheldon.State, sheldon.CurrentClip, sheldon.FacingRight, sheldon.CurrentFrame.Px[0]);
            Assert.Equal(before, after);
            Assert.Equal(0xFF6F7A34u, sheldon.CurrentFrame.Px[40 * 60 + 20]);
        }

        [Test]
        public static void WalksSlowlyStaysOnTheTaskbarAndLeaves()
        {
            var sheldon = Make(100);
            var pets = new List<DesktopPet> { sheldon };
            double maxSpeed = 0, lastX = sheldon.Pos.X;
            double t = Run(pets, 0, 900, _ =>
            {
                Assert.True(sheldon.Pos.X >= 0 && sheldon.Pos.X <= 1366, "x " + sheldon.Pos.X);
                Assert.True(sheldon.Pos.Y >= 39.9 && sheldon.Pos.Y < 140, "y " + sheldon.Pos.Y);
                maxSpeed = Math.Max(maxSpeed, Math.Abs(sheldon.Pos.X - lastX) * 30);
                lastX = sheldon.Pos.X;
            });
            Assert.True(maxSpeed <= Roster.Find("sheldon").WalkSpeed + 0.5, "too fast for a turtle: " + maxSpeed);
            sheldon.Leave(World(pets, t));
            Run(pets, t, 60);
            Assert.True(sheldon.Done, "walked off");
        }

        [Test]
        public static void ControlPanelHasHisButtonsAndLooks()
        {
            List<PanelItem> items = Panels.For(Roster.Find("sheldon"));
            Assert.True(items.Any(i => i.Key == "retract" && i.Kind == PanelItemKind.Action && !i.ComingSoon));
            Assert.True(items.Any(i => i.Key == "nibble"));
            PanelItem look = items.Single(i => i.Key == Panels.SkinSetting);
            Assert.Equal("Default,Moss,Desert,Galaxy,Pink", string.Join(",", look.Options));
            // Existing animals keep their panels.
            Assert.False(Panels.For(Roster.Find("zorro")).Any(i => i.Key == Panels.SkinSetting));
        }
    }
}
