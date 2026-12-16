using System;
using System.Linq;
using System.Text;
using ArpitaCore;

namespace ArpitaTests
{
    public static class CottageTests
    {
        /// <summary>A made-up pack (1000 rounds, so the test is quick). mac/Sources/WorldTest.swift opens the same one.</summary>
        private const string Sample = "QUFDT1RUMQoAAAPoc3Nzc3Nzc3Nzc3Nzc3Nzc2lpaWlpaWlpaWlpaWlpaWlOP2vPrBdIMxfU7adbSARX45cHBmFJR/87J1scz4IJFRc0ma4EbicxIdgEP90kFje/Rac2LQY1MwuS53K9alC0CIHqpup40gWql/9kJbf+jPQNS8EjgxuQ9TCj/rFikObv+/c+mlEpjqGNbh3ePUqX4XSAQELljZm6HaHoZE0O6Nby/1z4+vxH5QAYXtF7QBZChX7VAalNivYcDFClTXVaTmHC4g12OXOxWDwxaosmYan9TN/tF18F3MKDzhHLI7jWtWOoBhImDS/ZN262913JgUme29Ka9HwEF5VSjRM7gBVVdIb2fysH/i0OfHbLRMBGm1sOJ1xs1+aDToczkZV0G0jBR2LGW225J084O+uNx+Un93s6HpJ/LjZ2oSImxBN8KZY/SttbLBp61VwiOBBQlnZDBhxAex0HNs54AnPM5w==";

        [Test]
        public static void HerPhraseOpensTheCottageAndNothingElseDoes()
        {
            byte[] pack = Convert.FromBase64String(Sample);
            CottagePack p = CottagePack.Open(pack, CottagePack.KeyFor(pack, "  Purple otter, LANTERN   soup! "));
            Assert.True(p != null, "didn't open");
            Assert.Equal("Hi \u2764 there", p.Letter);
            Assert.Equal("one,three", string.Join(",", p.Photos.Select(f => Encoding.ASCII.GetString(f.Jpeg))));
            Assert.Equal("August 21, 2025", CottagePack.Label(p.Photos[0].Taken));
            Assert.Equal("", CottagePack.Label(p.Photos[1].Taken));
            Assert.True(CottagePack.Open(pack, CottagePack.KeyFor(pack, "purple otter lantern soap")) == null, "opened with the wrong phrase");
            byte[] changed = (byte[])pack.Clone(); changed[60] ^= 1;
            Assert.True(CottagePack.Open(changed, CottagePack.KeyFor(changed, "purple otter lantern soup")) == null, "opened after someone changed it");
            Assert.True(CottagePack.Open(new byte[0], new byte[32]) == null && CottagePack.KeyFor(null, "x") == null);
        }

        [Test]
        public static void SpecialDaysCountDown()
        {
            byte[] pack = Convert.FromBase64String(Sample);
            CottagePack p = CottagePack.Open(pack, CottagePack.KeyFor(pack, "purple otter lantern soup"));
            var today = new DateTime(2026, 12, 16, 22, 0, 0);
            Assert.Equal("Your birthday 4,Our anniversary 74", string.Join(",", p.Coming(today).Select(d => d.Name + " " + d.DaysLeft(today))));
            Assert.Equal(0, p.On(today).Count);
            Assert.Equal("Happy birthday, Arpita!", p.On(new DateTime(2026, 12, 20, 23, 59, 0))[0].Greeting(new DateTime(2026, 12, 20)));
            Assert.Equal(364, p.Days[1].DaysLeft(new DateTime(2026, 12, 21)));
            Assert.Equal("Happy anniversary! 3 years of us.", p.On(new DateTime(2027, 2, 28))[0].Greeting(new DateTime(2027, 2, 28)));
            Assert.Equal("Happy anniversary! 4 years of us.", p.On(new DateTime(2028, 2, 29))[0].Greeting(new DateTime(2028, 2, 29)));
        }
    }
}
