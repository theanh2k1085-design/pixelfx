# CHƯƠNG 3 — SỐ LIỆU CÂN BẰNG (nguồn sự thật duy nhất)

> Toàn bộ file này **sinh tự động** từ `tutien/tools/realm-balance.mjs` (6 tham số ở đầu file) và
> mô phỏng bằng Python trong `/tmp` của phiên soạn tài liệu. Muốn đổi cân bằng:
> sửa tham số → chạy `node tutien/tools/realm-balance.mjs` → Unity bấm *Tu Tiên ▸ 1. Import Realm Table*.
> **Không sửa tay** bảng trong chương này (sẽ bị ghi đè) — sửa script.

---

## 3.1. Sáu tham số gốc

| Tham số (trong `realm-balance.mjs` / `CultivationBalance`) | Giá trị | Ý nghĩa |
|---|---:|---|
| `BASE_EXP` (`baseCultivation`) | 120 | Tu vi bậc 1 |
| `EXP_GROWTH` (`cultivationGrowth`) | 1.26 | Tu vi yêu cầu × mỗi bậc |
| `GAIN_GROWTH` (`gainGrowth`) | 1.14 | Tốc độ nền × mỗi bậc |
| `MINOR_STAT` | 1.18 | Chỉ số × mỗi bậc nhỏ |
| `MAJOR_STAT` | 1.55 | Chỉ số × khi qua đại cảnh giới |
| `STONE_GROWTH` | 1.22 | Linh thạch thưởng × mỗi bậc (kinh tế) |

Mọi con số còn lại trong game đều suy ra từ đây. Đây gọi là **single source of truth** —
lý do các game live-service sống lâu không bao giờ rải số liệu rải rác trong 40 file code.

---

## 3.2. Bảng 42 bậc đầy đủ

Cột *Tu vi cần* là để **rời** bậc đó. Cột *Kiếp* là ải lớn phải vượt để **vào đại cảnh giới đó**.

| # | Cảnh giới | Bậc | Tu vi cần | Khí huyết | Linh lực | Công | Phòng | Thần thức | Tốc độ | Tỉ lệ | Kiếp |
|---:|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---|
| 1 | Phàm Nhân | Phàm Nhân | 120 | 180 | 60 | 18 | 6 | 8 | 3.2 | 0.052 | — |
| 2 | Luyện Khí | Tầng 1 | 151 | 279 | 93 | 28 | 9 | 12 | 3.22 | 0.054 | — |
| 3 | Luyện Khí | Tầng 2 | 191 | 329 | 110 | 33 | 11 | 15 | 3.24 | 0.056 | — |
| 4 | Luyện Khí | Tầng 3 | 240 | 388 | 129 | 39 | 13 | 17 | 3.26 | 0.058 | — |
| 5 | Luyện Khí | Tầng 4 | 302 | 458 | 153 | 46 | 15 | 20 | 3.28 | 0.06 | — |
| 6 | Luyện Khí | Tầng 5 | 381 | 541 | 180 | 54 | 18 | 24 | 3.3 | 0.062 | — |
| 7 | Luyện Khí | Tầng 6 | 480 | 638 | 213 | 64 | 21 | 28 | 3.32 | 0.064 | — |
| 8 | Luyện Khí | Tầng 7 | 605 | 753 | 251 | 75 | 25 | 33 | 3.34 | 0.066 | — |
| 9 | Luyện Khí | Tầng 8 | 762 | 889 | 296 | 89 | 30 | 39 | 3.36 | 0.068 | — |
| 10 | Luyện Khí | Tầng 9 | 961 | 1.049 | 350 | 105 | 35 | 47 | 3.38 | 0.07 | — |
| 11 | Trúc Cơ | Sơ kỳ | 1.210 | 1.626 | 542 | 163 | 54 | 72 | 3.4 | 0.072 | TamCuu (90%) |
| 12 | Trúc Cơ | Trung kỳ | 1.525 | 1.918 | 639 | 192 | 64 | 85 | 3.42 | 0.074 | — |
| 13 | Trúc Cơ | Hậu kỳ | 1.921 | 2.263 | 754 | 226 | 75 | 101 | 3.44 | 0.076 | — |
| 14 | Trúc Cơ | Đỉnh phong | 2.421 | 2.671 | 890 | 267 | 89 | 119 | 3.46 | 0.078 | — |
| 15 | Kim Đan | Sơ kỳ | 3.050 | 4.140 | 1.380 | 414 | 138 | 184 | 3.48 | 0.08 | LucCuu (80%) |
| 16 | Kim Đan | Trung kỳ | 3.844 | 4.885 | 1.628 | 488 | 163 | 217 | 3.5 | 0.082 | — |
| 17 | Kim Đan | Hậu kỳ | 4.843 | 5.764 | 1.921 | 576 | 192 | 256 | 3.52 | 0.084 | — |
| 18 | Kim Đan | Đỉnh phong | 6.102 | 6.802 | 2.267 | 680 | 227 | 302 | 3.54 | 0.086 | — |
| 19 | Nguyên Anh | Sơ kỳ | 7.689 | 10.543 | 3.514 | 1.054 | 351 | 469 | 3.56 | 0.088 | LucCuu (70%) |
| 20 | Nguyên Anh | Trung kỳ | 9.688 | 12.440 | 4.147 | 1.244 | 415 | 553 | 3.58 | 0.09 | — |
| 21 | Nguyên Anh | Hậu kỳ | 12.207 | 14.680 | 4.893 | 1.468 | 489 | 652 | 3.6 | 0.092 | — |
| 22 | Nguyên Anh | Đỉnh phong | 15.380 | 17.322 | 5.774 | 1.732 | 577 | 770 | 3.62 | 0.094 | — |
| 23 | Hóa Thần | Sơ kỳ | 19.379 | 26.849 | 8.950 | 2.685 | 895 | 1.193 | 3.64 | 0.096 | CuuCuu (62%) |
| 24 | Hóa Thần | Trung kỳ | 24.418 | 31.682 | 10.561 | 3.168 | 1.056 | 1.408 | 3.66 | 0.098 | — |
| 25 | Hóa Thần | Hậu kỳ | 30.766 | 37.384 | 12.461 | 3.738 | 1.246 | 1.662 | 3.68 | 0.1 | — |
| 26 | Hóa Thần | Đỉnh phong | 38.765 | 44.113 | 14.704 | 4.411 | 1.470 | 1.961 | 3.7 | 0.102 | — |
| 27 | Luyện Hư | Sơ kỳ | 48.844 | 68.376 | 22.792 | 6.838 | 2.279 | 3.039 | 3.72 | 0.104 | CuuCuu (55%) |
| 28 | Luyện Hư | Trung kỳ | 61.544 | 80.684 | 26.895 | 8.068 | 2.689 | 3.586 | 3.74 | 0.106 | — |
| 29 | Luyện Hư | Hậu kỳ | 77.545 | 95.207 | 31.736 | 9.521 | 3.174 | 4.231 | 3.76 | 0.108 | — |
| 30 | Luyện Hư | Đỉnh phong | 97.707 | 112.344 | 37.448 | 11.234 | 3.745 | 4.993 | 3.78 | 0.11 | — |
| 31 | Hợp Thể | Sơ kỳ | 123.111 | 174.133 | 58.044 | 17.413 | 5.804 | 7.739 | 3.8 | 0.112 | CuuCuu (48%) |
| 32 | Hợp Thể | Trung kỳ | 155.120 | 205.477 | 68.492 | 20.548 | 6.849 | 9.132 | 3.82 | 0.114 | — |
| 33 | Hợp Thể | Hậu kỳ | 195.451 | 242.462 | 80.821 | 24.246 | 8.082 | 10.776 | 3.84 | 0.116 | — |
| 34 | Hợp Thể | Đỉnh phong | 246.269 | 286.106 | 95.369 | 28.611 | 9.537 | 12.716 | 3.86 | 0.118 | — |
| 35 | Đại Thừa | Sơ kỳ | 310.299 | 443.464 | 147.821 | 44.346 | 14.782 | 19.710 | 3.88 | 0.12 | CuuCuu (42%) |
| 36 | Đại Thừa | Trung kỳ | 390.976 | 523.287 | 174.429 | 52.329 | 17.443 | 23.257 | 3.9 | 0.122 | — |
| 37 | Đại Thừa | Hậu kỳ | 492.630 | 617.479 | 205.826 | 61.748 | 20.583 | 27.444 | 3.92 | 0.124 | — |
| 38 | Đại Thừa | Đỉnh phong | 620.714 | 728.625 | 242.875 | 72.863 | 24.288 | 32.383 | 3.94 | 0.126 | — |
| 39 | Độ Kiếp | Sơ kỳ | 782.099 | 1.129.369 | 376.456 | 112.937 | 37.646 | 50.194 | 3.96 | 0.128 | CuuCuu (36%) |
| 40 | Độ Kiếp | Trung kỳ | 985.445 | 1.332.656 | 444.219 | 133.266 | 44.422 | 59.229 | 3.98 | 0.13 | — |
| 41 | Độ Kiếp | Hậu kỳ | 1.241.661 | 1.572.534 | 524.178 | 157.253 | 52.418 | 69.890 | 4 | 0.132 | — |
| 42 | Độ Kiếp | Đỉnh phong | 1.564.493 | 1.855.590 | 618.530 | 185.559 | 61.853 | 82.471 | 4.02 | 0.134 | — |


---

## 3.3. Mô phỏng chuỗi Lôi Kiếp — kiểm chứng độ khó

Công thức sát thương: `BoltFraction(i) = 0.12 × 1.30^i` (% máu tối đa), giảm trừ tối đa 60%
(`guardianTreasureReduction = 0.15` × số pháp bảo + `formationReduction = 0.20`).

Giả định người chơi **chuẩn bị trung bình** (3 pháp bảo hộ thân, có trận pháp, 2 đan hồi 30% HP):

| Loại kiếp | Tổng % máu (gốc) | Sau trần giảm 60% | 3 pháp bảo hộ thân (−80% đạo mạnh nhất) | Sau thêm 2 đan hồi 30% | Đánh giá |
|---|---:|---:|---:|---:|---|
| Tam Cửu (3 đạo) | 48% | 19% | **3.8%** | dư 56% | Rất an toàn — đúng vai "cửa đầu tiên" |
| Lục Cửu (6 đạo) | 153% | 61% | **27.6%** | dư 32% | Căng vừa; không có pháp bảo ⇒ 61% máu = chết nếu đang yếu |
| Cửu Cửu (9 đạo) | 384% | 154% | **79.7%** | **còn thiếu 19.7%** | **Bắt buộc** đủ 3 pháp bảo + trận pháp + đan + Đạo Tâm |

**Đọc bảng này thế nào?** Đây là *thiết kế có chủ đích*:

- Tam Cửu: 90% tỉ lệ cơ sở + chỉ còn ~3.8% máu phải chịu ⇒ **gần như chắc chắn qua**.
  Người chơi mới cần cảm giác "lần độ kiếp đầu tiên thật đã". Game không mất người chơi ở cửa đầu.
- Lục Cửu: **bài kiểm tra build**. Không có pháp bảo hộ thân ⇒ chịu 61% máu; đang yếu (sau bí cảnh)
  là chết. Có 3 pháp bảo ⇒ còn 27.6% ⇒ sống thoải mái.
- Cửu Cửu: **bài kiểm tra tổng lực**. Ngay cả khi chuẩn bị "đủ" (3 pháp bảo + trận pháp + 2 đan)
  vẫn **thiếu ~20% máu** ⇒ buộc phải có Đạo Tâm cao (+25% tỉ lệ), đan Phá Cảnh, hoặc bậc HP cao hơn.
  Đúng chất "tu tiên: càng lên càng nghịch thiên".
- Không có build bất tử: trần giảm 60% + đạo sét sau mạnh hơn 30% ⇒ tổng sát thương vẫn vượt 100% máu
  ở Cửu Cửu (154% > 100%).

> Mô phỏng này chạy trên công thức trong `CultivationBalance.TotalBoltFraction/BoltFraction`
> và `TribulationStateMachine`. Nếu bạn đổi `firstBoltHealthFraction` hoặc `boltGrowth`,
> bảng trên sẽ sai — hãy cập nhật lại bằng cách chạy lại mô phỏng tương tự.

### 3.3.1. Tâm Ma Kiếp (từ Nguyên Anh)

| Lượt | Thời gian | Đúng | Sai |
|---|---:|---|---|
| 1 | 1.2 s | +0.33 điểm Đạo Tâm | mất 6.7% HP |
| 2 | 1.2 s | +0.33 | mất 6.7% |
| 3 | 1.2 s | +0.34 | mất 6.7% |
| Tổng | 3.6 s | +5% Đạo Tâm vĩnh viễn | tối đa −20% HP |

Thiết kế: **thất bại Tâm Ma không giết người chơi**, chỉ làm yếu trước lôi kiếp — tạo áp lực tâm lý
mà không gây ức chế.

---

## 3.4. Kiểm chứng Luyện Đan

Với đan phương "Tụ Khí Đan" (`requiredPotency = 30`, nguyên liệu cho **36.8 dược lực**):

| Cách chơi | fireAccuracy | qualityScore | Kết quả |
|---|---:|---:|---|
| Bấm đúng tâm vùng vàng | 1.00 | 1.00 | **Cực phẩm** (2 viên) |
| Bấm lệch nửa cửa sổ | 0.50 | 0.98 | Thượng phẩm (ngay sát ngưỡng Cực phẩm 0.90) |
| Bấm lệch hẳn | 0.00 | 0.74 | Thượng phẩm |
| Không bấm (tự chín) | 0.25 | 0.86 | Thượng phẩm |
| Nguyên liệu kém (25 dược lực) + đúng tâm | 1.00 | 0.83 | Thượng phẩm |
| Nguyên liệu kém + không bấm | 0.25 | 0.50 | Trung phẩm |
| Nguyên liệu rất kém (dược lực < 15) | bất kỳ | <0.40 | Hạ phẩm / Phế đan |

**Kết luận cân bằng:** người chơi *giỏi bấm* chỉ nâng phẩm chất **1 bậc** so với người *không bấm*,
nhưng nguyên liệu tốt nâng **2 bậc**. Ưu tiên đúng: trồng thuốc > bấm giỏi ⇒ không biến game thành
"game phản xạ", vẫn giữ "game tu tiên".

Bảng cấp Luyện Đan Sư:

| Cấp | Kinh nghiệm để lên cấp này | Kinh nghiệm tích luỹ | Mở khoá |
|---:|---:|---:|---|
| 2 | 303 | 100 | Đan Trung cấp (Tụ Linh, Bạo Nguyên) |
| 3 | 580 | 403 | Đan Phá Cảnh |
| 4 | 919 | 983 | Đan Hồi Xuân (chữa Đạo Thương) |
| 5 | 1 313 | 1 902 | Đan Cửu Chuyển (end-game) |
| 10 | 3 981 | 13 372 | Đan Tiên phẩm |

Công thức trong `AlchemySystem.ExpToNextLevel`: `⌊100 × level^1.6⌋`.
Một mẻ Thượng phẩm cho ~13–20 EXP ⇒ lên cấp 5 cần khoảng **100–150 mẻ** — đúng nhịp tuần 3 của kế hoạch 30 ngày.

---

## 3.5. Kiểm chứng nâng cấp pháp bảo (+1 → +15)

```
Chi phí(n)      = 50 × 1.55^(n−1)   (linh thạch)
Tỉ lệ thành công(n) = max(0.35, 0.95 − 0.04×(n−1))
```

| Cấp | Chi phí (linh thạch) | Tỉ lệ | Kỳ vọng số lần thử | Chi phí kỳ vọng |
|---:|---:|---:|---:|---:|
| 1 | 50 | 95% | 1.05 | 53 |
| 5 | 289 | 79% | 1.27 | 366 |
| 10 | 2 582 | 59% | 1.69 | 4 373 |
| 15 | 23 100 | 39% | 2.56 | 59 232 |

Thiết kế: rủi ro **không mất pháp bảo** (chỉ mất linh thạch), nên người chơi dám đập;
nhưng chi phí tăng ×1.55 mỗi cấp ⇒ phải chọn đập cái gì. Nếu muốn "tàn khốc" hơn (mất sao khi fail),
đổi `failBehavior` — code móc sẵn ở `ItemSO.equipmentStats` + hệ thống linh thạch.

---

## 3.6. Thuật toán Tu luyện Offline (chi tiết)

```
Khi rời game (OnApplicationPause(true) hoặc OnApplicationQuit):
    LastActiveUtcTicks = DateTime.UtcNow.Ticks          ← UTC, không bị ảnh hưởng múi giờ

Khi mở game:
    elapsed = (DateTime.UtcNow − LastActiveUtcTicks).TotalSeconds
    if elapsed < 60:        bỏ qua (không báo)
    if elapsed > 1 năm:     bỏ qua (chống lùi đồng hồ)
    counted = min(elapsed, 12 × 3600)                   ← trần 12 giờ
    gain = BaseGain(stage) × Root × Manual × Density × 0.60 × 0.60 × counted
                                              offlineMultiplier
    cộng dồn gain, tràn tối đa 3 bậc (ApplyStageUp) — không mất tu vi
```

Ví dụ ở **bậc 20 (Nguyên Anh Trung kỳ)**: `BaseGain = 1.14^19 ≈ 12.06 tu vi/s`,
linh căn ×1.2, công pháp ×1.2, môi trường ×1.0, trạng thái tĩnh tọa ×1.0, offline ×0.6 ⇒ **10.42 tu vi/s**.
Tu vi cần cho bậc 20 = 9 688.

| Thời gian vắng | Tu vi nhận | % thanh tu vi | Thực tế |
|---|---:|---:|---|
| 1 giờ | 37 498 | 387% | Lên ≥2 bậc |
| 3 giờ | 112 495 | 1 161% | Cắt ở 3 bậc (guard chống nhảy xa) |
| 6 giờ | 224 989 | 2 322% | Cắt ở 3 bậc |
| 12 giờ (trần) | 449 978 | 4 645% | Cắt ở 3 bậc |
| 24 giờ | 449 978 (vẫn trần) | bằng 12 giờ | — |

> Con số thô nghe "khủng" vì đây là **bậc đã lên cao** (thanh tu vi chỉ 9.7K trong khi 1 giờ sinh 37.5K).
> Vì vậy code có **guard tối đa 3 bậc mỗi lần bế quan** (`ApplyOfflineProgress()`), phần dư không bị mất
> mà dồn vào bậc kế. Từ Kim Đan trở đi, một đêm bế quan điển hình cho **1–3 bậc** — cảm giác thưởng rõ,
> không phá game. Muốn "chậm" hơn, hạ `offlineMultiplier` xuống 0.4 và trần xuống 8 giờ.

**Vì sao 0.60 offline + 0.60 chung?** Tổng 36% so với ngồi thiền thật: treo máy có lãi nhưng
**không bằng** chơi. Nếu cho 100%, người chơi mở game 1 lần/ngày và bỏ game vì "không cần chơi".
Ngược lại, nếu <20%, họ thấy vô nghĩa và cũng bỏ. 36% là điểm ngọt cho idle-casual.

---

## 3.7. Ngân sách kinh tế (linh thạch) — kiểm tra "không bị lạm phát"

| Nguồn thu (1 giờ chơi ở Trúc Cơ) | Linh thạch/giờ |
|---|---:|
| Giết quái (≈120 con × 8 linh thạch) | ~960 |
| Bán linh thảo dư | ~300 |
| Nhiệm vụ tông môn | ~200 |
| **Tổng thu** | **~1 460** |

| Chi tiêu (1 giờ) | Linh thạch |
|---|---:|
| 10 mẻ luyện đan (nguyên liệu mua) | ~400 |
| 1 lần nâng cấp pháp bảo (+7) | ~700 |
| Mua 1 pháp bảo Bảo phẩm | ~800 |
| **Tổng chi tối thiểu** | **~1 100** |

⇒ Người chơi **dư ~360 linh thạch/giờ**, đủ tiết kiệm cho ải lớn kế tiếp (cần ~2 000–3 000).
Không lạm phát, không bí tiền. Nếu số liệu trong game của bạn lệch, chỉnh
`LootDropper.spiritStoneMin/Max` và `STONE_GROWTH` — **không** chỉnh giá item lẻ tẻ.

---

## 3.8. Bảng tiến trình (từ script, sinh lại mỗi lần đổi tham số)

| Cảnh giới | Số bậc | Tu vi cộng dồn | Thời gian nền | Chơi chăm (×3) | Idle/ngày (×1.0) |
|---|---:|---:|---:|---:|---:|
| Phàm Nhân | 1 | 120 | 0.03 giờ | 0.01 giờ | 0.00 ngày (×24/7) |
| Luyện Khí | 9 | 4.073 | 0.51 giờ | 0.17 giờ | 0.02 ngày (×24/7) |
| Trúc Cơ | 4 | 7.077 | 0.42 giờ | 0.14 giờ | 0.02 ngày (×24/7) |
| Kim Đan | 4 | 17.839 | 0.63 giờ | 0.21 giờ | 0.03 ngày (×24/7) |
| Nguyên Anh | 4 | 44.964 | 0.94 giờ | 0.31 giờ | 0.04 ngày (×24/7) |
| Hóa Thần | 4 | 113.328 | 1.41 giờ | 0.47 giờ | 0.06 ngày (×24/7) |
| Luyện Hư | 4 | 285.640 | 2.10 giờ | 0.70 giờ | 0.09 ngày (×24/7) |
| Hợp Thể | 4 | 719.951 | 3.14 giờ | 1.05 giờ | 0.13 ngày (×24/7) |
| Đại Thừa | 4 | 1.814.619 | 4.68 giờ | 1.56 giờ | 0.20 ngày (×24/7) |
| Độ Kiếp | 4 | 4.573.698 | 6.99 giờ | 2.33 giờ | 0.29 ngày (×24/7) |

**Tổng thời gian nền để đạt Độ Kiếp Đỉnh phong:** 20.9 giờ chơi tích cực (≈ 7.0 giờ nếu dùng hệ số linh căn ×2.5–3.0 và công pháp ×1.5, hoặc ≈ 2 ngày nếu treo máy 12 h/ngày, hoặc ≈ 1 ngày nếu treo máy 24/24).
