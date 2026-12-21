using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;

namespace NordicPlatformer.Core
{
    [Serializable]
    public sealed class WoodyMail
    {
        public string id, loai, tieude, noidung;
        public int phanthuong;
        public string Category => loai switch
        {
            "goiy" => "Gợi ý", "thuong" => "Quà tặng", "caudo" => "Câu đố", _ => "Thông báo"
        };

        internal bool IsValid() => !string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(tieude)
            && !string.IsNullOrWhiteSpace(noidung) && phanthuong >= 0
            && (loai == "goiy" || loai == "thongbao" || loai == "thuong" || loai == "caudo");

        // Avoid repeating the title when Adafruit body-only input uses line 1 as the title (or repeats it).
        public string DisplayBody
        {
            get
            {
                if (string.IsNullOrWhiteSpace(noidung)) return "";
                string trimmedBody = noidung.Trim();
                if (string.IsNullOrWhiteSpace(tieude)) return trimmedBody;
                string trimmedTitle = tieude.Trim();
                if (string.Equals(trimmedBody, trimmedTitle, StringComparison.OrdinalIgnoreCase))
                    return "";

                int lineEnd = trimmedBody.IndexOfAny(new[] { '\r', '\n' });
                if (lineEnd < 0) return trimmedBody;

                string firstLine = trimmedBody.Substring(0, lineEnd).Trim();
                if (!string.Equals(firstLine, trimmedTitle, StringComparison.OrdinalIgnoreCase))
                    return trimmedBody;

                return trimmedBody.Substring(lineEnd).TrimStart('\r', '\n').Trim();
            }
        }
    }

    [RequireComponent(typeof(AdafruitIOManager)), DisallowMultipleComponent]
    public sealed class MailboxManager : MonoBehaviour
    {
        public const string Feed = "hom-thu";
        private const int MailLimit = 20;
        private const int DraftPageSize = 100;
        private const int MaxDeletedIds = 250;
        private const string TitleFeed = "tieu-de-thu";
        private const int DefaultGiftCoins = 50;
        [Serializable] private sealed class Archive { public List<WoodyMail> letters = new List<WoodyMail>(); }
        [Serializable] private sealed class DeletedArchive { public List<string> ids = new List<string>(); }
        [Serializable] private sealed class Rewards
        {
            public List<string> claimed = new List<string>();
            public int pendingCoins;
        }
        [Serializable] private sealed class DataPoint
        {
            public string id = "", value = "";
            public long created_epoch = 0;
            public string MailId => "aio-" + id;

            public bool IsAfter(DataPoint other) => created_epoch != other.created_epoch
                ? created_epoch > other.created_epoch : string.CompareOrdinal(id, other.id) > 0;
        }
        [Serializable] private sealed class History { public DataPoint[] rows; }
        private sealed class DraftPage
        {
            public DataPoint[] rows;
            public bool failed;
        }
        private readonly Archive archive = new Archive();
        private readonly Dictionary<string, WoodyMail> byId = new Dictionary<string, WoodyMail>(StringComparer.Ordinal);
        private readonly HashSet<string> deletedIds = new HashSet<string>(StringComparer.Ordinal);
        private AdafruitIOManager transport;
        private string prefix;
        private Rewards rewards;
        private DeletedArchive deleted;
        private bool loading, refreshAgain, initialized, fetchFailed;
        private int liveArrivals;
        public IReadOnlyList<WoodyMail> Letters => archive.letters;
        public int Unread { get; private set; }
        public int DeletableReadCount
        {
            get
            {
                int count = 0;
                foreach (var letter in archive.letters)
                    if (IsRead(letter.id) && (letter.phanthuong <= 0 || IsClaimed(letter.id))) count++;
                return count;
            }
        }
        public event Action Changed;

        private void Start() => Initialize();

        internal void Initialize()
        {
            if (initialized) return;
            transport = GetComponent<AdafruitIOManager>();
            if (transport != AdafruitIOManager.Instance) return;
            initialized = true;
            LoadStorage("Woody.Mail.v1/" + Uri.EscapeDataString(transport.Username.ToLowerInvariant()) + "/");
            transport.Subscribe(Feed, Receive);
            transport.FeedSubscribed += OnSubscribed;
            RefreshHistory();
            Changed?.Invoke();
        }

#if UNITY_EDITOR
        public void InitializeForTest(string storagePrefix)
        {
            if (initialized) return;
            initialized = true;
            LoadStorage(storagePrefix);
            Changed?.Invoke();
        }
#endif

        private void LoadStorage(string storagePrefix)
        {
            prefix = storagePrefix;
            rewards = Parse<Rewards>(PlayerPrefs.GetString(prefix + "rewards", "")) ?? new Rewards();
            deleted = Parse<DeletedArchive>(PlayerPrefs.GetString(prefix + "deleted", "")) ?? new DeletedArchive();
            deletedIds.Clear();
            if (deleted.ids != null)
            {
                foreach (var id in deleted.ids)
                    if (!string.IsNullOrEmpty(id)) deletedIds.Add(id);
            }
            else deleted.ids = new List<string>();
            var saved = Parse<Archive>(PlayerPrefs.GetString(prefix + "letters", ""));
            if (saved?.letters != null)
                foreach (var letter in saved.letters) Insert(letter, archive.letters.Count);
        }

        private void OnDestroy()
        {
            if (!initialized || transport == null) return;
            transport.FeedSubscribed -= OnSubscribed;
            transport.Unsubscribe(Feed, Receive);
        }

        // A second snapshot after SUBACK covers the gap between startup GET and the live subscription.
        private void OnSubscribed(string feed) { if (feed == Feed) RefreshHistory(); }

        public void RefreshHistory()
        {
            if (!initialized) return;
            if (loading) { refreshAgain = true; return; }
            StartCoroutine(FetchHistory());
        }

        private IEnumerator FetchHistory()
        {
            loading = true;
            int retries = 0;
            do
            {
                refreshAgain = false;
                fetchFailed = false;
                // Allow the MQTT notification and its REST data point to reach IO's history.
                yield return new WaitForSecondsRealtime(0.5f);
                int startCount = liveArrivals;
                // The extra body marks where the oldest visible letter's title window starts.
                using (var request = transport.GetMailHistory(MailLimit + 1))
                {
                    if (request == null) break;
                    yield return request.SendWebRequest();
                    var rows = ReadHistory(request);
                    if (rows != null) yield return MergeHistory(rows, startCount);
                }
                if (fetchFailed && retries++ < 2)
                {
                    yield return new WaitForSecondsRealtime(30);
                    refreshAgain = true;
                }
            } while (refreshAgain);
            loading = false;
        }

        private static T Parse<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { return null; }
        }

        private DataPoint[] ReadHistory(UnityWebRequest request)
        {
            if (request.result == UnityWebRequest.Result.Success)
            {
                var history = Parse<History>("{\"rows\":" + request.downloadHandler.text + "}");
                if (history?.rows != null) return history.rows;
            }
            fetchFailed = true;
            Debug.LogWarning($"[Hòm thư] Chưa đọc được lịch sử từ Adafruit IO (HTTP {request.responseCode}).");
            return null;
        }

        private IEnumerator LoadDraftPage(string feed, DraftPage page, DataPoint body)
        {
            if (page.failed) yield break;
            if (page.rows != null && (page.rows.Length < DraftPageSize ||
                !page.rows[page.rows.Length - 1].IsAfter(body))) yield break;

            using var request = transport.GetDraftHistoryThrough(feed, body.created_epoch, DraftPageSize);
            if (request != null)
            {
                yield return request.SendWebRequest();
                // Accounts with the original dashboard can still send body-only mail.
                page.rows = feed == TitleFeed && request.responseCode == 404
                    ? Array.Empty<DataPoint>() : ReadHistory(request);
            }
            page.failed = page.rows == null;
        }

        private IEnumerator MergeHistory(DataPoint[] rows, int startCount)
        {
            int count = Math.Min(MailLimit, rows.Length);
            var letters = new List<WoodyMail>(count);
            var choices = new DraftPage();
            var titles = new DraftPage();
            bool changed = false;
            for (int i = 0; i < count; i++)
            {
                var row = rows[i];
                if (row == null || string.IsNullOrWhiteSpace(row.value)) continue;
                var letter = LegacyLetter(row.value);
                if (letter == null && !string.IsNullOrEmpty(row.id) && row.created_epoch > 0)
                {
                    if (IsDeleted(row.MailId)) continue;
                    byId.TryGetValue(row.MailId, out letter);
                    yield return LoadDraftPage(TitleFeed, titles, row);
                    if (!titles.failed)
                    {
                        if (letter == null)
                        {
                            yield return LoadDraftPage("loai-thu", choices, row);
                            if (choices.failed) continue;
                            letter = Compose(row, choices.rows);
                        }
                        var previousBody = i + 1 < rows.Length ? rows[i + 1] : null;
                        string title = SubmittedTitle(row, previousBody, titles.rows);
                        if (title != null && letter.tieude != title)
                        {
                            letter.tieude = title;
                            changed = true;
                        }
                    }
                }
                if (letter != null) letters.Add(letter);
            }

            int insertAt = liveArrivals - startCount;
            foreach (var letter in letters)
            {
                if (byId.TryGetValue(letter.id, out var existing))
                    insertAt = Math.Max(insertAt, archive.letters.IndexOf(existing) + 1);
                else if (Insert(letter, insertAt)) { insertAt++; changed = true; }
            }
            if (changed) StoreLetters();
        }

        private static string SubmittedTitle(DataPoint body, DataPoint previousBody, DataPoint[] titles)
        {
            // The most recent edit between two body submissions belongs only to the second one.
            foreach (var title in titles)
            {
                if (title == null || title.IsAfter(body)) continue;
                if (previousBody != null && !title.IsAfter(previousBody)) break;
                return string.IsNullOrWhiteSpace(title.value) ? null : title.value.Trim();
            }
            return null;
        }

        private static WoodyMail LegacyLetter(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || !value.TrimStart().StartsWith("{", StringComparison.Ordinal)) return null;
            var letter = Parse<WoodyMail>(value);
            return letter != null && letter.IsValid() ? letter : null;
        }

        private static WoodyMail Compose(DataPoint row, DataPoint[] choices)
        {
            string category = "thongbao";
            foreach (var choice in choices)
            {
                if (choice == null || choice.IsAfter(row)) continue;
                string type = choice.value switch
                {
                    "Thông báo" => "thongbao", "Gợi ý" => "goiy", "Quà tặng" => "thuong", "Câu đố" => "caudo", _ => null
                };
                if (type == null) continue;
                category = type;
                break;
            }
            string body = row.value.Trim();
            int lineEnd = body.IndexOfAny(new[] { '\r', '\n' });
            string title = lineEnd < 0 ? body : body.Substring(0, lineEnd).TrimEnd();
            var elements = new StringInfo(title);
            if (elements.LengthInTextElements > 48) title = elements.SubstringByTextElements(0, 47).TrimEnd() + "…";
            return new WoodyMail
            {
                id = row.MailId, loai = category, tieude = title, noidung = body,
                phanthuong = category == "thuong" ? DefaultGiftCoins : 0
            };
        }

        private void Receive(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            var letter = LegacyLetter(value);
            if (letter == null)
            {
                // The plain MQTT payload has no ID. Use the same server record as offline sync.
                RefreshHistory();
                return;
            }
            if (!Insert(letter, 0)) return;
            liveArrivals++;
            StoreLetters();
        }

        private bool Insert(WoodyMail letter, int index)
        {
            if (letter == null || !letter.IsValid() || byId.ContainsKey(letter.id) || IsDeleted(letter.id)) return false;
            byId.Add(letter.id, letter);
            archive.letters.Insert(index, letter);
            if (!IsRead(letter.id)) Unread++;
            return true;
        }

#if UNITY_EDITOR
        public void ReceiveForTest(string json) => Receive(json);
#endif

        private void StoreLetters()
        {
            PlayerPrefs.SetString(prefix + "letters", JsonUtility.ToJson(archive));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        public bool IsRead(string id) => PlayerPrefs.HasKey(prefix + "read/" + id);
        public bool IsClaimed(string id) => rewards.claimed.Contains(id);
        public bool IsDeleted(string id) => !string.IsNullOrEmpty(id) && deletedIds.Contains(id);
        public bool CanDelete(string id, bool allowUnclaimed = false) =>
            !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out var mail) && IsRead(id) &&
            (allowUnclaimed || mail.phanthuong <= 0 || IsClaimed(id));

        public void MarkRead(string id)
        {
            if (!byId.ContainsKey(id) || IsRead(id)) return;
            PlayerPrefs.SetInt(prefix + "read/" + id, 1);
            PlayerPrefs.Save();
            Unread--;
            Changed?.Invoke();
        }

        public bool DeleteRead(string id, bool allowUnclaimed = false)
        {
            if (!CanDelete(id, allowUnclaimed)) return false;
            RemoveLetter(id);
            SaveDeleted();
            StoreLetters();
            return true;
        }

        public int DeleteAllRead()
        {
            var targets = new List<string>();
            foreach (var letter in archive.letters)
                if (IsRead(letter.id) && (letter.phanthuong <= 0 || IsClaimed(letter.id)))
                    targets.Add(letter.id);
            if (targets.Count == 0) return 0;
            foreach (var id in targets) RemoveLetter(id);
            SaveDeleted();
            StoreLetters();
            return targets.Count;
        }

        private void RemoveLetter(string id)
        {
            if (byId.TryGetValue(id, out var mail))
            {
                byId.Remove(id);
                archive.letters.Remove(mail);
            }
            PlayerPrefs.DeleteKey(prefix + "read/" + id);
            if (!deletedIds.Add(id)) return;
            deleted.ids.Add(id);
            while (deleted.ids.Count > MaxDeletedIds)
            {
                string oldest = deleted.ids[0];
                deleted.ids.RemoveAt(0);
                deletedIds.Remove(oldest);
            }
        }

        private void SaveDeleted()
        {
            PlayerPrefs.SetString(prefix + "deleted", JsonUtility.ToJson(deleted));
        }

        public bool TryClaim(string id)
        {
            if (!byId.TryGetValue(id, out var mail) || mail.phanthuong <= 0 || IsClaimed(id) ||
                rewards.pendingCoins > int.MaxValue - mail.phanthuong) return false;
            rewards.claimed.Add(id);
            rewards.pendingCoins += mail.phanthuong;
            SaveRewards();
            Changed?.Invoke();
            return true;
        }

        internal int TakePendingCoins(int capacity)
        {
            int amount = Math.Min(capacity, rewards.pendingCoins);
            if (amount <= 0) return 0;
            rewards.pendingCoins -= amount;
            SaveRewards();
            return amount;
        }

        private void SaveRewards()
        {
            // A receipt and its pending credit are persisted in the same PlayerPrefs value.
            PlayerPrefs.SetString(prefix + "rewards", JsonUtility.ToJson(rewards));
            PlayerPrefs.Save();
        }
    }
}
