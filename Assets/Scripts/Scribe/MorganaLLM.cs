// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 22 Dec (Tala: "can't we do the LLM now"): Morgana's AI mode. The player types to Morgana; a language model
//   (Google Gemini, cloud) reads her memory + the message and PROPOSES her reply, the player's intent and a boon.
//   The game's code DECIDES (ScribeBrain.ApplyModel): the reply is checked (length, no code or links, no "as an AI"),
//   the intent must be one of four, the boon must be on the fixed list and is still limited to one per run.
//   Fallback: no key file, no internet, a timeout (15 s) or a bad answer -> null, and Morgana says a written line.
//   The call runs async (a coroutine), so the game never freezes; ScribeDialogue shows "Morgana is writing...".
//   Key: the first line of morgana_key.txt next to the .exe (in the editor: the project folder). Never in the code
//   or the repository (.gitignore). An optional second line names another Gemini model.
//   thinkingLevel minimal: almost no hidden "thinking" (faster, and it cannot use up the reply's tokens).
//   (22 Dec: Gemini 3.x models refuse the old thinkingBudget setting.)
//   Every call's response time is written to the Console and to morgana_timing.txt (persistentDataPath) for the report.
//   22 Dec: a failed request also logs Google's error message (ErrorText), never the key.
//   22 Dec: model changed to gemini-3.5-flash-lite (Google: gemini-2.5-flash is no longer available to new users).

using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

namespace HollowTower.Scribe
{
    public static class MorganaLLM
    {
        public const string DefaultModel = "gemini-3.5-flash-lite"; // 22 Dec: 2.5-flash is closed to new keys
        public const int TimeoutSeconds = 15; // 22 Dec: was 8 (Gemini 3.5 replies took about 7 s)
        public const int MaxReplyChars = 240;
        public static readonly string[] Intents = { "friendly", "rude", "help", "other" };
        public static readonly string[] Boons = { "none", "vitality", "less_damage" };

        /// <summary>What the model proposed, after our checks.</summary>
        public class Reply
        {
            public string reply;
            public string intent;
            public string boon;
            public long ms;
        }

        public static string KeyPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "morgana_key.txt"));

        /// <summary>True when a key file with a key exists (no key = Morgana only uses her written lines).</summary>
        public static bool HasKey => !string.IsNullOrEmpty(ReadKey(out _));

        private static string ReadKey(out string model)
        {
            model = DefaultModel;
            try
            {
                if (!File.Exists(KeyPath)) return null;
                var lines = File.ReadAllLines(KeyPath);
                if (lines.Length > 1 && !string.IsNullOrWhiteSpace(lines[1])) model = lines[1].Trim();
                return lines.Length > 0 ? lines[0].Trim() : null;
            }
            catch { return null; }
        }

        public static long LastMs { get; private set; }
        public static int Calls { get; private set; }
        public static int Fallbacks { get; private set; }

        /// <summary>Asks the model. onDone gets a checked Reply, or null (use a written line).</summary>
        public static void Ask(string playerText, string memory, Action<Reply> onDone)
        {
            string key = ReadKey(out string model);
            if (string.IsNullOrEmpty(key)) { Log(0, "no key file"); onDone?.Invoke(null); return; }
            Runner.Instance.StartCoroutine(Call(key, model, playerText, memory, onDone));
        }

        private const string SystemPrompt =
            "You are Morgana, an old, sarcastic scribe imprisoned in the Hollow Tower, a gothic prison for people who used forbidden magic. " +
            "You talk to a young witch who keeps dying while she climbs the tower, and you remember her runs. " +
            "Answer in character in one or two short sentences (at most 30 words), dark and dry, in English. " +
            "Use only the facts you are given; never invent numbers. Never say you are an AI or a model. " +
            "Also decide the witch's intent: friendly (kind words, thanks), rude (insults), help (asks for advice or help), or other. " +
            "Suggest a boon: less_damage if she asks for help against what keeps killing her, vitality if she sounds desperate, otherwise none. " +
            "Answer ONLY with JSON: {\"reply\":\"...\",\"intent\":\"friendly|rude|help|other\",\"boon\":\"none|vitality|less_damage\"}";

        private static IEnumerator Call(string key, string model, string playerText, string memory, Action<Reply> onDone)
        {
            if (playerText.Length > 200) playerText = playerText.Substring(0, 200);
            string user = "What you remember:\n" + memory + "\n\nThe witch says: \"" + playerText + "\"";
            string body =
                "{\"systemInstruction\":{\"parts\":[{\"text\":" + Json(SystemPrompt) + "}]}," +
                "\"contents\":[{\"role\":\"user\",\"parts\":[{\"text\":" + Json(user) + "}]}]," +
                "\"generationConfig\":{\"temperature\":0.8,\"maxOutputTokens\":300,\"responseMimeType\":\"application/json\",\"thinkingConfig\":{\"thinkingLevel\":\"minimal\"}}}";

            string url = "https://generativelanguage.googleapis.com/v1beta/models/" + UnityWebRequest.EscapeURL(model) + ":generateContent";
            var watch = Stopwatch.StartNew();
            using (var req = new UnityWebRequest(url, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("x-goog-api-key", key);
                req.timeout = TimeoutSeconds;
                yield return req.SendWebRequest();
                watch.Stop();
                LastMs = watch.ElapsedMilliseconds;
                Calls++;

                if (req.result != UnityWebRequest.Result.Success)
                {
                    Log(LastMs, "request failed: " + req.responseCode + " " + req.error + " " + ErrorText(req.downloadHandler.text));
                    onDone?.Invoke(null);
                    yield break;
                }
                var reply = Check(req.downloadHandler.text, out string why);
                if (reply == null) { Log(LastMs, "bad answer: " + why); onDone?.Invoke(null); yield break; }
                reply.ms = LastMs;
                Log(LastMs, "ok, intent " + reply.intent + ", boon " + reply.boon);
                onDone?.Invoke(reply);
            }
        }

        // 22 Dec: Google's own error message (e.g. "API key not valid"), so a failed call says why. It never holds the key.
        private static string ErrorText(string body)
        {
            if (string.IsNullOrEmpty(body)) return "";
            int i = body.IndexOf("\"message\"");
            if (i < 0) return "";
            int a = body.IndexOf('"', body.IndexOf(':', i) + 1);
            int b = a < 0 ? -1 : body.IndexOf('"', a + 1);
            return (a < 0 || b < 0) ? "" : "(" + body.Substring(a + 1, Mathf.Min(b - a - 1, 160)) + ")";
        }

        // ---------- the code decides: checks on what the model proposed ----------

        [Serializable] private class GPart { public string text; }
        [Serializable] private class GContent { public GPart[] parts; }
        [Serializable] private class GCandidate { public GContent content; }
        [Serializable] private class GResponse { public GCandidate[] candidates; }
        [Serializable] private class Proposal { public string reply; public string intent; public string boon; }

        private static Reply Check(string raw, out string why)
        {
            why = "";
            GResponse resp;
            try { resp = JsonUtility.FromJson<GResponse>(raw); } catch { why = "not JSON"; return null; }
            string text = resp?.candidates != null && resp.candidates.Length > 0 && resp.candidates[0].content?.parts != null
                          && resp.candidates[0].content.parts.Length > 0 ? resp.candidates[0].content.parts[0].text : null;
            if (string.IsNullOrEmpty(text)) { why = "empty"; return null; }
            text = text.Trim();
            if (text.StartsWith("```")) text = text.Trim('`').Replace("json", "").Trim();

            Proposal p;
            try { p = JsonUtility.FromJson<Proposal>(text); } catch { why = "answer not JSON"; return null; }
            if (p == null || string.IsNullOrWhiteSpace(p.reply)) { why = "no reply"; return null; }

            string line = p.reply.Replace("\n", " ").Replace("\r", " ").Trim().Trim('"').Trim();
            if (line.Length < 2 || line.Length > MaxReplyChars) { why = "length " + line.Length; return null; }
            string low = line.ToLowerInvariant();
            if (line.Contains("{") || line.Contains("}") || line.Contains("<") || low.Contains("http")
                || low.Contains("as an ai") || low.Contains("language model") || low.Contains("i'm an ai") || low.Contains("i am an ai"))
            { why = "forbidden content"; return null; }

            string intent = (p.intent ?? "").Trim().ToLowerInvariant();
            if (Array.IndexOf(Intents, intent) < 0) intent = "other";
            string boon = (p.boon ?? "").Trim().ToLowerInvariant();
            if (Array.IndexOf(Boons, boon) < 0) boon = "none";
            return new Reply { reply = line, intent = intent, boon = boon };
        }

        // ---------- helpers ----------

        private static string Json(string s)
        {
            var sb = new StringBuilder("\"");
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }

        private static void Log(long ms, string what)
        {
            if (what != "ok" && !what.StartsWith("ok")) Fallbacks++;
            string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}\t{ms} ms\t{what}";
            Debug.Log("[Morgana AI] " + line);
            try { File.AppendAllText(Path.Combine(Application.persistentDataPath, "morgana_timing.txt"), line + "\n"); } catch { }
        }

        /// <summary>Hidden object that runs the web calls (survives scene loads).</summary>
        private class Runner : MonoBehaviour
        {
            private static Runner instance;
            public static Runner Instance
            {
                get
                {
                    if (instance == null)
                    {
                        var go = new GameObject("MorganaLLM");
                        go.hideFlags = HideFlags.HideInHierarchy;
                        DontDestroyOnLoad(go);
                        instance = go.AddComponent<Runner>();
                    }
                    return instance;
                }
            }
        }
    }
}
