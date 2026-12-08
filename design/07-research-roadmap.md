# Phần 7 — Lộ trình nghiên cứu & phát triển cho solo dev *(phần suy luận)*

> Chương này được suy luận từ yêu cầu "lộ trình nghiên cứu hoàn chỉnh, thực tế cho solo dev".
> Nếu bạn có ý định khác cho Phần 7, báo lại để viết lại.

Mục tiêu: biến 6 chương thiết kế thành **lịch nghiên cứu có timebox**, milestone có tiêu chí "done",
và bộ lọc rủi ro để không đốt 12 tháng vào thứ không cần.

---

## 1. Nguyên tắc làm việc của lộ trình

1. **Spike trước, hệ thống sau** — mọi kỹ thuật lạ (DOF giả, streaming, pinch zoom) đều có spike
   3–7 ngày với **tiêu chí đạt đo được**, không "nghiên cứu vô hạn".
2. **Vertical slice trước, content sau** — 1 cảnh đẹp + 2 nhân vật + camera hay hơn 10 vùng dở.
3. **Mỗi tuần có thứ cầm/touch được** — video 15 giây > 10 trang ghi chú.
4. **Decision log bắt buộc** (ADR, §6) — solo dev hay quên "vì sao đã quyết".
5. **Scope là hợp đồng** — việc ngoài phạm vi milestone = issue vào backlog, không làm ngay.

---

## 2. Bảng nghiên cứu (research spikes)

| ID | Chủ đề | Câu hỏi cần trả lời | Timebox | Tiêu chí đạt | Tài liệu |
|---|---|---|---|---|---|
| **R1** | Pixel-perfect & SubViewport | Scale nguyên số + snap 4 lớp có hết nhòe khi zoom 0.5–4×? | 3 ngày | Bài test đường chéo (Phần 3 §4.3) qua trên 2 máy | [01](01-art-lighting.md) §1, [03](03-world-camera.md) §4 |
| **R2** | 2D lighting + normal map | 6 đèn + normal map có giữ 60 fps ở tier Trung? | 4 ngày | Scene postcard: 60 fps Snapdragon 6xx | [01](01-art-lighting.md) §3 |
| **R3** | "The Last Night" mức B | Cảm giác 2D-in-depth đạt chưa với blur nửa res + hạt + emission? | 5–7 ngày | Video so sánh side-by-side được duyệt bằng mắt | [01](01-art-lighting.md) §4 |
| **R4** | Chunk streaming | Chạy xuyên 4×4 chunk không giật? Entity LOD đủ rẻ? | 5 ngày | 0 frame > 50 ms khi chạy xuyên vùng | [03](03-world-camera.md) §2 |
| **R5** | Camera cảm ứng | Pinch/vuốt/double-tap có "đã tay"? Xung đột UI? | 3 ngày | Test 5 người (kể cả người không chơi game) không hỏi cách dùng | [03](03-world-camera.md) §4 |
| **R6** | Data & Save | Thêm 50 vật phẩm không sửa code? Save migrate chạy? | 4 ngày | Bài test §7 [Phần 4](04-gameplay-data-driven.md) qua CI | [04](04-gameplay-data-driven.md) |
| **R7** | UI đa tỷ lệ | 3 tỷ lệ màn hình không vỡ? Đúng 48 dp? | 3 ngày | Checklist [Phần 2](02-character-ui.md) §4.3 trên 3 máy | [02](02-character-ui.md) |
| **R8** | CI/CD Android | Push → APK trong ≤ 15 phút? Tag → Release? | 2 ngày | 1 commit thử, 1 tag thử thành công | [06](06-github-pipeline.md) |
| **R9** | Benchmark & tier | Auto-detect tier đúng ≥ 80% trong 5 máy test? | 3 ngày | Bảng baseline 3 tier có số liệu | [05](05-performance-android.md) |
| **R10** | VFX pipeline pixelfx | `--sheet` → Godot SpriteFrames mượt? Palette theo hệ ổn? | 2 ngày | 10 effect import, đổi palette không cần vẽ lại | [01](01-art-lighting.md) §8 |

Tổng nghiên cứu thuần: **≈ 6–7 tuần** rải trong M0–M1, xen kẽ với dựng nội dung.

---

## 3. Milestone (lộ trình ~10–12 tháng cho solo dev)

### M0 — Hạ tầng & spike (tuần 1–6)
- **Mục tiêu**: mọi "công nghệ lõi" chứng minh được, repo + CI chạy.
- Gồm: R1, R2, R4, R5, R8, R9 spike; skeleton repo (Phần 6); 2 sprite nhân vật tĩnh (Phần 2).
- **Done khi**: video postcard scene (mức A/B) 60 fps trên máy Trung + APK CI cài được.

### M1 — Vertical slice: "Thị trấn mùa thu" (tuần 7–14)
- **Mục tiêu**: 1 cảnh hoàn chỉnh — đẹp, sống động, có nhân vật, có UI.
- Gồm: postcard scene đủ chi tiết động + time-of-day 5 keyframe + 4 mùa; Character Sheet 3 tab
  hoàn chỉnh; camera tự do hoàn chỉnh; 10 VFX pixelfx; R3, R6, R7.
- **Done khi**: người lạ chơi 10 phút và nói được "game tu tiên, đang là mùa thu, chiều tà".

### M2 — Core loop & 2 vùng đất (tuần 15–26)
- **Mục tiêu**: vòng lặp ngắn–trung chạy thật (Phần 4 §1).
- Gồm: Sơn Môn + Linh Điền (2 chunk region hoàn chỉnh); cảnh giới Phàm→Luyện Khí→Trúc Cơ +
  đột phá + mini độ kiếp; combat cơ bản (nam kiếm, nữ thuật); luyện đan 6 công pháp; loot; save/load;
  ngự kiếm cơ bản; weather 3 preset.
- **Done khi**: chơi 2 giờ không cần content mới, đột phá Trúc Cơ thành công với độ kiếp.

### M3 — Nội dung & bản sắc (tuần 27–38)
- **Mục tiêu**: thế giới đủ rộng và có chuyện.
- Gồm: Trúc Lâm Hải + Huyền Cốc; 1 bí cảnh; tông môn + nhân quả; 20 nhiệm vụ; boss thế giới 1 con;
  bảng hiệu ứng đầy đủ (đan lò, ngũ hành VFX); balan pass hiệu năng cuối.

### M4 — Beta & phát hành (tuần 39–48)
- **Mục tiêu**: polish, ổn định, ra mắt.
- Gồm: Cấm Địa + cảnh phi thăng/độ kiếp cuối; onboarding 30 phút; Play Closed Testing; fix list;
  trailer cắt từ postcard scene + VFX; Early Access.

> **Sự thật của solo dev**: phạm vi mỗi milestone trên có thể phải giảm 20–30% khi bắt tay vào.
> Cắt theo thứ tự: số lượng vùng → số nhiệm vụ → số công pháp; **không cắt** camera, hiệu năng,
> save, và 1 cảnh đầu tiên đạt chất lượng.

---

## 4. Nhịp tuần (cadence)

| Ngày | Việc |
|---|---|
| Thứ 2 | Chốt 3 việc tuần trên board; xem benchmark nếu tuần có build |
| Thứ 3–5 | Deep work (2 khối 90 phút/ngày cho việc khó nhất) |
| Thứ 6 | **Ship**: tag `v0.x.y` + GIF/video 15 giây + cập nhật decision log |
| Thứ 7 | Nghiên cứu nhẹ / vẽ art / chơi tham khảo (có ghi chú) |
| CN | Nghỉ (hoặc "playtest cho người thân" — coi như QA) |

Quy tắc chống burnout: **1 ngày không màn hình mỗi tuần**, milestone nào cũng có 1 tuần đệm.

---

## 5. Risk register

| # | Rủi ro | Xác suất | Tác động | Cách giảm |
|---|---|---|---|---|
| 1 | Scope creep (thêm hệ thống khi chưa đủ sâu) | Cao | Cao | Nguyên tắc §1.5 [README](README.md); mọi việc mới = backlog, không làm trong milestone |
| 2 | Nghệ thuật là nút cổ chai (art 1 tay) | Cao | Cao | Kỷ luật palette + tile module (Phần 1 §7); dùng asset tạm có giấy phép (Kenney, OpenGameArt) khi prototype |
| 3 | Hiệu năng Android không đạt | Trung | Cao | Ngân sách [Phần 5](05-performance-android.md) đo hằng tuần; tier Thấp là ràng buộc thiết kế |
| 4 | Cám dỗ mode 3D (mức C "The Last Night") | Trung | Trung | Chỉ đánh giá lại ở M2 với bằng chứng fps (decision log); mặc định là không |
| 5 | Save hỏng / migrate đau | Trung | Cao | Schema version từ ngày đầu + CI test migrate (Phần 4 §6) |
| 6 | Nội dung JSON lỗi id khi thêm hàng loạt | Trung | Thấp | `validate_content.gd` trong CI — fail sớm |
| 7 | Burnout solo dev | Trung | Cao | Cadence §4; milestone có đệm; cắt phạm vi thay vì tăng giờ |
| 8 | Engine update phá API (4.x) | Thấp | Trung | Ghim phiên bản Godot trong CI (`barichello/godot-ci:<ver>`); nâng cấp có chủ đích 1 lần/năm |

---

## 6. Mẫu ADR (decision log)

```markdown
## ADR-007 — Không dùng DOF 3D thật, dùng blur nửa phân giải
- Ngày: 2026-12-20 · Milestone: M0
- Bối cảnh: Muốn chất Octopath (DOF) trên Android.
- Quyết định: DOF = blur SubViewport nửa res + depth haze theo tầng (Phần 1 §3.3).
- Lý do: DOF 3D cần depth pass — GPU mobile không đủ ngân sách 16,6 ms.
- Hệ quả: mất DOF "bokeh thật" ở cận cảnh; tier Cao có tilt-shift bù cảm xúc.
- Xem lại khi: spike R3 mức C chứng minh máy Trung chạy ≥ 45 fps.
```

Lưu ở `docs/DECISIONS.md`, đánh số tăng dần, mỗi ADR ≤ 10 dòng.

---

## 7. Bảng theo dõi nghiên cứu (copy vào bảng tính)

| Spike | Trạng thái | Kết quả | Số liệu | Quyết định | Ngày |
|---|---|---|---|---|---|
| R1 pixel-perfect | ☐ Chưa / 🟡 Đang / ✅ Xong / ❌ Fail | | fps / ms | | |
| R2 2D lighting | | | fps máy Trung | | |
| ... | | | | | |

Spike **fail cũng là kết quả**: ghi lại con số, đổi quyết định thiết kế, không lặp lại.

---

## 8. Hành động kế tiếp (tuần này)

1. Tạo `docs/DECISIONS.md` + bảng theo dõi §7 (15 phút).
2. Chạy **R1 + R8** song song (3 ngày + 2 ngày) — hai spike này mở khóa mọi thứ khác.
3. Lên board GitHub 4 cột + milestone M0 theo §3; dán 10 dòng đầu tiên của bảng spike vào Issues.
4. Đặt lịch nhắc: thứ 6 hằng tuần = ship + GIF (§4).
