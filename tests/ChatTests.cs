using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using ArpitaCore;
using OllyCore;

namespace ArpitaTests
{
public static class ChatTests
{
    private const string Book = "{\"model\":\"deepseek-flash\",\"prompt\":[\"You are {name} ({species}): {voice}.\"],\"errors\":{\"key\":\"KEY\",\"money\":\"MONEY\",\"offline\":\"OFFLINE\",\"other\":\"OTHER\"},\"anyone\":{\"voice\":\"nice\",\"hello\":\"Hi\",\"ask\":[\"a\"]},\"characters\":{\"quacky\":{\"voice\":\"a duck\",\"hello\":\"Quack\",\"ask\":[\"b\",\"c\"]}}}";
    private static string Words(string s) => "data: {\"choices\":[{\"delta\":{\"content\":" + Json.Serialize(s) + "}}]}";

    [Test]
    public static void AnAnswerArrivesAFewWordsAtATimeAndIsRemembered()
    {
        PetChat.Load(Book);
        var c = new PetChat(); int changes = 0; string body = null; c.Changed += () => changes++;
        c.Transport = (url, key, b, line, stop) =>
        {
            Assert.Equal("https://api.deepseek.com/chat/completions", url); Assert.Equal("sk-x", key); body = b;
            line(": keep-alive"); line(Words(" Qua")); line(""); line(Words("ck! Paris.")); line("data: [DONE]");
            return Task.FromResult(200);
        };
        c.Ask("quacky", " Capital of France? ", "sk-x").Wait();
        Assert.Equal("Capital of France?|Quack! Paris.", string.Join("|", c.With("quacky").Select(l => l.Text)));
        Assert.True(changes >= 4 && c.Who == null);
        Assert.True(body.Contains("deepseek-flash") && body.Contains("\"disabled\"") && body.Contains("Mallard Duck") && !body.Contains("sk-x"), body);
        c.Ask("quacky", "And Spain?", "sk-x").Wait();
        Assert.True(body.Contains("Paris.") && body.Contains("And Spain?"), "it remembers");
        Assert.Equal(0, c.With("olly").Count);
    }

    [Test]
    public static void ItLooksThingsUpAndCarriesOn()
    {
        PetChat.Load(Book);
        var c = new PetChat(); int round = 0; string second = null;
        c.Transport = (url, key, b, line, stop) =>
        {
            if (round++ == 0)
            {
                line("data: {\"choices\":[{\"delta\":{\"tool_calls\":[{\"index\":0,\"id\":\"t1\",\"function\":{\"name\":\"no_such\",\"arguments\":\"{\\\"a\\\"\"}}]}}]}");
                line("data: {\"choices\":[{\"delta\":{\"tool_calls\":[{\"index\":0,\"function\":{\"arguments\":\":1}\"}}]}}]}");
            }
            else { second = b; line(Words("Done.")); }
            return Task.FromResult(200);
        };
        c.Ask("olly", "look", "sk-x").Wait();
        Assert.Equal("Done.", c.With("olly").Last().Text);
        Assert.True(second.Contains("\"tool_call_id\"") && second.Contains("t1") && second.Contains("{\\\"a\\\":1}"), second);
    }

    [Test]
    public static void ProblemsAreExplainedAndLeftOutOfTheConversation()
    {
        PetChat.Load(Book);
        var c = new PetChat(); int status = 401; string body = null;
        c.Transport = (url, key, b, line, stop) => { body = b; if (status == 0) throw new System.Net.Http.HttpRequestException("no"); if (status == 200) line(Words("Hi!")); return Task.FromResult(status); };
        c.Ask("olly", "one", "k").Wait(); Assert.Equal("KEY", c.With("olly").Last().Text);
        status = 402; c.Ask("olly", "two", "k").Wait(); Assert.Equal("MONEY", c.With("olly").Last().Text);
        status = 0; c.Ask("olly", "three", "k").Wait(); Assert.Equal("OFFLINE", c.With("olly").Last().Text);
        status = 200; c.Ask("olly", "four", "k").Wait();
        Assert.Equal("four|Hi!", string.Join("|", c.With("olly").Select(l => l.Text)));
        Assert.True(!body.Contains("three"));
        // Stop: what came so far stays.
        c.Transport = (url, key, b, line, stop) => { line(Words("Half an ")); c.Stop(); stop.ThrowIfCancellationRequested(); return Task.FromResult(200); };
        c.Ask("olly", "five", "k").Wait();
        Assert.True(c.With("olly").Last().Text == "Half an" && !c.With("olly").Last().Failed && c.Who == null);
    }

    [Test]
    public static void KeysAreTidiedUpAndNonsenseIsRefused()
    {
        Assert.Equal("sk-0123456789abcdef0123", PetChat.CleanKey("  \"Bearer sk-0123456789abcdef0123\" \r\n".Replace("\"", "")));
        Assert.Equal("sk-0123456789abcdef0123", PetChat.CleanKey("\"sk-0123456789abcdef0123\","));
        Assert.True(PetChat.CleanKey("hello") == null && PetChat.CleanKey("sk-short") == null && PetChat.CleanKey(null) == null && PetChat.CleanKey("sk-0123456789 abcdef0123") == null);
        Assert.True(Roster.All.All(p => PetChat.Prompt(p.Id, DateTime.Now).Contains(p.Name)));
    }
}
}
