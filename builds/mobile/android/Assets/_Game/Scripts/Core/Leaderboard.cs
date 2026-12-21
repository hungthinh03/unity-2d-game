using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NordicPlatformer.Progression;
using UnityEngine;

namespace NordicPlatformer.Core
{
    public static class Leaderboard
    {
        public const string Feed = "bang-xep-hang";
        public const string DashboardFeed = "woody-thong-ke-xep-hang";
        public const int PlayerLimit = 20;
        public const int NameLimit = 12;
        private const string NameKey = "Woody.Ranking.Name";
        private const string PlayerIdKey = "Woody.Ranking.PlayerId";
        private const string RenameAfterKey = "Woody.Ranking.RenameAfterUtc";
        public static DateTimeOffset RenameAfter =>
            DateTimeOffset.TryParseExact(PlayerPrefs.GetString(RenameAfterKey), "O", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var deadline) ? deadline : DateTimeOffset.MinValue;
        private const string QueueKey = "Woody.Ranking.Pending.v1";
        public static string PlayerName => CleanName(PlayerPrefs.GetString(NameKey));

        [Serializable] public sealed class Score
        {
            public string ten, playerId;
            public int man, diem, thoigianMs;
        }

        [Serializable] private sealed class Outbox { public List<Score> runs = new List<Score>(); }
        [Serializable] private sealed class FeedValue { public string value; }

        public static string CleanName(string input, bool keepTrailingSpace = false)
        {
            if (string.IsNullOrEmpty(input)) return "";
            var result = new StringBuilder(NameLimit);
            string normalized;
            try { normalized = input.Normalize(NormalizationForm.FormC); }
            catch (ArgumentException) { return ""; }
            foreach (char c in normalized)
            {
                if (result.Length == NameLimit) break;
                if (c == ' ')
                {
                    if (result.Length > 0 && result[result.Length - 1] != ' ') result.Append(c);
                    continue;
                }
                if (c >= '0' && c <= '9' || c == 'Đ' || c == 'đ' ||
                    (char.IsLetter(c) && IsLatinLetter(c))) result.Append(c);
            }
            return keepTrailingSpace ? result.ToString() : result.ToString().TrimEnd();
        }

        private static bool IsLatinLetter(char c)
        {
            char baseLetter = c.ToString().Normalize(NormalizationForm.FormD)[0];
            return baseLetter >= 'A' && baseLetter <= 'Z' || baseLetter >= 'a' && baseLetter <= 'z';
        }

        public static bool SaveName(string input)
        {
            string name = CleanName(input);
            if (name.Length == 0) return false;
            string previous = PlayerName;
            if (name == previous) return true;
            var now = DateTimeOffset.UtcNow;
            if (previous.Length > 0 && now < RenameAfter) return false;
            var queue = ReadQueue();
            foreach (var run in queue.runs)
                if (string.IsNullOrEmpty(run.ten)) run.ten = name;
            string id = PlayerPrefs.GetString(PlayerIdKey);
            if (previous.Length > 0)
            {
                PlayerPrefs.SetString(RenameAfterKey, now.AddDays(30).ToString("O", CultureInfo.InvariantCulture));
                if (id.Length > 0) queue.runs.Add(new Score { ten = name, playerId = id });
            }
            PlayerPrefs.SetString(NameKey, name);
            WriteQueue(queue);
            AdafruitIOManager.Instance?.FlushScores();
            return true;
        }

        public static void Record(StageRunResult result)
        {
            if (!StageCatalog.IsValid(result.Stage) || result.ElapsedMs <= 0 || result.RegularCoins < 0) return;
            var queue = ReadQueue();
            string id = PlayerPrefs.GetString(PlayerIdKey);
            if (id.Length == 0)
            {
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(PlayerIdKey, id);
            }
            queue.runs.Add(new Score { ten = PlayerName, playerId = id, man = result.Stage, diem = result.RegularCoins, thoigianMs = result.ElapsedMs });
            WriteQueue(queue);
            AdafruitIOManager.Instance?.FlushScores();
        }

        private static Outbox ReadQueue() => PlayerPrefs.HasKey(QueueKey)
            ? JsonUtility.FromJson<Outbox>(PlayerPrefs.GetString(QueueKey)) : new Outbox();
        private static void WriteQueue(Outbox queue)
        {
            if (queue.runs.Count == 0) PlayerPrefs.DeleteKey(QueueKey);
            else PlayerPrefs.SetString(QueueKey, JsonUtility.ToJson(queue));
            PlayerPrefs.Save();
        }
        private static string Payload(Score run)
        {
            string json = run.man == 0
                ? new JObject { ["type"] = "rename", ["playerId"] = run.playerId, ["ten"] = run.ten }.ToString(Formatting.None)
                : JsonUtility.ToJson(run);
            return JsonUtility.ToJson(new FeedValue { value = json });
        }
        internal static string NextSubmission()
        {
            var runs = ReadQueue().runs;
            return runs.Count == 0 || string.IsNullOrEmpty(runs[0].ten) ? null : Payload(runs[0]);
        }
        internal static void ConfirmSubmission(string payload)
        {
            var queue = ReadQueue();
            if (queue.runs.Count == 0 || Payload(queue.runs[0]) != payload) return;
            queue.runs.RemoveAt(0);
            WriteQueue(queue);
        }

        // The outer array is the REST history. Each point's value is a separate JSON document.
        public static List<Score> TopTen(string history) => Top(history, 10);
        public static List<Score> PlayerRanking(string history) => Top(history, PlayerLimit);

        private static List<Score> Top(string history, int limit)
        {
            var rows = Rank(history, true, null);
            if (rows.Count > limit) rows.RemoveRange(limit, rows.Count - limit);
            return rows;
        }

        public static string DashboardReport(string history)
        {
            var stats = new Dictionary<string, (int count, string latest)>(StringComparer.OrdinalIgnoreCase);
            var rows = Rank(history, false, stats);
            if (rows.Count == 0) return "Chưa có thành tích.";
            int runs = 0;
            foreach (var entry in stats.Values) runs += entry.count;
            var text = new StringBuilder();
            text.AppendLine($"{rows.Count} người chơi · {runs} lượt hoàn thành");
            text.AppendLine("Hạng | Tên | Màn đạt điểm cao nhất | Điểm | Thời gian | Số lượt | Lần chơi gần nhất (UTC+7)");
            for (int i = 0; i < rows.Count; i++)
            {
                var score = rows[i];
                var stat = stats[score.ten];
                int ms = score.thoigianMs;
                text.AppendLine($"{i + 1}. {score.ten} | {StageCatalog.Get(score.man).Name} | {score.diem} | {ms / 60000}:{ms / 1000 % 60:00}.{ms % 1000:000} | {stat.count} | {stat.latest}");
            }
            return text.ToString().TrimEnd().Replace("\r\n", "\n");
        }

        private static List<Score> Rank(string history, bool includeLocalName,
            Dictionary<string, (int count, string latest)> stats)
        {
            var best = new Dictionary<string, Score>(StringComparer.OrdinalIgnoreCase);
            var names = new Dictionary<Guid, string>();
            if (includeLocalName && Guid.TryParseExact(PlayerPrefs.GetString(PlayerIdKey), "N", out var localId) && PlayerName.Length > 0)
                names[localId] = PlayerName;
            foreach (var point in JArray.Parse(history))
            {
                if (!(point is JObject record) || record["value"]?.Type != JTokenType.String) continue;
                JObject raw;
                try { raw = JObject.Parse((string)record["value"]); }
                catch (JsonException) { continue; }
                if (raw["ten"]?.Type != JTokenType.String) continue;
                string original = ((string)raw["ten"]).Trim();
                string name = CleanName(original);
                if (name.Length == 0 || !string.Equals(name, original, StringComparison.InvariantCulture)) continue;
                bool identified = Guid.TryParseExact(raw["playerId"]?.ToString(), "N", out var id);
                // History is newest first. A rename changes only runs belonging to this installation.
                if (raw["type"]?.ToString() == "rename")
                {
                    if (identified) names.TryAdd(id, name);
                    continue;
                }
                if (!ReadInt(raw["man"], out int stage) || !StageCatalog.IsValid(stage) ||
                    !ReadInt(raw["diem"], out int score) || score < 0 ||
                    !ReadInt(raw["thoigianMs"], out int time) || time <= 0) continue;
                if (identified)
                {
                    names.TryAdd(id, name);
                    name = names[id];
                }
                var row = new Score { ten = name, man = stage, diem = score, thoigianMs = time };
                if (stats != null)
                {
                    if (stats.TryGetValue(name, out var stat)) stats[name] = (stat.count + 1, stat.latest);
                    else
                    {
                        var epoch = record["created_epoch"];
                        long seconds = epoch?.Type == JTokenType.Integer && long.TryParse(epoch.ToString(), out var n) ? n : 0;
                        string latest = seconds > 0 && seconds < 253402275600L
                            ? DateTimeOffset.FromUnixTimeSeconds(seconds).ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture) : "—";
                        stats[name] = (1, latest);
                    }
                }
                if (!best.TryGetValue(name, out var previous) || Compare(row, previous) < 0) best[name] = row;
            }
            var rows = new List<Score>(best.Values);
            rows.Sort(Compare);
            return rows;
        }

        private static bool ReadInt(JToken token, out int number)
        {
            number = 0;
            return token?.Type == JTokenType.Integer &&
                int.TryParse(token.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
        }
        private static int Compare(Score a, Score b)
        {
            int byScore = b.diem.CompareTo(a.diem);
            if (byScore != 0) return byScore;
            int byTime = a.thoigianMs.CompareTo(b.thoigianMs);
            return byTime != 0 ? byTime : StringComparer.OrdinalIgnoreCase.Compare(a.ten, b.ten);
        }
    }
}
