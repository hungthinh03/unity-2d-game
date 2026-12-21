using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace NordicPlatformer.ARGame
{
    /// <summary>
    /// Khởi chạy tiến trình Python MediaPipe Hands cục bộ và nhận khung hình webcam + 21 điểm mốc mỗi tay qua TCP loopback.
    /// Hoàn toàn không ghi hoặc gửi dữ liệu camera ra ngoài.
    /// </summary>
    public sealed class WebcamMediaPipeClient : MonoBehaviour
    {
        [Header("Tracker Settings")]
        [SerializeField] private HandGestureDetector gestureDetector;
        [SerializeField] private int cameraIndex = 0;
        [SerializeField] private int captureWidth = 640;
        [SerializeField] private int captureHeight = 480;
        [SerializeField] private int previewWidth = 480;
        [SerializeField] private int previewHeight = 270;
        [SerializeField] private int targetFps = 30;
        [SerializeField] private bool allowHandLostCheck = true;

        private Process trackerProcess;
        private Thread networkThread;
        private volatile bool running;
        private volatile bool cameraOk;
        private volatile bool connecting;
        private int activePort;

        private readonly object frameLock = new object();
        private readonly object stdinLock = new object();
        private readonly Queue<ARHandFrame> pendingFrames = new Queue<ARHandFrame>(8);
        private byte[] pendingJpg;
        private string pendingError;
        private bool hasPacketClockOffset;
        private double packetClockOffset;
        private volatile bool activeMirror = true;
        private volatile bool quizTrackingEnabled;

        private Texture2D webcamTexture;
        private ARHandFrame latestFrame;

        public event Action<ARHandFrame> OnFrameReceived;

        public Texture2D WebcamTexture => webcamTexture;
        public ARHandFrame LatestFrame => latestFrame;
        public bool IsRunning => running;
        public bool IsConnecting => connecting;
        public bool IsCameraAvailable => cameraOk;
        public bool IsMirrorEnabled => latestFrame != null && running ? latestFrame.mirror : activeMirror;
        public float CurrentFps => latestFrame != null ? latestFrame.fps : 0f;
        public string StatusMessage { get; private set; } = "Camera chưa bật (chế độ dự phòng bàn phím đang sẵn sàng).";

        public bool AllowHandLostCheck
        {
            get => allowHandLostCheck;
            set => allowHandLostCheck = value;
        }

        public void SetDetector(HandGestureDetector detector)
        {
            gestureDetector = detector;
        }

        public void SetMirrorEnabled(bool mirror)
        {
            activeMirror = mirror;
            if (gestureDetector != null && gestureDetector.Config != null)
            {
                gestureDetector.Config.mirrorWebcam = mirror;
            }
            SendStdinCommand(mirror ? "MIRROR 1" : "MIRROR 0");
        }

        public void SetQuizTrackingEnabled(bool enabled)
        {
            if (quizTrackingEnabled == enabled) return;
            quizTrackingEnabled = enabled;
            SendStdinCommand(enabled ? "QUIZ 1" : "QUIZ 0");
        }

        private void SendStdinCommand(string command, bool closeStream = false)
        {
            if (!running || trackerProcess == null) return;
            try
            {
                lock (stdinLock)
                {
                    if (trackerProcess != null && !trackerProcess.HasExited)
                    {
                        trackerProcess.StandardInput?.WriteLine(command);
                        trackerProcess.StandardInput?.Flush();
                        if (closeStream) trackerProcess.StandardInput?.Close();
                    }
                }
            }
            catch { }
        }

        public void StartTracking()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            StatusMessage = "Chế độ WebGL không hỗ trợ webcam Python cục bộ; đang dùng phím Space / J / H.";
            return;
#endif
            if (gestureDetector != null && gestureDetector.Config != null)
            {
                activeMirror = gestureDetector.Config.mirrorWebcam;
            }
            if (running)
            {
                SetMirrorEnabled(activeMirror);
                return;
            }
            StopTracking();

            string scriptPath = ResolveTrackerScriptPath();
            string modelPath = ResolveModelPath(scriptPath);
            string pythonExe = ResolvePythonExecutable();

            if (string.IsNullOrEmpty(scriptPath) || !File.Exists(scriptPath) || string.IsNullOrEmpty(modelPath) || !File.Exists(modelPath))
            {
                StatusMessage = "Thiếu bộ theo dõi bàn tay MediaPipe cục bộ; đang dùng phím Space / J.";
                return;
            }
            if (string.IsNullOrEmpty(pythonExe))
            {
                StatusMessage = "Không tìm thấy Python 3 có cài MediaPipe; đang dùng phím Space / J.";
                return;
            }

            if (webcamTexture == null)
            {
                webcamTexture = new Texture2D(previewWidth, previewHeight, TextureFormat.RGB24, false)
                {
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    name = "AR_WebcamPreview"
                };
            }

            activePort = FindFreeTcpPort();
            bool mirror = activeMirror;

            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = pythonExe,
                    Arguments = $"\"{scriptPath}\" --port {activePort} --camera {cameraIndex} --width {captureWidth} --height {captureHeight} --preview-width {previewWidth} --preview-height {previewHeight} --fps {targetFps} --mirror {(mirror ? 1 : 0)} --watch-stdin --model \"{modelPath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = Path.GetDirectoryName(scriptPath) ?? Application.dataPath
                };

                trackerProcess = new Process { StartInfo = psi };
                if (!trackerProcess.Start())
                {
                    StatusMessage = "Không khởi động được webcam tracker; đang dùng phím Space / J.";
                    return;
                }

                // Drain stderr asynchronously so Python buffers never stall.
                trackerProcess.ErrorDataReceived += (_, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data) && e.Data.Contains("Traceback"))
                    {
                        lock (frameLock) { pendingError = e.Data; }
                    }
                };
                trackerProcess.BeginErrorReadLine();

                running = true;
                connecting = true;
                StatusMessage = "Đang bật webcam cục bộ và nhận diện bàn tay...";

                networkThread = new Thread(NetworkLoop)
                {
                    IsBackground = true,
                    Name = "ARHandTrackerReceiver"
                };
                networkThread.Start();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[ARGame] Không thể khởi chạy hand_tracker.py: {ex.Message}");
                StatusMessage = "Không mở được dịch vụ nhận diện tay; đang dùng phím Space / J.";
                StopTracking();
            }
        }

        public void StopTracking()
        {
            running = false;
            connecting = false;
            cameraOk = false;
            hasPacketClockOffset = false;
            quizTrackingEnabled = false;
            lock (frameLock)
            {
                pendingFrames.Clear();
                pendingJpg = null;
            }

            if (networkThread != null && networkThread.IsAlive)
            {
                networkThread.Join(350);
            }
            networkThread = null;

            if (trackerProcess != null)
            {
                try
                {
                    if (!trackerProcess.HasExited)
                    {
                        SendStdinCommand("QUIT", closeStream: true);

                        if (!trackerProcess.WaitForExit(350))
                        {
                            trackerProcess.Kill();
                        }
                    }
                }
                catch { }
                finally
                {
                    trackerProcess.Dispose();
                    trackerProcess = null;
                }
            }
        }

        private void Update()
        {
            if (!running) return;

            List<ARHandFrame> framesToConsume = null;
            byte[] jpgToLoad = null;
            string errToShow = null;

            lock (frameLock)
            {
                if (!string.IsNullOrEmpty(pendingError))
                {
                    errToShow = pendingError;
                    pendingError = null;
                }
                if (pendingFrames.Count > 0)
                {
                    framesToConsume = new List<ARHandFrame>(pendingFrames.Count);
                    while (pendingFrames.Count > 0)
                    {
                        framesToConsume.Add(pendingFrames.Dequeue());
                    }
                    jpgToLoad = pendingJpg;
                    pendingJpg = null;
                }
            }

            if (!string.IsNullOrEmpty(errToShow))
            {
                Debug.LogWarning($"[ARHandTracker] {errToShow}");
            }

            if (framesToConsume != null && framesToConsume.Count > 0)
            {
                ARHandFrame newest = framesToConsume[framesToConsume.Count - 1];
                latestFrame = newest;
                cameraOk = newest.cameraOk;
                connecting = false;

                if (!newest.cameraOk)
                {
                    StatusMessage = "Không truy cập được webcam; bạn vẫn có thể chơi bằng phím Space / J.";
                }
                else
                {
                    StatusMessage = newest.hands != null && newest.hands.Length > 0
                        ? $"Đã nhận {newest.hands.Length} tay · {newest.fps:0} FPS"
                        : "Đưa cả 2 tay vào khung hình webcam...";
                }

                if (jpgToLoad != null && jpgToLoad.Length > 0 && webcamTexture != null)
                {
                    webcamTexture.LoadImage(jpgToLoad, false);
                }

                for (int i = 0; i < framesToConsume.Count; i++)
                {
                    ARHandFrame f = framesToConsume[i];
                    if (gestureDetector != null)
                    {
                        double t = ResolveSampleTime(f);
                        gestureDetector.FeedFrame(f, allowHandLostCheck && f.cameraOk, t);
                    }
                }

                OnFrameReceived?.Invoke(newest);
            }
        }

        private double ResolveSampleTime(ARHandFrame frame)
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (frame == null || frame.timestampSeconds <= 0.0) return now;

            double candidate = frame.timestampSeconds + packetClockOffset;
            if (!hasPacketClockOffset || Math.Abs(now - candidate) > 0.35)
            {
                packetClockOffset = now - frame.timestampSeconds;
                hasPacketClockOffset = true;
                candidate = now;
            }
            return candidate;
        }

        private void OnDisable() => StopTracking();
        private void OnDestroy()
        {
            StopTracking();
            if (webcamTexture != null)
            {
                Destroy(webcamTexture);
                webcamTexture = null;
            }
        }
        private void OnApplicationQuit() => StopTracking();

        private void NetworkLoop()
        {
            TcpClient client = null;
            NetworkStream stream = null;

            double startWait = DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;
            while (running && client == null)
            {
                try
                {
                    var attempt = new TcpClient();
                    attempt.NoDelay = true;
                    attempt.ReceiveTimeout = 2000;
                    attempt.Connect(IPAddress.Loopback, activePort);
                    client = attempt;
                    stream = client.GetStream();
                    break;
                }
                catch
                {
                    double now = DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;
                    if (now - startWait > 10.0)
                    {
                        lock (frameLock) { pendingError = "Kết nối timeout tới hand_tracker.py"; }
                        connecting = false;
                        return;
                    }
                    Thread.Sleep(120);
                }
            }

            byte[] header = new byte[8];
            while (running && stream != null)
            {
                try
                {
                    if (!ReadExact(stream, header, 8)) break;
                    int jsonLen = BitConverter.ToInt32(header, 0);
                    int jpgLen = BitConverter.ToInt32(header, 4);
                    if (jsonLen <= 0 || jsonLen > 1024 * 1024 || jpgLen < 0 || jpgLen > 2 * 1024 * 1024) break;

                    byte[] jsonBuf = new byte[jsonLen];
                    if (!ReadExact(stream, jsonBuf, jsonLen)) break;

                    byte[] jpgBuf = jpgLen > 0 ? new byte[jpgLen] : Array.Empty<byte>();
                    if (jpgLen > 0 && !ReadExact(stream, jpgBuf, jpgLen)) break;

                    string json = Encoding.UTF8.GetString(jsonBuf);
                    var frame = ParseTrackerJson(json);

                    lock (frameLock)
                    {
                        while (pendingFrames.Count >= 6) pendingFrames.Dequeue();
                        pendingFrames.Enqueue(frame);
                        pendingJpg = jpgBuf;
                    }
                }
                catch
                {
                    if (!running) break;
                    Thread.Sleep(40);
                }
            }

            try { stream?.Close(); } catch { }
            try { client?.Close(); } catch { }
        }

        private static bool ReadExact(NetworkStream stream, byte[] buffer, int count)
        {
            int read = 0;
            while (read < count)
            {
                int n = stream.Read(buffer, read, count - read);
                if (n <= 0) return false;
                read += n;
            }
            return true;
        }

        /// <summary>
        /// Parser nhẹ không dùng cấp phát Reflection nặng để giữ frame pacing ổn định ≥30 FPS.
        /// </summary>
        public static ARHandFrame ParseTrackerJson(string json)
        {
            var frame = new ARHandFrame
            {
                seq = ExtractInt(json, "\"seq\":", 0),
                cameraOk = ExtractBool(json, "\"cam_ok\":", false),
                width = ExtractInt(json, "\"cam_w\":", 480),
                height = ExtractInt(json, "\"cam_h\":", 270),
                fps = ExtractFloat(json, "\"fps\":", 30f),
                mirror = ExtractBool(json, "\"mirror\":", true),
                timestampSeconds = ExtractDouble(json, "\"ts_ms\":", 0.0) / 1000.0,
                head = ParseHeadData(json)
            };

            int handsIdx = json.IndexOf("\"hands\":[", StringComparison.Ordinal);
            if (handsIdx < 0)
            {
                frame.hands = Array.Empty<ARHandData>();
                return frame;
            }

            int startArr = handsIdx + "\"hands\":[".Length;
            if (startArr < json.Length && json[startArr] == ']')
            {
                frame.hands = Array.Empty<ARHandData>();
                return frame;
            }

            var list = new List<ARHandData>(2);
            int cursor = startArr;
            while (cursor < json.Length)
            {
                int objStart = json.IndexOf('{', cursor);
                if (objStart < 0) break;

                int depth = 0;
                int objEnd = objStart;
                for (; objEnd < json.Length; objEnd++)
                {
                    if (json[objEnd] == '{') depth++;
                    else if (json[objEnd] == '}')
                    {
                        depth--;
                        if (depth == 0) break;
                    }
                }
                if (depth != 0) break;

                string hJson = json.Substring(objStart, objEnd - objStart + 1);
                list.Add(ParseSingleHand(hJson));

                int nextComma = objEnd + 1;
                if (nextComma >= json.Length || json[nextComma] == ']') break;
                cursor = nextComma + 1;
            }

            frame.hands = list.ToArray();
            return frame;
        }

        private static ARHeadData ParseHeadData(string json)
        {
            int headIdx = json.IndexOf("\"head\":{", StringComparison.Ordinal);
            if (headIdx < 0) return default;
            int objStart = headIdx + "\"head\":".Length;
            int objEnd = json.IndexOf('}', objStart);
            if (objEnd <= objStart) return default;

            string h = json.Substring(objStart, objEnd - objStart + 1);
            return new ARHeadData
            {
                ok = ExtractBool(h, "\"ok\":", false),
                x = ExtractFloat(h, "\"x\":", 0.5f),
                y = ExtractFloat(h, "\"y\":", 0.5f),
                tilt = ExtractFloat(h, "\"tilt\":", 0f)
            };
        }

        private static ARHandData ParseSingleHand(string h)
        {
            bool isLeft = h.IndexOf("\"side\":\"Left\"", StringComparison.Ordinal) >= 0;
            var hand = new ARHandData
            {
                side = isLeft ? ARHandSide.Left : ARHandSide.Right,
                score = ExtractFloat(h, "\"score\":", 0.9f),
                openPalm = ExtractBool(h, "\"open_palm\":", false),
                closedFist = ExtractBool(h, "\"closed_fist\":", false),
                palmSize = ExtractFloat(h, "\"palm_size\":", 0.15f),
                palmCenter = ExtractVec2(h, "\"palm_center\":[")
            };

            int lmStart = h.IndexOf("\"landmarks\":[[", StringComparison.Ordinal);
            if (lmStart >= 0)
            {
                int pos = lmStart + "\"landmarks\":[[".Length;
                var lms = new Vector2[21];
                var lmsZ = new float[21];
                int idx = 0;
                while (pos < h.Length && idx < 21)
                {
                    int close = h.IndexOf(']', pos);
                    if (close < 0) break;
                    string tuple = h.Substring(pos, close - pos);
                    ParseTriple(tuple, out float x, out float y, out float z);
                    lms[idx] = new Vector2(x, y);
                    lmsZ[idx] = z;
                    idx++;
                    int nextOpen = h.IndexOf('[', close);
                    if (nextOpen < 0) break;
                    pos = nextOpen + 1;
                }
                if (idx == 21)
                {
                    hand.landmarks = lms;
                    hand.landmarkZ = lmsZ;
                }
            }
            return hand;
        }

        private static void ParseTriple(string s, out float x, out float y, out float z)
        {
            x = y = z = 0f;
            int c1 = s.IndexOf(',');
            if (c1 < 0) return;
            int c2 = s.IndexOf(',', c1 + 1);
            float.TryParse(s.Substring(0, c1), NumberStyles.Float, CultureInfo.InvariantCulture, out x);
            if (c2 < 0)
            {
                float.TryParse(s.Substring(c1 + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out y);
                return;
            }
            float.TryParse(s.Substring(c1 + 1, c2 - c1 - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out y);
            float.TryParse(s.Substring(c2 + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out z);
        }

        private static Vector2 ExtractVec2(string src, string key)
        {
            int idx = src.IndexOf(key, StringComparison.Ordinal);
            if (idx < 0) return Vector2.zero;
            int s = idx + key.Length;
            int e = src.IndexOf(']', s);
            if (e <= s) return Vector2.zero;
            ParseTriple(src.Substring(s, e - s), out float x, out float y, out _);
            return new Vector2(x, y);
        }

        private static int ExtractInt(string src, string key, int fallback)
        {
            string tok = ExtractNumberToken(src, key);
            return tok != null && int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;
        }

        private static float ExtractFloat(string src, string key, float fallback)
        {
            string tok = ExtractNumberToken(src, key);
            return tok != null && float.TryParse(tok, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }

        private static double ExtractDouble(string src, string key, double fallback)
        {
            string tok = ExtractNumberToken(src, key);
            return tok != null && double.TryParse(tok, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : fallback;
        }

        private static bool ExtractBool(string src, string key, bool fallback)
        {
            int idx = src.IndexOf(key, StringComparison.Ordinal);
            if (idx < 0) return fallback;
            int s = idx + key.Length;
            if (s + 4 <= src.Length && string.Compare(src, s, "true", 0, 4, StringComparison.Ordinal) == 0) return true;
            if (s + 5 <= src.Length && string.Compare(src, s, "false", 0, 5, StringComparison.Ordinal) == 0) return false;
            return fallback;
        }

        private static string ExtractNumberToken(string src, string key)
        {
            int idx = src.IndexOf(key, StringComparison.Ordinal);
            if (idx < 0) return null;
            int s = idx + key.Length;
            int e = s;
            while (e < src.Length && (char.IsDigit(src[e]) || src[e] == '-' || src[e] == '.')) e++;
            return e > s ? src.Substring(s, e - s) : null;
        }

        private static int FindFreeTcpPort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private static string ResolveTrackerScriptPath()
        {
            string streaming = Path.Combine(Application.streamingAssetsPath, "ARHandTracker", "hand_tracker.py");
            if (File.Exists(streaming)) return streaming;

            string projectTools = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Tools", "ARHandTracker", "hand_tracker.py"));
            if (File.Exists(projectTools)) return projectTools;
            return null;
        }

        private static string ResolveModelPath(string scriptPath)
        {
            if (string.IsNullOrEmpty(scriptPath)) return null;
            string dir = Path.GetDirectoryName(scriptPath);
            string candidate = Path.Combine(dir, "models", "hand_landmarker.task");
            if (File.Exists(candidate)) return candidate;

            string streamingModel = Path.Combine(Application.streamingAssetsPath, "ARHandTracker", "models", "hand_landmarker.task");
            if (File.Exists(streamingModel)) return streamingModel;
            return null;
        }

        private static string ResolvePythonExecutable()
        {
            string localAppData = System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData);
            string[] candidates =
            {
                Path.Combine(localAppData, "Programs", "Python", "Python312", "python.exe"),
                Path.Combine(localAppData, "Programs", "Python", "Python311", "python.exe"),
                Path.Combine(localAppData, "Programs", "Python", "Python310", "python.exe"),
                @"C:\Python312\python.exe",
                @"C:\Python311\python.exe",
            };

            foreach (var c in candidates)
            {
                if (File.Exists(c)) return c;
            }

            string envPath = System.Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (var folder in envPath.Split(Path.PathSeparator))
            {
                if (string.IsNullOrWhiteSpace(folder)) continue;
                try
                {
                    string exe = Path.Combine(folder.Trim(), "python.exe");
                    if (File.Exists(exe) && !exe.Contains("WindowsApps")) return exe;
                }
                catch { }
            }
            return null;
        }
    }
}
