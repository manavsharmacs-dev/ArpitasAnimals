using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using OllyCore;

namespace ArpitaCore
{
    /// <summary>One line of a chat.</summary>
    public sealed class ChatLine
    {
        public bool Hers;
        public string Text = "";
        /// <summary>It didn't work (no internet, wrong key...): shown, but not part of the conversation.</summary>
        public bool Failed;
    }

    /// <summary>
    /// Talking to the characters. She can ask anything; the answers come from DeepSeek, with a key she types in herself.
    /// How everyone talks is in Art/chat.json, shared with mac/Sources/Chat.swift. Answers arrive a few words at a time.
    /// Conversations are kept only while the app is running.
    /// </summary>
    public sealed class PetChat
    {
        public const int MaxHistory = 24, MaxRounds = 5;

        // ---------- Art/chat.json ----------

        private static Dictionary<string, object> book = new Dictionary<string, object>();
        public static void Load(string json) { book = Json.Obj(Json.TryParse(json ?? "")) ?? new Dictionary<string, object>(); }
        private static string About(string id, string key) => Json.Str(Json.Path(book, "characters", id, key)) ?? Json.Str(Json.Path(book, "anyone", key)) ?? "";
        public static string Hello(string id) => About(id, "hello");
        public static string[] Starters(string id) =>
            (Json.Arr(Json.Path(book, "characters", id, "ask")) ?? Json.Arr(Json.Path(book, "anyone", "ask")) ?? new List<object>()).OfType<string>().ToArray();
        private static string Problem(string key) => Json.Str(Json.Path(book, "errors", key)) ?? "Something went wrong.";
        private static string Base => Json.Str(Json.Get(book, "url")) ?? "https://api.deepseek.com";
        private static string Model => Json.Str(Json.Get(book, "model")) ?? "deepseek-flash";

        public static string Prompt(string id, DateTime now)
        {
            PetInfo p = Roster.Find(id);
            string all = string.Join("\n\n", (Json.Arr(Json.Get(book, "prompt")) ?? new List<object>()).OfType<string>());
            return all.Replace("{name}", p?.Name ?? id).Replace("{species}", p?.Species ?? "friend").Replace("{voice}", About(id, "voice"))
                + "\n\nRight now it is " + now.ToString("dddd, MMMM d, yyyy 'at' h:mm tt", CultureInfo.InvariantCulture) + " where Arpita is.";
        }

        // ---------- The conversations ----------

        private readonly Dictionary<string, List<ChatLine>> chats = new Dictionary<string, List<ChatLine>>();
        public List<ChatLine> With(string id)
        {
            if (!chats.TryGetValue(id, out var c)) chats[id] = c = new List<ChatLine>();
            return c;
        }
        public void Clear(string id) { if (Who != id) With(id).Clear(); }

        /// <summary>Who's busy answering, or null.</summary>
        public string Who { get; private set; }
        /// <summary>What they're doing while they think ("Checking the weather…"), or null.</summary>
        public string Doing { get; private set; }
        public event Action Changed;
        private CancellationTokenSource stop;
        public void Stop() { stop?.Cancel(); }

        /// <summary>Posts to DeepSeek: (url, key, body, each line as it arrives, stop) → the HTTP status. Tests replace it.</summary>
        public Func<string, string, string, Action<string>, CancellationToken, Task<int>> Transport = Post;

        /// <summary>The messages to send: who they are, then what was said.</summary>
        public static List<object> Messages(string id, IEnumerable<ChatLine> chat, DateTime now)
        {
            var said = chat.Where(l => !l.Failed && l.Text.Length > 0).ToList();
            if (said.Count > MaxHistory) said = said.Skip(said.Count - MaxHistory).ToList();
            while (said.Count > 0 && !said[0].Hers) said.RemoveAt(0);
            var m = new List<object> { Say("system", Prompt(id, now)) };
            foreach (ChatLine l in said) m.Add(Say(l.Hers ? "user" : "assistant", l.Text));
            return m;
        }
        private static Dictionary<string, object> Say(string role, string text) => new Dictionary<string, object> { ["role"] = role, ["content"] = text };

        public static string Body(List<object> messages) => Json.Serialize(new Dictionary<string, object>
        {
            ["model"] = Model, ["messages"] = messages, ["stream"] = true, ["max_tokens"] = 1600, ["temperature"] = 0.7,
            // Straight to the answer; DeepSeek thinks out loud first unless told otherwise.
            ["thinking"] = new Dictionary<string, object> { ["type"] = "disabled" },
            ["tools"] = Toolbox.Schema(), ["tool_choice"] = "auto",
        });

        /// <summary>Ask them something. Changed is raised as the answer arrives.</summary>
        public async Task Ask(string id, string text, string key)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0 || Who != null) return;
            List<ChatLine> chat = With(id);
            // A question that failed goes away with its apology when she tries again.
            while (chat.Count > 0 && chat[chat.Count - 1].Failed) chat.RemoveAt(chat.Count - 1);
            var hers = new ChatLine { Hers = true, Text = text };
            chat.Add(hers);
            var answer = new ChatLine();
            Who = id; Doing = null;
            stop = new CancellationTokenSource();
            CancellationToken token = stop.Token;
            Changed?.Invoke();
            string problem = null;
            try { problem = await Run(id, chat, answer, key, token); }
            catch (OperationCanceledException) { problem = token.IsCancellationRequested ? null : Problem("offline"); }
            catch (Exception e) when (e is HttpRequestException || e is IOException) { problem = Problem("offline"); }
            catch (Exception) { problem = Problem("other"); }
            answer.Text = answer.Text.Trim();
            if (problem != null)
            {
                if (answer.Text.Length == 0) hers.Failed = true;      // nothing was answered: leave it out of the conversation
                chat.Add(new ChatLine { Text = problem, Failed = true });
            }
            else if (answer.Text.Length == 0) hers.Failed = true;     // she pressed stop before it began
            Who = null; Doing = null;
            stop.Dispose(); stop = null;
            Changed?.Invoke();
        }

        private async Task<string> Run(string id, List<ChatLine> chat, ChatLine answer, string key, CancellationToken token)
        {
            List<object> messages = Messages(id, chat, DateTime.Now);
            for (int round = 0; round < MaxRounds; round++)
            {
                var reader = new ChatStream();
                int before = answer.Text.Length;
                int status = await Transport(Base + "/chat/completions", key, Body(messages), line =>
                {
                    string more = reader.Feed(line);
                    if (string.IsNullOrEmpty(more)) return;
                    if (answer.Text.Length == 0) { more = more.TrimStart(); if (more.Length == 0) return; chat.Add(answer); }
                    Doing = null;
                    answer.Text += more;
                    Changed?.Invoke();
                }, token);
                token.ThrowIfCancellationRequested();
                if (status != 200 || reader.Error) return Problem(status == 401 ? "key" : status == 402 ? "money" : status == 429 || status == 503 ? "busy" : "other");
                List<ChatStream.Call> calls = reader.Calls;
                if (calls.Count == 0) return answer.Text.Length == 0 ? Problem("other") : null;

                // They want to look something up first.
                messages.Add(new Dictionary<string, object>
                {
                    ["role"] = "assistant", ["content"] = reader.Text,
                    ["tool_calls"] = calls.Select(c => (object)new Dictionary<string, object> { ["id"] = c.Id, ["type"] = "function", ["function"] = new Dictionary<string, object> { ["name"] = c.Name, ["arguments"] = c.Args } }).ToList(),
                });
                if (answer.Text.Length > before) answer.Text += "\n\n";
                foreach (ChatStream.Call c in calls)
                {
                    ITool tool = Toolbox.Find(c.Name);
                    string found;
                    Doing = tool?.StatusText; Changed?.Invoke();
                    try { found = tool == null ? "There is no tool called " + c.Name + "." : await tool.RunAsync(Json.Obj(Json.TryParse(c.Args)) ?? new Dictionary<string, object>()); }
                    catch (Exception) { found = "That lookup failed."; }
                    token.ThrowIfCancellationRequested();
                    messages.Add(new Dictionary<string, object> { ["role"] = "tool", ["tool_call_id"] = c.Id, ["content"] = found ?? "Nothing found." });
                }
            }
            return Problem("lost");
        }

        // ---------- The key ----------

        /// <summary>What she pasted, without the quotes, spaces or "Bearer" that came along. Null if it can't be a key.</summary>
        public static string CleanKey(string pasted)
        {
            string k = (pasted ?? "").Trim().Trim('"', '\'', '`', ',', ';').Trim();
            if (k.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) k = k.Substring(7).Trim();
            return k.StartsWith("sk-") && k.Length >= 20 && k.Length <= 200 && k.All(c => c > 32 && c < 127) ? k : null;
        }

        /// <summary>Asks DeepSeek whether the key works. Null when it does, or what to tell her. Costs nothing.</summary>
        public static async Task<string> CheckKey(string key)
        {
            try
            {
                using (var req = new HttpRequestMessage(HttpMethod.Get, Base + "/user/balance"))
                {
                    req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
                    using (HttpResponseMessage r = await Client.SendAsync(req))
                    {
                        if ((int)r.StatusCode == 401) return "DeepSeek says that key isn't right. Was all of it copied?";
                        if (!r.IsSuccessStatusCode) return null;      // can't tell: let her try it
                        return Json.Get(Json.Obj(Json.TryParse(await r.Content.ReadAsStringAsync())), "is_available") is bool ok && !ok ? "The key works, but the DeepSeek account has no credit yet." : null;
                    }
                }
            }
            catch (Exception) { return "I couldn't reach DeepSeek to check it. Are you online?"; }
        }

        private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };

        private static async Task<int> Post(string url, string key, string body, Action<string> line, CancellationToken token)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            {
                req.Headers.TryAddWithoutValidation("Authorization", "Bearer " + key);
                req.Content = new StringContent(body, Encoding.UTF8, "application/json");
                using (HttpResponseMessage r = await Client.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, token))
                {
                    if (!r.IsSuccessStatusCode) return (int)r.StatusCode;
                    using (Stream s = await r.Content.ReadAsStreamAsync())
                    using (token.Register(() => s.Dispose()))         // Stop, even in the middle of a wait
                    using (var read = new StreamReader(s, Encoding.UTF8))
                    {
                        try { string l; while ((l = await read.ReadLineAsync()) != null) line(l); }
                        catch (Exception) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
                    }
                    return 200;
                }
            }
        }
    }

    /// <summary>Puts a streamed answer back together: lines of "data: {json}" with a few words, or a piece of a tool call, in each.</summary>
    public sealed class ChatStream
    {
        public sealed class Call { public string Id = "", Name = "", Args = ""; }
        private readonly StringBuilder text = new StringBuilder();
        private readonly SortedDictionary<int, Call> calls = new SortedDictionary<int, Call>();
        public string Text => text.ToString();
        public List<Call> Calls => calls.Values.Where(c => c.Name.Length > 0).ToList();
        public bool Error { get; private set; }

        /// <summary>The new words in this line, or null.</summary>
        public string Feed(string line)
        {
            if (line == null || !line.StartsWith("data:")) return null;
            line = line.Substring(5).Trim();
            if (line.Length == 0 || line == "[DONE]") return null;
            var d = Json.Obj(Json.TryParse(line));
            if (d == null) return null;
            if (Json.Get(d, "error") != null) { Error = true; return null; }
            object delta = Json.Path(d, "choices", 0, "delta");
            foreach (object o in Json.Arr(Json.Path(delta, "tool_calls")) ?? new List<object>())
            {
                int i = (int)(Json.Num(Json.Path(o, "index")) ?? 0);
                if (!calls.TryGetValue(i, out Call c)) calls[i] = c = new Call();
                if (Json.Str(Json.Path(o, "id")) is string id && id.Length > 0) c.Id = id;
                c.Name += Json.Str(Json.Path(o, "function", "name")) ?? "";
                c.Args += Json.Str(Json.Path(o, "function", "arguments")) ?? "";
            }
            string more = Json.Str(Json.Path(delta, "content"));
            if (more != null) text.Append(more);
            return more;
        }
    }
}
