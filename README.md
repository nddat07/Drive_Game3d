# DrivingSim3D
Cần Unity 2022.3 LTS.
1. Unity Hub > Add project from disk > chọn thư mục này.
2. Project Settings > Player > Active Input Handling = Both.
3. Mở scene trống bất kỳ, bấm Play.

Phím: W ga, S/Space phanh, A/D lái, giữ Shift (côn) + E/Q lên/xuống số (Q từ N về R khi xe đứng), V đổi góc nhìn, Esc tạm dừng/kết quả.

Thư mục Assets/_Project/Scripts: Core (khởi tạo, điểm), World (bản đồ), Vehicle (xe người chơi), Traffic (NPC), UI (HUD, cảnh báo).

## Chạy nhanh trên Windows
Cài Unity 2022.3 LTS (kèm Windows Build Support) qua Unity Hub và đăng nhập kích hoạt license, rồi bấm đúp BUILD_GAME.bat. File game nằm ở Build/DrivingSim3D.exe (giữ nguyên cả thư mục Build khi chép đi).
Muốn bật AI Python thì cài Python 3 (không cần thư viện ngoài).
