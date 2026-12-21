import argparse
import json
import math
import os
import socket
import struct
import sys
import threading
import time
from typing import Dict, List, Optional, Tuple

import cv2
import mediapipe as mp
import numpy as np
from mediapipe.tasks import python as mp_python
from mediapipe.tasks.python import vision as mp_vision


class _HeadTiltTracker:
    """Lightweight OpenCV Haar face + dual-eye roll + optical-flow yaw tracker (-1=Left/A, +1=Right/B)."""

    def __init__(self) -> None:
        haars = cv2.data.haarcascades
        self.face_cascade = cv2.CascadeClassifier(os.path.join(haars, "haarcascade_frontalface_alt2.xml"))
        if self.face_cascade.empty():
            self.face_cascade = cv2.CascadeClassifier(os.path.join(haars, "haarcascade_frontalface_default.xml"))
        self.eye_cascade = cv2.CascadeClassifier(os.path.join(haars, "haarcascade_eye.xml"))

        self.prev_gray: Optional[np.ndarray] = None
        self.face_box: Optional[Tuple[float, float, float, float]] = None
        self.lost_frames = 99
        self.frame_idx = 0
        self.baseline_x: Optional[float] = None
        self.roll_ema = 0.0
        self.yaw_accum = 0.0
        self.tilt_ema = 0.0

    def reset(self) -> None:
        self.prev_gray = None
        self.face_box = None
        self.lost_frames = 99
        self.baseline_x = None
        self.roll_ema = 0.0
        self.yaw_accum = 0.0
        self.tilt_ema = 0.0

    def process(self, bgr_preview: np.ndarray) -> Dict:
        if self.face_cascade.empty():
            return {"ok": False, "x": 0.5, "y": 0.5, "tilt": 0.0}

        sw, sh = 160, 90
        small = cv2.resize(bgr_preview, (sw, sh), interpolation=cv2.INTER_AREA)
        gray = cv2.cvtColor(small, cv2.COLOR_BGR2GRAY)
        eq = cv2.equalizeHist(gray)

        self.frame_idx += 1
        dx_flow = 0.0

        # Track instantaneous face motion with sparse optical flow for crisp head-shake yaw response
        if self.prev_gray is not None and self.face_box is not None and self.lost_frames < 12:
            fx, fy, fw, fh = self.face_box
            x0 = max(0, int(fx + fw * 0.2))
            x1 = min(sw, int(fx + fw * 0.8))
            y0 = max(0, int(fy + fh * 0.2))
            y1 = min(sh, int(fy + fh * 0.8))
            if x1 - x0 >= 8 and y1 - y0 >= 8:
                xs = np.linspace(x0, x1, 4, dtype=np.float32)
                ys = np.linspace(y0, y1, 4, dtype=np.float32)
                pts = np.array([[gx, gy] for gy in ys for gx in xs], dtype=np.float32).reshape(-1, 1, 2)
                nxt, st, _ = cv2.calcOpticalFlowPyrLK(
                    self.prev_gray, gray, pts, None, winSize=(11, 11), maxLevel=2
                )
                if nxt is not None and st is not None:
                    good = st.reshape(-1) == 1
                    if int(np.sum(good)) >= 5:
                        deltas = (nxt.reshape(-1, 2) - pts.reshape(-1, 2))[good]
                        dx_flow = float(np.median(deltas[:, 0]))
                        dy_flow = float(np.median(deltas[:, 1]))
                        self.face_box = (
                            max(0.0, min(sw - fw, fx + dx_flow)),
                            max(0.0, min(sh - fh, fy + dy_flow)),
                            fw,
                            fh,
                        )

        self.prev_gray = gray

        detected_face = False
        if self.face_box is None or self.lost_frames > 0 or (self.frame_idx % 6 == 0):
            faces = self.face_cascade.detectMultiScale(
                eq, scaleFactor=1.22, minNeighbors=3, minSize=(20, 20)
            )
            if len(faces) > 0:
                best = max(faces, key=lambda f: int(f[2]) * int(f[3]))
                bx, by, bw, bh = float(best[0]), float(best[1]), float(best[2]), float(best[3])
                if self.face_box is not None and self.lost_frames <= 3:
                    # Smooth Haar jitter while allowing fast displacement
                    ox, oy, ow, oh = self.face_box
                    bx = ox * 0.35 + bx * 0.65
                    by = oy * 0.35 + by * 0.65
                    bw = ow * 0.5 + bw * 0.5
                    bh = oh * 0.5 + bh * 0.5
                self.face_box = (bx, by, bw, bh)
                self.lost_frames = 0
                detected_face = True
            else:
                self.lost_frames += 1
        else:
            self.lost_frames += 1

        if self.face_box is None or self.lost_frames > 14:
            self.roll_ema *= 0.8
            self.yaw_accum *= 0.75
            self.tilt_ema *= 0.75
            return {"ok": False, "x": 0.5, "y": 0.5, "tilt": round(self.tilt_ema, 3)}

        fx, fy, fw, fh = self.face_box
        cx = (fx + fw * 0.5) / sw
        cy = 1.0 - (fy + fh * 0.5) / sh
        fw_norm = max(0.09, fw / sw)

        if self.baseline_x is None:
            self.baseline_x = cx
        elif detected_face and abs(cx - self.baseline_x) < 0.055 and abs(dx_flow) < 0.9:
            self.baseline_x = self.baseline_x * 0.97 + cx * 0.03

        # 1. Lateral shift from resting baseline
        shift_norm = (cx - self.baseline_x) / fw_norm

        # 2. Integrated head-turn optical flow velocity
        dx_norm = dx_flow / max(16.0, fw)
        self.yaw_accum = max(-1.0, min(1.0, self.yaw_accum * 0.80 + dx_norm * 3.4))

        # 3. Dual-eye roll angle inside upper face box (every 2nd frame for low CPU overhead)
        eye_roll_updated = False
        if not self.eye_cascade.empty() and (self.frame_idx % 2 == 0):
            ex0, ex1 = max(0, int(fx)), min(sw, int(fx + fw))
            ey0, ey1 = max(0, int(fy + fh * 0.14)), min(sh, int(fy + fh * 0.56))
            if ex1 - ex0 >= 14 and ey1 - ey0 >= 8:
                roi = eq[ey0:ey1, ex0:ex1]
                eyes = self.eye_cascade.detectMultiScale(
                    roi, scaleFactor=1.15, minNeighbors=3, minSize=(6, 6)
                )
                if len(eyes) >= 2:
                    left_eye = None
                    right_eye = None
                    roi_w = ex1 - ex0
                    for (ex, ey, ew, eh) in eyes:
                        if ew > roi_w * 0.45:
                            continue
                        ecx = ex + ew * 0.5
                        ecy = ey + eh * 0.5
                        if ecx < roi_w * 0.48:
                            if left_eye is None or ew * eh > left_eye[2]:
                                left_eye = (ecx, ecy, ew * eh)
                        elif ecx > roi_w * 0.52:
                            if right_eye is None or ew * eh > right_eye[2]:
                                right_eye = (ecx, ecy, ew * eh)
                    if left_eye is not None and right_eye is not None:
                        sep_x = right_eye[0] - left_eye[0]
                        sep_y = right_eye[1] - left_eye[1]
                        if sep_x > roi_w * 0.20 and abs(sep_y) < fh * 0.34:
                            roll = sep_y / max(8.0, sep_x)
                            self.roll_ema = self.roll_ema * 0.45 + roll * 0.55
                            eye_roll_updated = True
        if not eye_roll_updated:
            self.roll_ema *= 0.86

        raw_tilt = max(-1.0, min(1.0, (self.roll_ema * 2.5) + (shift_norm * 1.45) + self.yaw_accum))
        self.tilt_ema = self.tilt_ema * 0.52 + raw_tilt * 0.48
        return {
            "ok": True,
            "x": round(cx, 4),
            "y": round(cy, 4),
            "tilt": round(self.tilt_ema, 3),
        }


def _dist2d(a: Tuple[float, float], b: Tuple[float, float]) -> float:
    return math.hypot(a[0] - b[0], a[1] - b[1])


def _is_open_palm(lms_xy: List[Tuple[float, float]]) -> bool:
    """Detect an open hand (4 fingers extended + thumb away from palm)."""
    if len(lms_xy) < 21:
        return False
    wrist = lms_xy[0]
    middle_mcp = lms_xy[9]
    palm_ref = max(0.02, _dist2d(wrist, middle_mcp))

    finger_pairs = ((8, 6), (12, 10), (16, 14), (20, 18))
    extended = 0
    for tip_idx, pip_idx in finger_pairs:
        d_tip = _dist2d(wrist, lms_xy[tip_idx])
        d_pip = _dist2d(wrist, lms_xy[pip_idx])
        if d_tip > d_pip * 1.05 and d_tip > palm_ref * 1.15:
            extended += 1

    thumb_out = _dist2d(lms_xy[4], lms_xy[17]) > palm_ref * 0.72
    return extended >= 4 and thumb_out


def _is_closed_fist(lms_xy: List[Tuple[float, float]]) -> bool:
    """Detect a clenched fist (4 fingers curled toward palm + thumb tucked in)."""
    if len(lms_xy) < 21 or _is_open_palm(lms_xy):
        return False
    wrist = lms_xy[0]
    middle_mcp = lms_xy[9]
    palm_ref = max(0.02, _dist2d(wrist, middle_mcp))

    finger_triples = ((8, 6, 5), (12, 10, 9), (16, 14, 13), (20, 18, 17))
    curled = 0
    for tip_idx, pip_idx, mcp_idx in finger_triples:
        d_tip = _dist2d(wrist, lms_xy[tip_idx])
        d_pip = _dist2d(wrist, lms_xy[pip_idx])
        d_mcp_tip = _dist2d(lms_xy[mcp_idx], lms_xy[tip_idx])
        if d_tip <= d_pip * 1.05 or d_mcp_tip <= palm_ref * 0.65:
            curled += 1

    thumb_in = (
        _dist2d(lms_xy[4], lms_xy[9]) < palm_ref * 0.95
        or _dist2d(lms_xy[4], lms_xy[17]) < palm_ref * 1.10
        or _dist2d(lms_xy[4], lms_xy[6]) < palm_ref * 0.72
    )
    return curled >= 4 and thumb_in


def _extract_hands(result, mirror: bool) -> List[Dict]:
    hands: List[Dict] = []
    if not result or not result.hand_landmarks:
        return hands

    for idx, landmarks in enumerate(result.hand_landmarks):
        raw_side = "Right"
        score = 0.0
        if result.handedness and idx < len(result.handedness) and len(result.handedness[idx]) > 0:
            cat = result.handedness[idx][0]
            raw_side = getattr(cat, "category_name", "Right") or "Right"
            score = float(getattr(cat, "score", 0.0))

        # Mirroring swaps apparent Left/Right for MediaPipe's hand classifier.
        if mirror:
            side = "Left" if raw_side.lower().startswith("right") else "Right"
        else:
            side = "Left" if raw_side.lower().startswith("left") else "Right"

        # Convert MediaPipe top-down Y [0..1] into Unity bottom-up Y [0..1].
        lms_out: List[List[float]] = []
        lms_xy: List[Tuple[float, float]] = []
        for lm in landmarks:
            x = float(max(0.0, min(1.0, lm.x)))
            y = float(max(0.0, min(1.0, 1.0 - lm.y)))
            z = float(lm.z)
            lms_out.append([round(x, 4), round(y, 4), round(z, 4)])
            lms_xy.append((x, y))

        palm_len = _dist2d(lms_xy[0], lms_xy[9])
        palm_width = _dist2d(lms_xy[5], lms_xy[17])
        palm_size = 0.65 * palm_len + 0.35 * palm_width
        cx = (lms_xy[0][0] + lms_xy[5][0] + lms_xy[9][0] + lms_xy[13][0] + lms_xy[17][0]) * 0.2
        cy = (lms_xy[0][1] + lms_xy[5][1] + lms_xy[9][1] + lms_xy[13][1] + lms_xy[17][1]) * 0.2

        hands.append(
            {
                "side": side,
                "score": round(score, 3),
                "open_palm": _is_open_palm(lms_xy),
                "closed_fist": _is_closed_fist(lms_xy),
                "palm_size": round(palm_size, 4),
                "palm_center": [round(cx, 4), round(cy, 4)],
                "landmarks": lms_out,
            }
        )

    # Disambiguate if MediaPipe ever emits identical handedness labels in one frame.
    # Mirrored preview puts physical Left on left (smaller x); unmirrored puts physical Left on right (larger x).
    if len(hands) == 2 and hands[0]["side"] == hands[1]["side"]:
        hands.sort(key=lambda h: h["palm_center"][0], reverse=(not mirror))
        hands[0]["side"] = "Left"
        hands[1]["side"] = "Right"

    return hands


def _build_packet(payload: Dict, jpg_bytes: bytes) -> bytes:
    json_bytes = json.dumps(payload, separators=(",", ":")).encode("utf-8")
    return struct.pack("<II", len(json_bytes), len(jpg_bytes)) + json_bytes + jpg_bytes


def _watch_stdin(
    stop_event: threading.Event,
    mirror_event: threading.Event,
    quiz_event: threading.Event,
    reset_head_event: threading.Event,
) -> None:
    """Handle parent commands ('QUIT', 'MIRROR 0/1', 'QUIZ 0/1') and exit automatically if stdin closes."""
    try:
        while not stop_event.is_set():
            line = sys.stdin.readline()
            if not line:
                stop_event.set()
                break
            cmd = line.strip().upper()
            if cmd == "QUIT":
                stop_event.set()
                break
            if cmd == "MIRROR 1":
                mirror_event.set()
                reset_head_event.set()
            elif cmd == "MIRROR 0":
                mirror_event.clear()
                reset_head_event.set()
            elif cmd == "QUIZ 1":
                quiz_event.set()
                reset_head_event.set()
            elif cmd == "QUIZ 0":
                quiz_event.clear()
                reset_head_event.set()
    except Exception:
        stop_event.set()


def run_server(args: argparse.Namespace) -> int:
    model_path = os.path.abspath(args.model)
    if not os.path.exists(model_path):
        sys.stderr.write(f"Missing hand_landmarker model: {model_path}\n")
        return 2

    stop_event = threading.Event()
    mirror_event = threading.Event()
    if args.mirror:
        mirror_event.set()
    quiz_event = threading.Event()
    reset_head_event = threading.Event()
    if args.watch_stdin:
        t = threading.Thread(
            target=_watch_stdin,
            args=(stop_event, mirror_event, quiz_event, reset_head_event),
            daemon=True,
        )
        t.start()

    options = mp_vision.HandLandmarkerOptions(
        base_options=mp_python.BaseOptions(model_asset_path=model_path),
        running_mode=mp_vision.RunningMode.VIDEO,
        num_hands=2,
        min_hand_detection_confidence=0.45,
        min_hand_presence_confidence=0.45,
        min_tracking_confidence=0.45,
    )
    landmarker = mp_vision.HandLandmarker.create_from_options(options)
    head_tracker = _HeadTiltTracker()

    server = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    server.bind(("127.0.0.1", args.port))
    server.listen(2)
    server.settimeout(0.5)

    cap: Optional[cv2.VideoCapture] = None
    if not args.no_camera:
        backend = cv2.CAP_DSHOW if os.name == "nt" else cv2.CAP_ANY
        cap = cv2.VideoCapture(args.camera, backend)
        if not cap.isOpened():
            cap.release()
            cap = cv2.VideoCapture(args.camera)
        if cap.isOpened():
            cap.set(cv2.CAP_PROP_FRAME_WIDTH, args.width)
            cap.set(cv2.CAP_PROP_FRAME_HEIGHT, args.height)
            cap.set(cv2.CAP_PROP_FPS, args.fps)
            cap.set(cv2.CAP_PROP_BUFFERSIZE, 1)

    print(f"AR_HAND_TRACKER_READY port={args.port} cam_ok={bool(cap and cap.isOpened())}", flush=True)

    client: Optional[socket.socket] = None
    seq = 0
    last_ts_ms = 0
    fps_ema = float(args.fps)
    prev_tick = time.perf_counter()
    target_dt = 1.0 / max(10.0, float(args.fps))

    try:
        while not stop_event.is_set():
            if client is None:
                try:
                    conn, _ = server.accept()
                    conn.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
                    conn.settimeout(1.0)
                    client = conn
                except socket.timeout:
                    continue

            loop_start = time.perf_counter()
            seq += 1

            cam_ok = False
            hands: List[Dict] = []
            head: Dict = {"ok": False, "x": 0.5, "y": 0.5, "tilt": 0.0}
            jpg_bytes = b""
            out_w = args.preview_width
            out_h = args.preview_height
            is_mirrored = mirror_event.is_set()
            if reset_head_event.is_set():
                reset_head_event.clear()
                head_tracker.reset()

            if cap is not None and cap.isOpened():
                ok, frame = cap.read()
                if ok and frame is not None:
                    cam_ok = True
                    if is_mirrored:
                        frame = cv2.flip(frame, 1)

                    # Center-crop/resize cleanly to target preview aspect (e.g. 16:9).
                    fh, fw = frame.shape[:2]
                    target_aspect = out_w / float(max(1, out_h))
                    src_aspect = fw / float(max(1, fh))
                    if src_aspect > target_aspect + 0.02:
                        new_w = int(fh * target_aspect)
                        x0 = max(0, (fw - new_w) // 2)
                        frame = frame[:, x0 : x0 + new_w]
                    elif src_aspect < target_aspect - 0.02:
                        new_h = int(fw / target_aspect)
                        y0 = max(0, (fh - new_h) // 2)
                        frame = frame[y0 : y0 + new_h, :]

                    preview = cv2.resize(frame, (out_w, out_h), interpolation=cv2.INTER_LINEAR)
                    rgb = cv2.cvtColor(preview, cv2.COLOR_BGR2RGB)
                    mp_img = mp.Image(image_format=mp.ImageFormat.SRGB, data=rgb)

                    ts_ms = max(last_ts_ms + 1, int(time.perf_counter() * 1000.0))
                    last_ts_ms = ts_ms
                    res = landmarker.detect_for_video(mp_img, ts_ms)
                    hands = _extract_hands(res, mirror=is_mirrored)
                    if quiz_event.is_set():
                        head = head_tracker.process(preview)

                    ok_jpg, enc = cv2.imencode(
                        ".jpg", preview, [int(cv2.IMWRITE_JPEG_QUALITY), int(args.jpeg_quality)]
                    )
                    if ok_jpg:
                        jpg_bytes = enc.tobytes()

            now = time.perf_counter()
            dt = max(1e-4, now - prev_tick)
            prev_tick = now
            fps_ema = fps_ema * 0.85 + (1.0 / dt) * 0.15

            payload = {
                "seq": seq,
                "ts_ms": int(time.time() * 1000.0),
                "cam_ok": cam_ok,
                "cam_w": out_w,
                "cam_h": out_h,
                "fps": round(fps_ema, 1),
                "mirror": is_mirrored,
                "head": head,
                "hands": hands,
            }

            packet = _build_packet(payload, jpg_bytes)
            try:
                client.sendall(packet)
            except OSError:
                try:
                    client.close()
                except OSError:
                    pass
                client = None
                continue

            if not cam_ok:
                time.sleep(0.15)
            else:
                spent = time.perf_counter() - loop_start
                remain = target_dt - spent
                if remain > 0.001:
                    time.sleep(remain)
    finally:
        if client is not None:
            try:
                client.close()
            except OSError:
                pass
        server.close()
        if cap is not None:
            cap.release()
        landmarker.close()
    return 0


def main() -> int:
    base_dir = os.path.dirname(os.path.abspath(__file__))
    default_model = os.path.join(base_dir, "models", "hand_landmarker.task")

    parser = argparse.ArgumentParser(description="Local MediaPipe Hands TCP bridge for Unity AR mode.")
    parser.add_argument("--port", type=int, default=5057)
    parser.add_argument("--camera", type=int, default=0)
    parser.add_argument("--width", type=int, default=640)
    parser.add_argument("--height", type=int, default=480)
    parser.add_argument("--preview-width", type=int, default=480)
    parser.add_argument("--preview-height", type=int, default=270)
    parser.add_argument("--fps", type=int, default=30)
    parser.add_argument("--jpeg-quality", type=int, default=68)
    parser.add_argument("--mirror", type=int, default=1)
    parser.add_argument("--watch-stdin", action="store_true")
    parser.add_argument("--no-camera", action="store_true")
    parser.add_argument("--model", type=str, default=default_model)
    args = parser.parse_args()
    return run_server(args)


if __name__ == "__main__":
    sys.exit(main())
