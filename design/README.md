# Thiết kế kỹ thuật — Game tu tiên Pixel Art / HD-2D trên Godot 4 (Android)

Bộ tài liệu thiết kế cho tựa game **tu tiên (xianxia) thế giới mở, pixel art / HD-2D**, chạy trên
**Godot Engine 4** và tối ưu cho **Android**, phát triển theo mô hình **solo dev + GitHub**.

> **Ghi chú phạm vi:** Tin nhắn đề cập "7 phần" nhưng chỉ liệt kê đầy đủ 4 phần (Thẩm mỹ & ánh sáng,
> Nhân vật & UI, Thế giới mở & camera, Gameplay & Data-Driven). Ba phần còn lại được suy luận trực
> tiếp từ chính phần mở đầu của yêu cầu — *tối ưu Android*, *quản lý/build/phát hành qua GitHub*,
> *lộ trình nghiên cứu hoàn chỉnh* — thành **Phần 5, 6, 7**. Nếu 3 phần gốc khác dự kiến, báo lại
> để viết lại đúng ý.

---

## Thông số nhanh (đề xuất, có thể điều chỉnh)

| Hạng mục | Quyết định kỹ thuật |
|---|---|
| Engine | Godot 4.4+ (GDScript, TileMapLayer, CanvasItem lighting) |
| Nền tảng chính | Android 8.0+ (API 26), ngang (landscape), tay cầm tùy chọn |
| Mục tiêu hiệu năng | 60 fps máy tầm trung · 30 fps máy yếu · 16,6 ms khung |
| Độ phân giải ảo | 640×360 pixel art, scale nguyên số lên màn hình thật (pixel-perfect) |
| Tỷ lệ nhân vật | Toàn thân ≈ 2× chiều cao đầu (chibi tu tiên), sprite 64 px |
| Cỡ ô bản đồ | 32×32 px (nhân vật cao 2 ô) |
| Dữ liệu | JSON + Resource (.tres), ContentDB nạp lúc chạy, Save/Load `user://` |
| VFX | Sản xuất bằng repo **pixelfx** này → export sprite sheet → nhập Godot |
| CI/CD | GitHub Actions → APK debug mỗi PR, AAB khi tag, GitHub Releases |

---

## Mục lục 7 phần

| # | Tài liệu | Nội dung chính |
|---|---|---|
| 1 | [01-art-lighting.md](01-art-lighting.md) | Thẩm mỹ hình ảnh, ánh sáng thời gian thực, chiều sâu HD-2D; đối chiếu Octopath Traveler / The Last Night / LONG GONE; thí nghiệm "The Last Night trên Godot"; cảnh thị trấn theo mùa; tiêu chuẩn nhân vật & cảnh; pipeline bảng màu; VFX từ pixelfx |
| 2 | [02-character-ui.md](02-character-ui.md) | Thiết kế nhân vật nam (kiếm đạo/lôi phong) & nữ (linh thảo/thủy–mộc); bản thông tin nhân vật UI cảm ứng; wireframe; adaptive layout đa tỷ lệ màn hình |
| 3 | [03-world-camera.md](03-world-camera.md) | Thế giới mở liền mạch, vùng địa hình/khí hậu/linh khí; chunk loading & streaming; LOD thực thể; camera tự do chụm/ngón tay, zoom mượt, pixel snapping chống nhòe |
| 4 | [04-gameplay-data-driven.md](04-gameplay-data-driven.md) | Vòng lặp ngắn–trung–dài hạn; cảnh giới & đột phá; linh căn/công pháp; ngự kiếm, pháp bảo, luyện đan; kiến trúc Data-Driven (JSON/Resource) + Save/Load |
| 5 | [05-performance-android.md](05-performance-android.md) *(suy luận)* | Ngân sách khung hình, phân hạng thiết bị, texture/particle/light budget, công cụ profiling, hệ thống cài đặt chất lượng |
| 6 | [06-github-pipeline.md](06-github-pipeline.md) *(suy luận)* | Cấu trúc repo, Git workflow cho solo dev, GitHub Actions build Android, ký bản phát hành, GitHub Releases & phân phối nội bộ |
| 7 | [07-research-roadmap.md](07-research-roadmap.md) *(suy luận)* | Lộ trình nghiên cứu: research spikes có timebox, milestone M0→M4, risk register, nhịp làm việc tuần, tiêu chí "done" |

---

## Trạng thái triển khai

Bản scaffold **chạy được** của thiết kế đã nằm tại [`../game/`](../game/README.md) — project Godot 4
đích danh (Android preset, autoload ContentDB/Save/Quality/TimeOfDay/ChunkManager, camera cảm ứng,
Character Sheet 3 tab, dữ liệu JSON mẫu, CI validate). Mở `game/project.godot` bằng Godot 4.4+ là
chạy ngay; các chương dưới đây là "hợp đồng" để hoàn thiện dần bản scaffold đó.

## Cách đọc & cách dùng

1. **Đọc theo thứ tự 1 → 7** nếu bạn muốn một bức tranh tổng thể; mỗi chương có mục
   **"Hành động kế tiếp"** ở cuối để biến thiết kế thành việc làm ngay.
2. Chương 1–4 là **hợp đồng thiết kế** (design contract): đã chốt thì không đổi tùy hứng — mọi thay
   đổi cần ghi vào decision log (xem [07-research-roadmap.md](07-research-roadmap.md#mẫu-adr)).
3. Chương 5–7 là **hợp đồng vận hành**: giữ cho game chạy được trên máy yếu và giữ cho repo sống
   được trong 12 tháng.
4. Các snippet code là **khung tham chiếu** (reference skeleton) đúng cú pháp Godot 4, dùng để
   scaffold dự án thật ở bước tiếp theo — không phải bản chạy cuối cùng.

## Trụ cột thiết kế (mọi chương đều quy về 5 câu này)

1. **Pixel trước, ánh sáng sau** — nền tảng là pixel art có kỷ luật (bảng màu hẹp, scale nguyên số);
   ánh sáng thời gian thực chỉ *nâng tầm*, không *đè lên* pixel.
2. **HD-2D theo tầng, không theo engine 3D** — chiều sâu đến từ parallax + sương mù + DOF giả lập +
   normal map; chế độ 3D (billboard trong Node3D) chỉ là nâng cấp tùy chọn cho máy mạnh.
3. **Máy yếu là ràng buộc thiết kế, không phải chuyện lo sau** — mọi hiệu ứng đều có phiên bản rẻ
   hơn; chất lượng là slider, không phải yes/no.
4. **Dữ liệu là nội dung** — thêm cảnh giới, công pháp, vật phẩm, vùng đất = thêm file JSON/.tres,
   không sửa code.
5. **Solo dev = phạm vi hẹp, chất lượng sâu** — 2 nhân vật, 1 thế giới đủ bản sắc, hệ thống tu tiên
   có chiều sâu; không đua số lượng.
