using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using uPLibrary.Networking.M2Mqtt;
using uPLibrary.Networking.M2Mqtt.Messages;

namespace NordicPlatformer.Core
{
    [DisallowMultipleComponent]
    public sealed class AdafruitIOManager : MonoBehaviour
    {
        public static AdafruitIOManager Instance { get; private set; }

        [SerializeField] private string username = "";
        [SerializeField] private string aioKey = "";
        [SerializeField] private List<string> feedKeys = new List<string> { "woody-command", "woody-status", "hom-thu", Leaderboard.Feed, ThemeManager.Feed };

        [Serializable]
        private sealed class LocalCredentials
        {
            public string username = "";
            public string aioKey = "";
        }

        private LocalCredentials localCredentials;
        public string Username => localCredentials?.username ?? username?.Trim() ?? "";
        private string AccessKey => localCredentials?.aioKey ?? aioKey?.Trim() ?? "";
        public event Action<string> FeedSubscribed;

        internal UnityWebRequest GetMailHistory(int limit) => GetFeedData("hom-thu", $"limit={limit}");
        internal UnityWebRequest GetLeaderboard() => GetFeedData(Leaderboard.Feed, "limit=100");
        internal UnityWebRequest GetLastTheme()
        {
            if (Username.Length == 0 || AccessKey.Length == 0) return null;
            return Authenticate(UnityWebRequest.Get(FeedDataUrl(ThemeManager.Feed) + "/last"));
        }

        internal UnityWebRequest GetDraftHistoryThrough(string feed, long epoch, int limit)
        {
            // Include the entire second. The mailbox orders points within it using Adafruit's time IDs.
            string end = DateTimeOffset.FromUnixTimeSeconds(epoch + 1).UtcDateTime
                .ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            return GetFeedData(Uri.EscapeDataString(feed), $"limit={limit}&end_time={Uri.EscapeDataString(end)}");
        }

        private UnityWebRequest GetFeedData(string feed, string query)
        {
            if (Username.Length == 0 || AccessKey.Length == 0) return null;
            return Authenticate(UnityWebRequest.Get(FeedDataUrl(feed) + "?" + query));
        }

        private string FeedDataUrl(string feed) =>
            $"https://io.adafruit.com/api/v2/{Uri.EscapeDataString(Username)}/feeds/{feed}/data";
        private UnityWebRequest Authenticate(UnityWebRequest request)
        {
            request.SetRequestHeader("X-AIO-Key", AccessKey);
            request.redirectLimit = 0;
            request.timeout = 12;
            return request;
        }

        private const string Broker = "io.adafruit.com";
        private const int Port = 8883;
        private const int MaxRetries = 10;
        private const double RetrySeconds = 5;
        private const double PublishSeconds = 2;
        private const byte Qos = MqttMsgBase.QOS_LEVEL_AT_LEAST_ONCE;
        private const string Tag = "[Adafruit IO] ";

        // Unity owns all state below. MQTT threads only enqueue work.
        private readonly ConcurrentQueue<Action> inbox = new ConcurrentQueue<Action>();
        private readonly Queue<(string feed, string value)> outbox = new Queue<(string, string)>();
        private readonly Dictionary<string, Action<string>> listeners = new Dictionary<string, Action<string>>();
        private MqttClient client;
        private Task<MqttClient> connecting;
        private string account;
        private string topicPrefix;
        private string[] subscribedTopics = Array.Empty<string>();
        private bool wantConnection;
        private int retries;
        private double retryAt;
        private double nextPublishAt;
        private ushort? pendingPublish;
        private string queuedScore;
        private Coroutine dashboardSync;
        private bool dashboardDirty;

        private void RefreshDashboard()
        {
            dashboardDirty = true;
            if (dashboardSync == null) dashboardSync = StartCoroutine(SyncDashboard());
        }

        private IEnumerator SyncDashboard()
        {
            int failures = 0;
            while (dashboardDirty && wantConnection)
            {
                yield return new WaitForSecondsRealtime(failures == 0 ? 3 : 30);
                dashboardDirty = false;
                using var history = GetLeaderboard();
                if (history == null) break;
                yield return history.SendWebRequest();
                bool ok = history.result == UnityWebRequest.Result.Success;
                if (ok)
                {
                    string report = null;
                    try { report = Leaderboard.DashboardReport(history.downloadHandler.text); }
                    catch (Newtonsoft.Json.JsonException) { ok = false; }
                    if (ok)
                    {
                        string url = FeedDataUrl(Leaderboard.DashboardFeed);
                        using var latest = Authenticate(UnityWebRequest.Get(url + "/last_value"));
                        yield return latest.SendWebRequest();
                        ok = latest.result == UnityWebRequest.Result.Success || latest.responseCode == 404;
                        string current = latest.downloadHandler.text?.TrimEnd().Replace("\r\n", "\n");
                        if (ok && current != report && !dashboardDirty)
                        {
                            string json = new Newtonsoft.Json.Linq.JObject { ["value"] = report }.ToString(Newtonsoft.Json.Formatting.None);
                            using var write = Authenticate(UnityWebRequest.Post(url, json, "application/json"));
                            yield return write.SendWebRequest();
                            ok = write.result == UnityWebRequest.Result.Success;
                            if (ok) dashboardDirty = true; // Reconcile overlapping writes from other players.
                        }
                    }
                }
                if (!ok)
                {
                    Debug.LogWarning(Tag + "Chưa đồng bộ được dashboard xếp hạng.");
                    if (++failures < 3) dashboardDirty = true;
                }
            }
            dashboardSync = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadLocalCredentials();
            foreach (string entry in feedKeys)
            {
                string key = entry?.Trim();
                if (string.IsNullOrEmpty(key) || key.IndexOfAny(new[] { '/', '+', '#', '\0' }) >= 0)
                {
                    Debug.LogWarning(Tag + "Feed Key không hợp lệ trong Inspector.");
                    continue;
                }
                listeners[key] = null;
            }
            if (!TryGetComponent<ThemeManager>(out _)) gameObject.AddComponent<ThemeManager>();
            Connect();
        }

        private void LoadLocalCredentials()
        {
            if (!string.IsNullOrWhiteSpace(aioKey)) return;
            string path = Path.Combine(Application.persistentDataPath, "AdafruitIO.local.json");
            try
            {
                if (!File.Exists(path)) return;
                var config = JsonUtility.FromJson<LocalCredentials>(File.ReadAllText(path));
                if (string.IsNullOrWhiteSpace(config?.username) || string.IsNullOrWhiteSpace(config.aioKey)) return;
                config.username = config.username.Trim();
                config.aioKey = config.aioKey.Trim();
                if (string.IsNullOrWhiteSpace(username) ||
                    string.Equals(username.Trim(), config.username, StringComparison.OrdinalIgnoreCase))
                    localCredentials = config;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                Debug.LogWarning(Tag + "Không đọc được cấu hình AdafruitIO.local.json.");
            }
        }

        // Call the public API from Unity's main thread.
        public void Connect()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            Debug.Log(Tag + "WebGL không hỗ trợ kết nối MQTT TCP cổng 8883; bỏ qua MQTT.");
            return;
#endif
            if (wantConnection || Instance != this) return;
            if (Username.Length == 0 || AccessKey.Length == 0)
            {
                Debug.LogWarning(Tag + "Điền Username và Aio Key, sau đó gọi Connect() hoặc chạy lại scene.");
                return;
            }
            account = Username;
            topicPrefix = account + "/feeds/";
            retries = 0;
            wantConnection = true;
            FlushScores();
            BeginConnect();
        }

        private void BeginConnect()
        {
            string user = account;
            string key = AccessKey;
            Debug.Log(Tag + (retries == 0 ? "Kết nối" : $"Thử lại {retries}/{MaxRetries}") + $" tới {Broker}:{Port} (TLS).");
            // The M2Mqtt constructor does DNS lookup. Keep it and the TLS handshake off the game thread.
            connecting = Task.Run(() =>
            {
                var mqtt = new MqttClient(Broker, Port, true, null, null, MqttSslProtocols.TLSv1_2)
                {
                    ProtocolVersion = MqttProtocolVersion.Version_3_1_1
                };
                byte result = mqtt.Connect(Guid.NewGuid().ToString("N"), user, key, true, 15);
                if (result != MqttMsgConnack.CONN_ACCEPTED)
                    throw new InvalidOperationException($"Broker từ chối kết nối (CONNACK {result}).");
                return mqtt;
            });
        }

        private void Update()
        {
            if (Instance != this) return;
            try
            {
                if (connecting != null && connecting.IsCompleted)
                {
                    var finished = connecting;
                    connecting = null;
                    Attach(finished.GetAwaiter().GetResult());
                }
                for (int i = 0; i < 128 && inbox.TryDequeue(out var callback); i++)
                    callback();

                if (!wantConnection) return;
                double now = Time.realtimeSinceStartupAsDouble;
                if (client != null)
                {
                    if (!client.IsConnected)
                        ScheduleRetry("Mất kết nối.");
                    else if (!pendingPublish.HasValue && outbox.Count > 0 && now >= nextPublishAt)
                    {
                        var item = outbox.Peek();
                        pendingPublish = client.Publish(topicPrefix + item.feed, Encoding.UTF8.GetBytes(item.value), Qos, false);
                        nextPublishAt = now + PublishSeconds;
                    }
                }
                else if (connecting == null && now >= retryAt)
                {
                    retries++;
                    BeginConnect();
                }
            }
            catch (Exception ex)
            {
                ScheduleRetry(ex.GetBaseException().Message);
            }
        }

        private void Attach(MqttClient mqtt)
        {
            client = mqtt;
            if (!mqtt.IsConnected) throw new InvalidOperationException("Kết nối đã đóng.");
            client.MqttMsgPublishReceived += OnReceived;
            client.MqttMsgPublished += OnPublished;
            client.MqttMsgSubscribed += OnSubscribed;
            if (listeners.Count > 0)
            {
                subscribedTopics = new string[listeners.Count];
                var levels = new byte[listeners.Count];
                int i = 0;
                foreach (string feed in listeners.Keys)
                {
                    subscribedTopics[i] = topicPrefix + feed;
                    levels[i++] = Qos;
                }
                client.Subscribe(subscribedTopics, levels);
            }
            retries = 0;
            Debug.Log(Tag + "Đã kết nối.");
        }

        public void Publish(string feedKey, string value)
        {
            if (!HasFeed(feedKey)) return;
            if (value == null) throw new ArgumentNullException(nameof(value));
            outbox.Enqueue((feedKey, value));
        }

        internal void FlushScores()
        {
            if (!wantConnection || queuedScore != null || !listeners.ContainsKey(Leaderboard.Feed)) return;
            queuedScore = Leaderboard.NextSubmission();
            if (queuedScore != null) Publish(Leaderboard.Feed, queuedScore);
        }

        public void Subscribe(string feedKey, Action<string> onMessage)
        {
            if (!HasFeed(feedKey)) return;
            if (onMessage == null) throw new ArgumentNullException(nameof(onMessage));
            listeners[feedKey] -= onMessage;
            listeners[feedKey] += onMessage;
        }

        // Pair scene-local subscriptions with Unsubscribe in OnDisable/OnDestroy.
        public void Unsubscribe(string feedKey, Action<string> onMessage)
        {
            if (HasFeed(feedKey)) listeners[feedKey] -= onMessage;
        }

        private bool HasFeed(string feedKey)
        {
            if (feedKey != null && listeners.ContainsKey(feedKey)) return true;
            Debug.LogWarning(Tag + $"Hãy thêm '{feedKey}' vào Feed Keys trong Inspector trước khi chạy.");
            return false;
        }

        private void OnReceived(object sender, MqttMsgPublishEventArgs e)
        {
            string topic = e.Topic;
            string value = Encoding.UTF8.GetString(e.Message);
            inbox.Enqueue(() =>
            {
                if (!ReferenceEquals(sender, client) || !topic.StartsWith(topicPrefix, StringComparison.Ordinal)) return;
                string feed = topic.Substring(topicPrefix.Length);
                if (!listeners.TryGetValue(feed, out var handlers)) return;
                if (feed == Leaderboard.Feed) RefreshDashboard();
                Debug.Log(Tag + $"RX {topic} = {value}");
                if (handlers == null) return;
                foreach (Action<string> handler in handlers.GetInvocationList())
                {
                    try { handler(value); }
                    catch (Exception ex) { Debug.LogException(ex); }
                }
            });
        }

        private void OnSubscribed(object sender, MqttMsgSubscribedEventArgs e)
        {
            inbox.Enqueue(() =>
            {
                if (!ReferenceEquals(sender, client)) return;
                for (int i = 0; i < subscribedTopics.Length; i++)
                {
                    if (i < e.GrantedQoSLevels.Length && e.GrantedQoSLevels[i] != MqttMsgBase.QOS_LEVEL_GRANTED_FAILURE)
                    {
                        Debug.Log(Tag + "SUB " + subscribedTopics[i]);
                        FeedSubscribed?.Invoke(subscribedTopics[i].Substring(topicPrefix.Length));
                        if (subscribedTopics[i] == topicPrefix + Leaderboard.Feed) RefreshDashboard();
                    }
                    else
                        Debug.LogWarning(Tag + "Broker từ chối đăng ký " + subscribedTopics[i]);
                }
            });
        }

        private void OnPublished(object sender, MqttMsgPublishedEventArgs e)
        {
            inbox.Enqueue(() =>
            {
                if (!ReferenceEquals(sender, client) || e.MessageId != pendingPublish) return;
                if (!e.IsPublished)
                {
                    ScheduleRetry("Broker chưa xác nhận tin gửi.");
                    return;
                }
                pendingPublish = null;
                var sent = outbox.Dequeue();
                if (sent.feed == Leaderboard.Feed && sent.value == queuedScore)
                {
                    Leaderboard.ConfirmSubmission(queuedScore);
                    queuedScore = null;
                    FlushScores();
                    RefreshDashboard();
                }
                // Space actual acknowledged writes across ALL feeds, even after a slow ACK.
                nextPublishAt = Time.realtimeSinceStartupAsDouble + PublishSeconds;
                Debug.Log(Tag + $"TX {topicPrefix}{sent.feed} (PUBACK).");
            });
        }

        private void ScheduleRetry(string reason)
        {
            ReleaseClient();
            if (!wantConnection) return;
            if (retries >= MaxRetries)
            {
                wantConnection = false;
                Debug.LogError(Tag + $"{reason} Dừng sau {MaxRetries} lần thử lại. Gọi Connect() để thử tiếp.");
                return;
            }
            retryAt = Time.realtimeSinceStartupAsDouble + RetrySeconds;
            Debug.LogWarning(Tag + $"{reason} Sẽ thử lại sau {RetrySeconds} giây.");
        }

        private void ReleaseClient()
        {
            var old = client;
            client = null;
            pendingPublish = null; // The unacknowledged item stays at the head of the FIFO.
            if (old == null) return;
            old.MqttMsgPublishReceived -= OnReceived;
            old.MqttMsgPublished -= OnPublished;
            old.MqttMsgSubscribed -= OnSubscribed;
            string closeError = CloseSocket(old);
            if (closeError != null) Debug.LogWarning(Tag + "Lỗi khi đóng MQTT: " + closeError);
        }

        private static string CloseSocket(MqttClient mqtt)
        {
            try { if (mqtt.IsConnected) mqtt.Disconnect(); }
            catch (Exception ex) { return ex.GetBaseException().Message; }
            return null;
        }

        public void Disconnect()
        {
            if (Instance != this) return;
            bool wasActive = wantConnection || connecting != null || client != null;
            wantConnection = false;
            if (connecting != null)
            {
                // Synchronous M2Mqtt.Connect can finish after scene teardown. Its owner still closes it.
                _ = connecting.ContinueWith(task =>
                {
                    if (task.Status == TaskStatus.RanToCompletion) CloseSocket(task.Result);
                    else _ = task.Exception;
                }, TaskScheduler.Default);
                connecting = null;
            }
            ReleaseClient();
            int abandoned = outbox.Count;
            outbox.Clear();
            queuedScore = null;
            if (wasActive || abandoned > 0) Debug.Log(Tag + $"Đã ngắt kết nối. Số tin hủy trong hàng đợi: {abandoned}.");
        }

        private void OnApplicationQuit() => Disconnect();

        private void OnDestroy()
        {
            if (Instance != this) return;
            Disconnect();
            Instance = null;
        }
    }
}
