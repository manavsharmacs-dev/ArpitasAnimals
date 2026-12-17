using System;
using System.IO;
using System.Linq;
using ArpitaCore;

namespace ArpitaTests
{
    public static class SeasonTests
    {
        private static string Art(string name)
        {
            string d = AppDomain.CurrentDomain.BaseDirectory;
            while (d != null && !File.Exists(Path.Combine(d, "src", "App", "Art", name))) d = Path.GetDirectoryName(d);
            return Path.Combine(d, "src", "App", "Art", name);
        }
        private static string On(int y, int m, int d) => Seasons.At("auto", new DateTime(y, m, d, 21, 0, 0)).Id;

        [Test]
        public static void TheIslandFollowsTheYearByItself()
        {
            Seasons.Load(File.ReadAllText(Art("seasons.json")));
            Assert.Equal("christmas,newyear,newyear,winter,lohri,lohri,valentine,holi,stpatrick,easter,spring,july4,summer,rakhi,ganesh,dussehra,halloween,diwali,autumn,thanksgiving,christmas", string.Join(",",
                On(2026, 12, 25), On(2026, 12, 31), On(2027, 1, 1), On(2027, 1, 5), On(2027, 1, 13), On(2027, 1, 14), On(2027, 2, 10), On(2027, 3, 22), On(2027, 3, 17), On(2027, 3, 28), On(2027, 5, 1), On(2027, 7, 4), On(2027, 7, 20),
                On(2027, 8, 17), On(2027, 9, 6), On(2027, 10, 5), On(2027, 10, 31), On(2027, 10, 29), On(2027, 11, 10), On(2027, 11, 25), On(2027, 12, 2)));
            Assert.Equal("", Seasons.At("off", new DateTime(2026, 12, 25)).Id);
            Assert.Equal("christmas", Seasons.At("on", new DateTime(2027, 7, 4)).Id);
            Assert.Equal("holi", Seasons.At("holi", new DateTime(2027, 7, 4)).Id);
            Assert.Equal("Happy Diwali!", Seasons.Today(new DateTime(2028, 10, 17)).Say);
            Assert.True(Seasons.Today(new DateTime(2028, 10, 18)) == null);
        }

        [Test]
        public static void EveryHolidayGetsItsDayEveryYearAndHasItsPictures()
        {
            Seasons.Load(File.ReadAllText(Art("seasons.json")));
            foreach (Holiday h in Seasons.Holidays)
            {
                Assert.True(h.Days.Select(d => d.Year).Distinct().Count() == 35, h.Id + " is missing a year");
                // Two can only ever share a day by coincidence; then the first one listed shows.
                int own = h.Days.Count(d => Seasons.Up(d).Id == h.Id);
                Assert.True(own >= 33, h.Id + " has its own day only " + own + " times");
            }
            foreach (string id in Seasons.Ids)
            {
                foreach (string n in new[] { "cottage_", "out_" }) Assert.True(File.Exists(Art("homes/" + n + id + ".png")), n + id);
                SeasonLook l = Seasons.Of(id, "summer");
                Assert.True(l.Grass.Length == 4 && l.Bush.Length == 3 && l.Flowers.Length > 0 && l.String.Length > 0 && (l.Fall == "") == (l.Id == "christmas" || l.FallColors.Length == 0), id);
            }
            Assert.Equal(21, Seasons.Ids.Count());
        }
    }
}
