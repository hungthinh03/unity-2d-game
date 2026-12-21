# Đi Tìm Woody

Game platformer 2D được phát triển bằng Unity. Người chơi điều khiển nhân vật đi qua 5 màn chơi, thu thập xu vàng, tiêu diệt kẻ địch, vượt chướng ngại vật và tìm các đồng xu bí mật để hoàn thành hành trình tìm Woody.

## Tính năng

- 5 màn chơi, chọn từ bản đồ thế giới ("Chọn ải")
- Thu thập xu vàng để tính điểm, tiêu diệt kẻ địch, vượt qua chướng ngại vật
- Xu bí mật ẩn trong màn chơi
- Cơ chế công tắc rune: phải kích hoạt theo đúng thứ tự để mở cổng
- Thang máy thời gian, cầu rễ trôi, khu vực băng tuyết, đỉnh núi có chiến đấu
- Chế độ AR (`LV_AR_SnowDragon`): điều khiển bằng cử chỉ tay và đầu, có câu đố trên tường và boss rồng lửa
- Bảng xếp hạng và hộp thư qua Adafruit IO (MQTT)

## Các màn chơi

| Màn | Tên | Nội dung chính |
|-----|-----|----------------|
| 1 | Làng Ven Vịnh | Khám phá làng, đến cột đá, tìm 3 xu bí mật |
| 2 | Cầu rễ trôi | Vượt cầu rễ bị hỏng, sử dụng thang máy thời gian |
| 3 | Cổ tự hai ấn | Tàn tích rêu phong, kích hoạt hai công tắc rune theo thứ tự |
| 4 | Đèo băng xanh | Đường băng im lặng, chọn điểm đáp an toàn giữa các bụi gai |
| 5 | Đỉnh ấn cổ | Đỉnh núi cuối cùng, chiến đấu, thang máy và hai cổng rune |

## Cấu trúc thư mục

```
.
├── Assets/              # Scene, script, sprite, âm thanh, prefab
├── Packages/            # Unity packages
├── ProjectSettings/     # Cấu hình dự án Unity
└── builds/
    └── mobile/
        └── android/     # Bản build Android, đã bổ sung UI điều khiển cảm ứng
```

## Yêu cầu

- Unity 6000.5.8f1
- Android SDK/NDK nếu muốn build APK
- Kết nối internet nếu muốn dùng bảng xếp hạng và hộp thư (Adafruit IO)
- Webcam nếu muốn dùng chế độ AR

## Cách chạy

### Trên máy tính (Unity Editor)

1. Clone repo về máy.
2. Mở Unity Hub, chọn **Add** và chọn thư mục gốc của repo.
3. Mở dự án và nhấn Chạy.

### Trên Android

1. Chọn **File > Build Profiles** (hoặc Build Settings).
2. Nhấn **Build And Run** để tạo file apk có thể chạy được trên điện thoại.

## Cấu hình Adafruit IO

Bảng xếp hạng và hộp thư dùng Adafruit IO qua MQTT. Trước khi chạy, cần thêm thông tin tài khoản, ví dụ:

```
AIO_USERNAME = "your_username"
AIO_KEY      = "your_key"
```

## Công nghệ sử dụng

- Unity (2D)
- C#
- MediaPipe (nhận diện cử chỉ tay và đầu cho chế độ AR)
- Adafruit IO qua MQTT (bảng xếp hạng, hộp thư)
