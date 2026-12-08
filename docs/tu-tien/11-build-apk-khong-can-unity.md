# Chương 11 — Ra file APK mà **máy bạn không cần cài Unity**

> Đây là chương trả lời trực tiếp câu hỏi: *"Máy không có Unity, làm sao có file APK?"*
>
> **Sự thật phải nói rõ trước:** file `.apk` là đầu ra của **Unity + Android SDK + JDK + NDK**.
> Không có bộ công cụ đó thì **không ai** — kể cả AI — tạo ra được APK chạy đúng từ source C#.
> Bất kỳ ai nói "gửi bạn file APK" mà không chạy Unity thì đó là tệp giả.
>
> **Nhưng** cái bạn thực sự cần — *"một file cài được lên điện thoại, không phải ngồi mò 6 bước
> trong Unity"* — thì **làm được**, bằng 3 đường khác nhau. Chương này mô tả cả ba.

---

## 0. Tóm tắt: chọn đường nào?

| Đường | Cần gì | Thời gian | Ra APK? | Phù hợp với ai |
|---|---|---|---|---|
| **A. GitHub Actions** (khuyến nghị) | Tài khoản GitHub. **Không cần cài gì.** | ~20 phút | ✅ Có, tải từ tab Actions | Bạn — người không có Unity |
| **B. Máy có Unity** | Unity Hub + Unity 2022.3 + Android module (~10 GB) | ~1,5 giờ (tải) | ✅ Có | Khi bạn muốn sửa code & build liên tục |
| **C. Nhờ người khác** | 1 người có Unity, 1 file `.zip` | ~15 phút | ✅ Có | Khi cần gấp, không muốn tạo tài khoản |

Cả ba đường dùng **cùng một script**: `tutien/unity-project/Assets/_Project/Editor/BuildAndroid.cs`.
Không có "đường tắt" nào cho ra APK khác nhau — chỉ khác *máy nào chạy Unity*.

---

## 1. Đường A — GitHub Actions (KHÔNG CẦN CÀI GÌ)

Đây là đường **duy nhất** thực sự giải quyết được "máy tôi không có Unity".
GitHub cho bạn một máy ảo Linux miễn phí, cài sẵn Unity, build APK, rồi bạn tải file về.

### 1.1. Chuẩn bị một lần (≈10 phút)

**a) Đưa repo lên GitHub** — nếu chưa có:

```bash
# Trong thư mục repo pixelfx
git remote -v                       # kiểm tra đã có remote chưa
# Nếu chưa:
git remote add origin https://github.com/<tài-khoản>/pixelfx.git
git push -u origin arena/9e8428b2-pixelfx     # hoặc tên branch bạn đang dùng
```

> Repo phải **public** để dùng phút miễn phí không giới hạn của GitHub Actions.
> (Private vẫn chạy được nhưng tốn quota 2.000 phút/tháng — mỗi lần build ~25 phút,
> tức ~80 lần build/tháng. Vẫn quá đủ.)

**b) Lấy Unity License (miễn phí, bắt buộc)** — Unity Personal là miễn phí nhưng cần
một file license để chạy trên máy ảo:

```
1. Vào https://id.unity.com  → tạo tài khoản (nếu chưa có)
2. Vào https://game.ci/docs/github/activation  → làm theo mục "Activation"
   (dùng workflow unity-license-activate có sẵn của GameCI)
3. Copy toàn bộ nội dung file .ulf (dạng XML) vừa nhận được
4. Trong repo GitHub: Settings ▸ Secrets and variables ▸ Actions ▸ New repository secret
   Tên: UNITY_LICENSE    Giá trị: (dán nội dung .ulf)
```

Nếu bạn có tài khoản Unity (email + mật khẩu), cách nhanh hơn là tạo thêm 2 secret:

| Secret | Giá trị |
|---|---|
| `UNITY_EMAIL` | email đăng nhập Unity |
| `UNITY_PASSWORD` | mật khẩu |
| `UNITY_LICENSE` | (để trống nếu dùng email/mật khẩu — GameCI tự đăng ký) |

**c) Kiểm tra workflow đã có trong repo:**

```
.github/workflows/build-apk.yml      ← file này đã có sẵn, không cần viết
```

### 1.2. Build (≈20 phút, bấm 3 nút)

```
1. Mở repo trên GitHub → tab "Actions"
2. Chọn workflow "Build Android APK" ở cột trái
3. Bấm "Run workflow" ▸ chọn "apk-release" ▸ bấm nút xanh "Run workflow"
```

Xong. Ngồi đợi. Trang sẽ tự cập nhật:

```
✓ Checkout                       12s
✓ Cache Library                  3s      (lần đầu bỏ qua)
✓ Resolve build method           2s
✓ Build with Unity              18m 42s
✓ Upload APK / AAB               8s
```

### 1.3. Tải APK

```
1. Bấm vào lần chạy vừa xong (dấu ✓)
2. Kéo xuống cuối trang → mục "Artifacts"
3. Bấm "tutien-apk-release-1" → tải file .zip
4. Giải nén → được tutien-v0.4.0.apk
```

### 1.4. Cài lên điện thoại

**Cách 1 — cáp USB (nhanh nhất):**

```bash
# Bật "USB debugging" trên điện thoại: Cài đặt ▸ Giới thiệu ▸ bấm "Số bản dựng" 7 lần
#   ▸ Cài đặt ▸ Hệ thống ▸ Tuỳ chọn nhà phát triển ▸ Bật "Gỡ lỗi USB"
adb install -r tutien-v0.4.0.apk
adb shell am start -n com.tenstudio.tutienpixel/com.unity3d.player.UnityPlayerActivity
```

**Cách 2 — không có cáp:** gửi file `.apk` qua Zalo/Telegram/Google Drive → mở trên điện thoại
→ điện thoại hỏi "Cho phép cài từ nguồn này?" → bật → Cài đặt.

> Android 8+ sẽ cảnh báo "Ứng dụng chưa được xác minh" vì APK ký bằng debug key.
> Chọn "Vẫn cài đặt". Đây là bản test, không phải bản phát hành Play Store.

### 1.5. Nếu build đỏ (thất bại)

Bấm vào step "Build with Unity" → đọc log. Bảng chẩn đoán:

| Dòng log chứa | Nguyên nhân | Sửa |
|---|---|---|
| `No valid Unity License` | Chưa có secret `UNITY_LICENSE` | Làm lại 1.1.b |
| `Android Build Support not found` | GameCI thiếu module Android | Thêm `androidTargetSdkVersion` / xem [game.ci/docs](https://game.ci/docs) |
| `error CS…` | Lỗi biên dịch C# | Đọc tên file + số dòng trong log; sửa code rồi push |
| `Project path … does not exist` | `env.UNITY_PROJECT_PATH` sai | File workflow ghi `tutien/unity-project` — đúng nếu bạn push cả thư mục |
| `Build completed with a result of 'Failed'` | Xem 10 dòng phía trên nó | Thường là scene/asset thiếu → xem mục 4 |
| `License is not for this Unity version` | Unity version lệch | Sửa `unity_version` khi bấm Run workflow cho khớp license |

Log **luôn** được upload thành artifact `build-log-N` ngay cả khi build fail — tải về để đọc.

---

## 2. Đường B — Máy có Unity: 1 nút bấm

Nếu sau này bạn cài Unity (hoặc dùng máy khác), mọi thứ đã sẵn:

### 2.1. Cài đặt một lần

```
1. Tải Unity Hub: https://unity.com/download
2. Tab "Installs" ▸ "Install Editor" ▸ chọn 2022.3.62f1 (LTS)
   ⚠ Ở bước chọn module, PHẢI tick:
      ☑ Android Build Support
          ☑ Android SDK & NDK Tools
          ☑ OpenJDK
3. Đợi tải (~10 GB, 30–60 phút tuỳ mạng)
```

### 2.2. Mở project (KHÔNG tạo project mới)

```
Unity Hub ▸ "Add" (hoặc "Add project from disk")
  → chọn thư mục:  <repo>/tutien/unity-project
  → Open
```

Lần đầu Unity sẽ mất 3–10 phút để import. **Đừng lo nếu Console có warning** —
xem mục 4 để biết warning nào bỏ qua được.

> **Vì sao không cần "tạo project 2D URP mới rồi copy Assets"?**
> Vì repo đã có đủ `Packages/manifest.json` + `ProjectSettings/*.asset` + `ProjectVersion.txt`.
> Đó chính là 3 thứ mà "tạo project mới" sinh ra. Đã có sẵn → mở trực tiếp.
> Project dùng **Built-in 2D pipeline** (không phải URP) để tránh lỗi package — xem mục 6.

### 2.3. Build 1 cú bấm

```
Menu: Tu Tiên ▸ 8. Pipeline đầy đủ: Sinh Scene → Build APK
```

Menu này tự làm **mọi thứ** theo đúng thứ tự:

```
1. Import CSV → 10 RealmSO + GameBalance.asset       (nếu chưa có)
2. Seed 8 ItemSO + 3 ManualSO + 3 RecipeSO           (nếu chưa có)
3. Seed 7 QuestSO                                     (nếu chưa có)
4. Cấu hình import: atlas Read/Write, Point, no-nén  (bắt buộc cho FX)
5. Dựng scene Demo_Cave.unity (~120 GameObject)       (nếu chưa có)
6. Thêm scene vào Build Settings
7. Áp PlayerSettings: portrait, API 24, IL2CPP, ARMv7+ARM64, ASTC
8. Build → Builds/Android/tutien-v0.4.0.apk
```

Kết thúc, Console in:

```
[BuildAndroid] ✅ BUILD THÀNH CÔNG sau 214s
  File     : …/tutien/unity-project/Builds/Android/tutien-v0.4.0.apk
  Kích thước: 52.3 MB
  Lỗi      : 0 · Cảnh báo: 14
  Cài lên máy: adb install -r "…/tutien-v0.4.0.apk"
```

Và **tự mở thư mục chứa file** cho bạn.

### 2.4. Build bằng dòng lệnh (không mở Editor)

```bash
cd tutien
./build-apk.sh                 # APK release
./build-apk.sh --dev           # APK dev (có DebugConsole)
./build-apk.sh --aab           # AAB cho Play Store
./build-apk.sh --check         # chỉ kiểm tra cấu hình
```

Script tự dò Unity trong `Unity Hub/Editor/*`, tự đặt `ANDROID_SDK_ROOT`, in bảng file đã tạo.

---

## 3. Đường C — Nhờ người có Unity

Gửi cho họ **một file zip**:

```bash
cd <repo>
zip -r tutien-source.zip tutien/unity-project -x "*/Library/*" -x "*/Builds/*"
```

Người đó làm 4 bước:

```
1. Giải nén
2. Unity Hub ▸ Add ▸ chọn tutien/unity-project
3. Menu: Tu Tiên ▸ 8. Pipeline đầy đủ
4. Gửi lại file trong Builds/Android/
```

Toàn bộ quy trình build chỉ cần **đúng 3 lần bấm** phía họ — không cần hiểu code.

---

## 4. Chẩn đoán lỗi (bảng tra)

### 4.1. Lỗi chặn APK

| Triệu chứng | Nguyên nhân thật | Cách sửa |
|---|---|---|
| APK cài được, mở ra **màn hình đen** | Scene không có trong Build Settings | Chạy `Tu Tiên ▸ 6` rồi `▸ 7`. Hoặc kiểm tra `File ▸ Build Settings` có `Demo_Cave` ✓ |
| APK mở ra, HUD đè hết, **không bấm được gì** | EventSystem thiếu | Builder có tạo; nếu tự dựng tay, thêm `EventSystem` + `StandaloneInputModule` |
| Unity báo **`Texture … is not readable`** | Atlas chưa bật Read/Write | `Tu Tiên ▸ 9. Cấu hình lại import` (hoặc tự động: chạy ở lần mở project đầu) |
| **Hiệu ứng không chạy trên máy thật, Editor thì có** | y như trên — Editor đã cache atlas readable, máy khác import mặc định | `Tu Tiên ▸ 9` **rồi build lại** |
| Build fail: **`No Android SDK`** | Thiếu module Android | Unity Hub ▸ Installs ▸ ⋮ ▸ Add modules ▸ Android SDK & NDK Tools |
| Build fail: **`Gradle build failed`** | Java/NDK lệch | Xoá `Library/`, đóng Unity, mở lại, build lại. Vẫn lỗi → cài lại module Android |
| Build fail: **`IL2CPP … not found`** | Thiếu toolchain IL2CPP cho Android | Cài module Android Build Support (nó kèm IL2CPP) |
| **Icon app là hình xám mặc định** | Chưa gán icon | `Tu Tiên ▸ 6c. Sinh Icon App` |
| APK **nặng 120 MB+** | Đang là Development build | Dùng `▸ 7. Build APK (Test)`, không phải `▸ 7b` |
| Cài APK báo **"Ứng dụng không tương thích"** | Máy 32-bit, APK chỉ ARM64 | Builder mặc định ARMv7+ARM64. Nếu đã `SetArm64Only()` thì build lại |

### 4.2. Cảnh báo bỏ qua được

| Warning | Vì sao bỏ qua được |
|---|---|
| `Unity entities package not found` | Không dùng DOTS/ECS |
| `The referenced script on this Behaviour is missing` (chỉ trong scene builder log) | Builder tạo component bằng `AddComponent` — không có script "missing" thật |
| `Shader 'Sprites/Default' … not supported` | Ta dùng `Sprites/Default`, có ở mọi platform |
| `Input System package is not installed` | Project dùng **Input Manager cũ** (`activeInputHandler: 0`) — cố ý |
| `URP/2D Renderer not found` | Project dùng **Built-in 2D** — cố ý (xem mục 6) |
| `No license file` trong Editor | Chỉ ảnh hưởng build cloud, không ảnh hưởng mở Editor |

---

## 5. Vì sao Built-in 2D chứ không phải URP?

Đây là quyết định **kỹ thuật quan trọng** cho người mới, ghi lại để bạn hiểu:

| | Built-in 2D (đang dùng) | URP 2D |
|---|---|---|
| Cài đặt | Không cần gì thêm | Phải thêm package `com.unity.render-pipelines.universal` |
| Lỗi thường gặp | Gần như không | "Render pipeline asset not assigned" → **màn hình hồng** |
| 2D Lights (linh thạch phát sáng) | Không có (dùng sprite additive) | Có sẵn |
| Pixel Perfect Camera | package riêng `2d.pixel-perfect` | nằm trong URP |
| Code hiện tại tương thích? | ✅ 100% | ✅ 100% |

Code trong repo chỉ dùng **reflection** cho `Light2D` và `PixelPerfectCamera`:

```csharp
// Scripts/Effects/TribulationStateMachine.cs — đoạn thật
Type lightType = FindTypeByName("UnityEngine.Rendering.Universal.Light2D");
if (lightType != null) { /* dùng nếu có URP */ }
```

Nghĩa là: **thiếu URP thì code không lỗi**, chỉ đơn giản không có đèn 2D.
Đổi sang URP sau này: cài package → tạo `URP Asset` → `Project Settings ▸ Graphics` gán vào.
Không phải sửa một dòng code nào.

---

## 6. Những thứ **chưa** có trong APK đầu tiên

Trung thực để bạn khỏi bất ngờ khi mở app:

| Hạng mục | Trạng thái trong APK v0.4.0 |
|---|---|
| Di chuyển, chém quái, nhận EXP, đột phá | ✅ Có |
| HUD (máu/linh lực/tu vi), 8 panel UI | ✅ Có |
| 7 nhiệm vụ nối chuỗi + tracker | ✅ Có |
| Luyện đan, túi đồ, linh thạch | ✅ Có |
| Lưu/tải + autosave 60 s | ✅ Có |
| 11 hiệu ứng pixel FX | ✅ Có (kiểm tra mục 4.1 nếu không thấy) |
| **Âm thanh** | ❌ Chưa có file audio — im lặng |
| **Tilemap art thật** | ❌ Dùng sprite 8×8 placeholder sinh bằng code |
| **Font tiếng Việt đẹp** | ⚠ Dùng font mặc định TMP (có dấu nhưng không đẹp) |
| **Menu chính / chọn nhân vật** | ❌ Vào thẳng gameplay (scene Demo_Cave) |
| **50+ item, tông môn, leaderboard** | ❌ Ngoài phạm vi đợt này |

Đây là **bản chơi được (playable build)**, không phải bản phát hành. Mục đích: cầm trên tay,
chơi thử, cảm nhận vòng lặp gameplay, rồi quyết định làm gì tiếp.

---

## 7. Checklist trước khi gửi APK cho người khác

- [ ] Build bằng `▸ 7. Build APK (Test)` (KHÔNG phải `7b` Development)
- [ ] Đã chạy `▸ 9. Cấu hình lại import` (atlas readable)
- [ ] Đã chạy `▸ 6c. Sinh Icon App` (không còn icon xám)
- [ ] Cài thử trên **máy thật** (không chỉ Editor), mở app, chơi 2 phút
- [ ] Kiểm tra: di chuyển được, chém quái được, mở panel Túi Đồ được, lưu khi thoát app
- [ ] `Builds/Android/*.apk` **không** nằm trong Git (đã ignore)
- [ ] `*.keystore` **không** nằm trong Git (đã ignore — kiểm tra `git status`)

Khi lên Play Store thật: đọc `07-build-va-publish.md` §7.2 (keystore) và §7.4 (AAB + signed).

---

## 8. Câu hỏi thường gặp

**H: Tôi có thể sửa code rồi build lại trên điện thoại không?**
Đ: Không. Phải build trên máy tính (hoặc GitHub Actions). Điện thoại chỉ *chạy* APK.

**H: Build trên GitHub Actions có tốn tiền không?**
Đ: Repo public → miễn phí không giới hạn. Repo private → 2.000 phút/tháng miễn phí (~80 lần build).

**H: APK này có lên Play Store được không?**
Đ: **Chưa.** Cần: keystore riêng (không phải debug key), AAB thay vì APK, icon 512×512 thật,
mô tả store, chính sách riêng tư, và ít nhất một vòng test nội bộ. Xem `07-build-va-publish.md`.

**H: Tôi muốn thêm âm thanh / art thật thì sao?**
Đ: Đặt file vào `Assets/_Project/Resources/Audio/` và `Art/`, rồi gắn trong scene builder
(`PlayableSceneBuilder.cs` — tìm `// AUDIO`). Build lại.

**H: 20 phút build có lâu quá không?**
Đ: Lần đầu 20–25 phút (Unity import + IL2CPP). Lần sau có cache còn ~8–12 phút.
Bật `Cache Library` đã có trong workflow.

**H: Tôi bấm Run workflow mà không thấy nút?**
Đ: Workflow chỉ hiện nút "Run workflow" khi nó nằm trên **branch mặc định (main)** của repo.
Nếu đang ở branch khác: `git push origin HEAD:main` (hoặc merge vào main trên GitHub) rồi thử lại.
Hoặc push một tag `v0.4.0` — workflow cũng tự chạy.

---

## 9. Tệp liên quan trong repo

| Tệp | Vai trò |
|---|---|
| `tutien/unity-project/Assets/_Project/Editor/BuildAndroid.cs` | Toàn bộ logic build + 8 method cho CLI/CI |
| `tutien/unity-project/Assets/_Project/Editor/AssetImportSetup.cs` | Tự cấu hình import (atlas readable) — chống lỗi "FX không chạy trên máy thật" |
| `tutien/unity-project/Assets/_Project/Editor/IconGenerator.cs` | Vẽ + gán icon 6 kích thước bằng code |
| `tutien/unity-project/Assets/_Project/Editor/EditorDialogs.cs` | Hộp thoại an toàn cho batchmode (CI không treo) |
| `tutien/build-apk.sh` | Script dòng lệnh: tự dò Unity, build, in bảng file |
| `.github/workflows/build-apk.yml` | Build trên cloud, không cần cài gì |
| `tutien/unity-project/Packages/manifest.json` | Danh sách package (Built-in 2D, không URP) |
| `tutien/unity-project/ProjectSettings/ProjectVersion.txt` | `2022.3.62f1` — phải khớp khi mở bằng Hub |
| `07-build-va-publish.md` | Chi tiết ký keystore, AAB, publish Play Store |
| `06-toi-uu-android.md` | Ngân sách hiệu năng (script ≤4 ms, GC <1 KB/s…) |

---

## 10. Đường đi ngắn nhất, tóm 1 khung

```
BẠN KHÔNG CÓ UNITY
      │
      ├─ Có tài khoản GitHub? ─── CÓ ──┐
      │                               │
      │                               ▼
      │                    push repo → Actions → "Run workflow"
      │                               │  (20 phút)
      │                               ▼
      │                    tải artifact → cài APK lên máy
      │
      └─ Không muốn GitHub? ── Nhờ 1 người có Unity chạy `▸ 8`
                                  (3 lần bấm, 20 phút) → họ gửi .apk
```

Không có đường thứ ba. APK **phải** đi qua Unity một lần — nhưng "một lần" đó có thể là
máy ảo của GitHub, không phải máy bạn.
