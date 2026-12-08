# 🧪 KẾ HOẠCH TEST — Tu Tiên Pixel Demo

> **Cách gửi lỗi:** chụp ảnh màn hình + cho biết **số bước** (VD: "C3 lỗi") + mô tả ngắn
> (đang làm gì, mong thấy gì, thực tế thấy gì). Gửi nguyên ảnh là được, AI sẽ sửa và nâng cấp tiếp.

---

## 0. Lấy bản test

### A. APK cho Android (khuyên dùng)
1. **Bản build sẵn (08/12/2026):** mở
   https://github.com/theanh2k1085-design/pixelfx/actions/runs/47984434962
   → mục **Artifacts** → tải **`tutien-apk`** (APK debug ~64 MB).
   *(Artifact tự hết hạn sau ~90 ngày — hết hạn thì làm bước 2.)*
2. Tự build lại: **Actions** → workflow **game-build** → **Run workflow** → chờ job `build-android` xanh (~2 phút) → tải artifact `tutien-apk` trong run đó.
3. Cài APK trên máy (Bật *Cài app không rõ nguồn gốc* cho trình duyệt/trình quản lý file).
   - Game **nằm ngang**, cảm ứng đầy đủ. Máy tầm thấp vẫn chơi được (tự hạ đồ hoạ nếu FPS thấp).

### B. Chạy trên máy tính
1. Tải **Godot 4.4+** (godotengine.org) → *Import* → chọn file `game/project.godot` trong repo.
2. Bấm **Play (F5)** — màn hình tiêu đề hiện ra.
3. Điều khiển bàn phím: WASD/mũi tên · J chém · K kỹ năng · E/R tương tác · F7 độ kiếp ·
   F5/F9 lưu/tải · T thời tiết · Esc tạm dừng. Chuột: kéo = ngắm cảnh, cuộn = zoom.

---

## Checklist test (chụp ảnh nếu thấy lỗi)

### A. Khởi động & Menu
- [ ] **A1** Mở game → màn hình tiêu đề "TU TIÊN" + vòng rune quay, nhạc/nhẹ nhàng nền.
- [ ] **A2** Nút *Tiếp tục* mờ khi chưa có save; sáng sau khi đã lưu.
- [ ] **A3** *Chơi mới* → vào game, toast hướng dẫn 3 lần hiện dần.

### B. Di chuyển & Camera
- [ ] **B1** D-pad ảo / WASD đi 4 hướng, nhân vật đổi hướng + nhịp nhàng.
- [ ] **B2** Vuốt 1 ngón kéo camera tự do; nút ⌂ quay về nhân vật.
- [ ] **B3** Chụm 2 ngón (cuộn chuột) zoom 0.5×–4×, ảnh **không nhòe/mờ**.
- [ ] **B4** Đồi xa + mây trôi + mặt trời/mặt trăng đổi theo giờ.

### C. Chiến đấu
- [ ] **C1** Gặp Yêu Xà/Linh Thỏ/Hắc Phong Lang — chúng đi lang thang, đuổi hoặc chạy.
- [ ] **C2** Chém (J/nút ⚔) trúng quái: số bay lên, quái flash, có crit cam "!".
- [ ] **C3** Kiếm Quang (K/⚡): quét hình nón, hồi chiêu đếm ngược trên nút.
- [ ] **C4** Quái **ánh cam 0.35s** trước khi cắn → né kịp thì không mất máu.
- [ ] **C5** Quái chết → poof + rơi đồ nhấp nháy, nhặt tự động khi tới gần.
- [ ] **C6** Thanh Khí huyết giảm khi bị cắn; hết máu → về làng + toast.
- [ ] **C7** Tiểu Nguyệt đi theo, thỉnh thoảng nói thoại, chém giúp quái gần.

### D. Nhiệm vụ & Thành tựu
- [ ] **D1** Tracker nhiệm vụ góc trái-trên (sau thanh HP/tu vi).
- [ ] **D2** Chạm tracker → nhật ký nhiệm vụ đủ 10 quest + thưởng.
- [ ] **D3** Nhặt 3 Linh Thạch → quest "Tích lũy Linh Thạch" tăng 3/6.
- [ ] **D4** Hạ quái → quest kill tăng; xong quest → toast + thưởng tự vào túi.
- [ ] **D5** Nút 🏆 → sổ thành tựu; mở khoá → toast "🏆 …" + tiếng.

### E. Hoạt động làng
- [ ] **E1** Lò 🔥 trước nhà (E/chạm) → nấu 3 vòng canh lửa → nhận Phục Linh Đan.
- [ ] **E2** Người nón lá 🛒 (R/chạm) → mua/bán bằng Linh Thạch, giá đúng items.
- [ ] **E3** Bờ sông 🎣 (E/chạm) → giật cần 2 vòng → được cá.
- [ ] **E4** Đá ✨ làng ↔ vùng hoang: dịch chuyển + VFX portal 2 đầu.
- [ ] **E5** Ở vùng hoang gặp **Yêu Xà Vương** (tím, to) → hạ → loot xịn.

### F. Tu luyện & Lưu/Tải
- [ ] **F1** Tu vi đầy → nhãn "⚡SẴN SÀNG ĐỘT PHÁ!" trên thanh tu vi.
- [ ] **F2** F7 độ kiếp: tụ linh giữ nút → né 3 đạo sét (chạm 3 làn) → lên cảnh giới.
- [ ] **F3** Sổ tay (Tab) → *Tu luyện công pháp*: đổi công pháp đúng điều kiện.
- [ ] **F4** F5 lưu → F9 tải: vị trí + túi đồ + nhiệm vụ + thành tựu giữ nguyên.
- [ ] **F5** Sau 60s có toast "💾 Tự động lưu"; menu tiêu đề *Tiếp tục* tải bản mới nhất.

### G. Cài đặt & Hiệu năng
- [ ] **G1** Nút ⚙: âm lượng (nghe tiếng đổi), chất lượng, tốc độ ngày, lưu/tải 3 slot, xoá save.
- [ ] **G2** T bật thời tiết: mưa/đom đóm hiện; mưa → có tiếng mưa + tu vi tăng dần.
- [ ] **G3** Đêm (tăng tốc ngày trong ⚙): trời tối, đèn nhà sáng, quái hung hăng hơn.
- [ ] **G4** Chạy mượt trên máy bạn; nếu FPS thấp có toast "tự hạ đồ hoạ".
- [ ] **G5** Esc/Back Android → menu tạm dừng; Back lần nữa chơi tiếp.

---

## Ghi chú kỹ thuật
- Build test = commit mới nhất của nhánh `arena/0363c852-pixelfx` (CI **game-build** xanh = validate JSON + smoke test toàn bộ script + benchmark headless pass trên Godot 4.4).
- APK là bản **debug** (tự ký keystore debug) — cài được thẳng, không cần Play Store.
- Mọi dữ liệu game nằm trong `game/content/*.json` — góp ý nội dung (thêm quái/đồ/nhiệm vụ) có thể làm bằng JSON.
