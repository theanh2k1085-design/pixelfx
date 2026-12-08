# CHƯƠNG 5.2 — BUILD ANDROID TỪ A→Z & PHÁT HÀNH

> Kết quả cuối chương: một file **`.apk` cài được lên điện thoại** để chơi thử, và một file
> **`.aab` ký số sẵn sàng tải lên Google Play Console**.

> **⚠ Bạn muốn build mà KHÔNG có Unity?**
> Chương này giả định bạn đã mở được Unity Editor. Nếu máy bạn không có Unity (hoặc chưa cài
> Android Build Support), đọc **`11-build-apk-khong-can-unity.md`** trước — chương đó có
> đường GitHub Actions (không cần cài gì) và cách dùng menu 1-cú-bấm.
>
> **Đường nhanh nếu đã có Unity:** `Tu Tiên ▸ 8. Pipeline đầy đủ` — script tự áp toàn bộ
> Player Settings trong bảng §7.1 bên dưới, nên bạn **không phải gõ tay từng ô**.
> Bảng §7.1 vẫn giữ ở đây để bạn *hiểu* script đang đặt gì (và để chỉnh khi cần).

---

## 7.1. Player Settings — bảng cấu hình đầy đủ

Mở **Edit ▸ Project Settings ▸ Player**, chọn tab **Android**.

### 7.1.1. Player (cơ bản)

| Trường | Giá trị | Ghi chú |
|---|---|---|
| Company Name | `TenStudio` | không dấu, không khoảng trắng |
| Product Name | `Tu Tien Pixel` | tên hiển thị trên máy |
| Package Name | `com.tenstudio.tutienpixel` | **không bao giờ đổi sau khi publish** |
| Version | `0.4.0` | semver — khớp `ProjectSettings.asset` `bundleVersion` |
| Bundle Version Code | `4` | tăng mỗi lần upload (5, 6, …) — khớp `AndroidBundleVersionCode` |
| Default Icon | icon 512×512 | bắt buộc cho Play |
| Default Orientation | **Portrait** (hoặc Auto Rotation nếu có landscape) | |
| Allowed Orientations | Portrait, Portrait Upside Down | |
| Splash Image | logo + nền `#0E0C14` | |

### 7.1.2. Icon & Splash

| Asset | Kích thước | Ghi chú |
|---|---|---|
| Adaptive Icon (Background + Foreground) | 432×432 | Play yêu cầu; foreground có vùng an toàn 66% |
| Legacy Icon | 192×192 | |
| Splash | 1920×1080 | nền tối, logo giữa |
| Feature Graphic (Play) | 1024×500 | |
| Screenshots | 1080×1920 | 4–8 ảnh |

### 7.1.3. Other Settings (phần quan trọng nhất)

```
Rendering
  Color Space                     : Gamma            (pixel art không cần Linear)
  Auto Graphics API               : OFF
  Graphics APIs                   : Vulkan, OpenGLES3
                                    (Vulkan trước; nếu máy cũ crash, đổi thứ tự hoặc bỏ Vulkan)
  Multithreaded Rendering         : ✔
  Static Batching                 : ✔
  Dynamic Batching                : ✔

Vulkan Settings
  SRGB Write Mode                 : OFF

Identity
  Minimum API Level               : Android 7.0 (API 24)
  Target API Level                : Automatic (highest installed)
  Install Location                : Auto

Configuration
  Scripting Backend               : IL2CPP
  Api Compatibility Level         : .NET Standard 2.1
  Target Architectures            : ✔ ARM64   ✘ ARMv7
  IL2CPP Code Generation          : Faster runtime
  C++ Compiler Configuration      : Release

Optimization
  Prebake Collab?                 : —
  Strip Engine Code               : ✔
  Managed Stripping Level         : Medium
  Vertex Compression              : Everything (2D không cần)
  Optimize Mesh Data              : ✔ (không quan trọng 2D)
```

**Vì sao IL2CPP + ARM64:**
- IL2CPP biên dịch C# sang C++ ⇒ nhanh hơn Mono ~15–30% trên mobile, quan trọng với AI/kiếm.
- ARM64 chạy tốt trên mọi máy Android 64-bit (99% máy từ 2019). Bỏ ARMv7 giảm size ~30%.
- Chống dịch ngược: file `.so` khó đọc hơn DLL Mono rất nhiều.

### 7.1.4. Publishing Settings (chuẩn bị ký)

```
Publishing Settings
  Custom Gradle Main Manifest     : (để trống)
  Custom Gradle Properties        : (để trống — Unity tự sinh)
  Build App Bundle (Google Play)  : ✔  ← khi xuất AAB
  Custom Keystore                 : ✔  ← TỰ KÝ, không dùng "Debug"
    Keystore path                 : keystores/tutien.keystore
    Keystore password             : (lưu an toàn)
    Alias                         : tutien
    Alias password                : (lưu an toàn)
    Project Keystore              : (để trống nếu dùng .keystore ở trên)
```

---

## 7.2. Tạo Keystore (khóa ký ứng dụng)

### 7.2.1. Cách 1 — dùng `keytool` (khuyến nghị)

```bash
# Chạy trong thư mục gốc project Unity
mkdir -p keystores && cd keystores

keytool -genkeypair -v \
  -keystore tutien.keystore \
  -alias tutien \
  -keyalg RSA -keysize 2048 -validity 10000 \
  -dname "CN=TenStudio, OU=Games, O=TenStudio, L=Ha Noi, ST=Ha Noi, C=VN"
```

Nếu gặp lỗi `keytool: command not found`, dùng keytool trong JDK của Unity:

```bash
# Windows
"C:\Program Files\Unity\Hub\Editor\6000.0.30f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe" ...
# macOS
/Applications/Unity/Hub/Editor/6000.0.30f1/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/Contents/Home/bin/keytool ...
# Linux
~/Unity/Hub/Editor/6000.0.30f1/Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin/keytool ...
```

### 7.2.2. Lưu trữ an toàn (BẮT BUỘC)

| Việc | Làm gì |
|---|---|
| Mất keystore | **Không thể cập nhật app trên Play nữa** — chỉ có thể đăng app mới (mất người dùng) |
| Lưu | 1 bản trên ổ ngoài, 1 bản trong cloud riêng (không public repo!), 1 bản in giấy |
| Không commit | thêm `*.keystore` vào `.gitignore` (repo này đã ignore keystores) |
| Play App Signing | Bật **Google Play App Signing** khi upload — Google giữ upload key, bạn có thể reset key nếu mất |

> Repo này đã có `.gitignore` chuẩn; **không bao giờ** commit keystore hay mật khẩu vào Git.

### 7.2.3. Lấy SHA-1 (nếu cần Google Play Games / OAuth)

```bash
keytool -list -v -keystore tutien.keystore -alias tutien | grep SHA1
```

---

## 7.3. Build APK để cài thử trên điện thoại

### 7.3.1. Build Settings

```
File ▸ Build Settings
  Platform              : Android   ← bấm "Switch Platform" nếu chưa
  Texture Compression   : ASTC
  ETC2 fallback         : 32-bit
  Build App Bundle      : ✘        ← APK để test cài tay
  Run Device            : <chọn máy cắm USB hoặc để trống>
  Development Build     : ✔ (khi test profiling)  / ✘ (khi test cảm giác)
  Autoconnect Profiler  : ✔ nếu Development Build
  Script Debugging      : ✘ (bật chỉ khi cần breakpoint — làm chậm 20-40%)
  Split Application Binary: ✘ (APK < 2GB không cần)
  Scenes In Build       : Boot, MainMenu, Cave_Stage, SecretRealm_01
```

### 7.3.2. Build

```
Build Settings ▸ Build
→ Chọn thư mục builds/
→ tutien-v0.4.0.apk
```

Nếu Unity báo lỗi:

| Lỗi | Cách sửa |
|---|---|
| `Android SDK not found` | Preferences ▸ External Tools ▸ bấm "Install with Unity" |
| `Keystore was tampered` | Sai mật khẩu — nhập lại đúng alias/password |
| `Gradle build failed` | Mở `Editor.log`, tìm dòng `error:` — thường do package name trùng hoặc thiếu icon |
| `Minimum API level 24 not supported` | Đổi target API về Automatic / cài SDK API mới |
| `IL2CPP error` | Cài thêm `Visual Studio`/`Build Tools` (Windows), hoặc tăng bộ nhớ build |

### 7.3.2b. Bảng lệnh dev trong bản Development Build

`Core/DebugConsole.cs` chỉ tồn tại khi `Development Build = ✔` (bọc `#if DEVELOPMENT_BUILD`).
Trên máy thật, **chạm 3 ngón cùng lúc** để mở:

| Nút | Việc |
|---|---|
| +1.000 linh thạch | test shop/nâng cấp pháp bảo |
| +10.000 tu vi | test đột phá nhỏ |
| Nhảy +5 bậc | test nhanh tới cảnh giới cao (bỏ qua độ kiếp) |
| +3 Hồi Huyết Đan / +5 Linh Thảo | test túi đồ, luyện đan |
| Bật/tắt Treo Máy | test auto-battle |
| Lưu / Xoá save | test save-load, reset về new game |

> Bản **production AAB** không chứa các nút này (code bị loại ở bước biên dịch, xem
> Managed Stripping). Đừng dùng `DebugConsole` như tính năng; nó là *dụng cụ*.

### 7.3.3. Cài & chạy thử

```bash
# Cách 1: cắm USB, bật "USB debugging" (Developer Options), rồi:
adb install -r builds/tutien-v0.4.0.apk
adb shell am start -n com.tenstudio.tutienpixel/com.unity3d.player.UnityPlayerActivity

# Cách 2: copy APK qua Google Drive / Zalo / AirDroid → mở trên máy, cho phép "Unknown sources"
```

**Checklist test trên máy thật (tối thiểu 30 phút):**

- [ ] Lần đầu mở game: tạo linh căn, hiện tu vi, không crash
- [ ] Bấm Home → mở lại: panel bế quan hiện, tiến trình còn (đã lưu)
- [ ] Joystick + nút kỹ năng đa chạm
- [ ] Vào bí cảnh: không tụt FPS dưới 45, nhiệt độ ổn
- [ ] Độ kiếp: sét hiện, rung màn hình, kết quả đúng
- [ ] Chữ tiếng Việt hiển thị đủ dấu
- [ ] Không có notch che HUD
- [ ] Bật tiết kiệm pin: 30 FPS, pin tụt chậm hơn rõ

---

## 7.4. Build AAB để tải lên Google Play

### 7.4.1. Đổi cấu hình

```
Build Settings
  Build App Bundle (Google Play) : ✔
  Build Settings ▸ Build         : tutien-v0.4.0.aab
```

File AAB **không cài được trực tiếp** — nó là "gói ứng dụng" cho Play tách ra APK theo từng thiết bị
(nhỏ hơn 20–40%). Để test AAB trên máy:

```bash
# Cần bundletool (Google phát hành, miễn phí)
java -jar bundletool-all-1.17.0.jar build-apks \
  --bundle=tutien-v0.4.0.aab \
  --output=tutien.apks \
  --mode=universal \
  --ks=tutien.keystore --ks-key-alias=tutien

java -jar bundletool-all-1.17.0.jar install-apks --apks=tutien.apks
```

### 7.4.2. Google Play Console — quy trình

| Bước | Việc | Lưu ý |
|---:|---|---|
| 1 | Tạo tài khoản Play Console (25 USD một lần) | cần CCCD/hộ chiếu + xác minh |
| 2 | Tạo app: tên, ngôn ngữ, game/app, miễn phí | |
| 3 | **Play App Signing**: chọn "Use Google-generated key" hoặc upload key riêng | khuyến nghị: dùng upload key riêng + bật Play Signing |
| 4 | Điền **App Content**: chính sách quyền riêng tư, phân loại độ tuổi, ads | phải có URL privacy policy (có thể dùng GitHub Pages) |
| 5 | **Store Listing**: icon 512, feature graphic 1024×500, 4–8 screenshot, mô tả <4000 ký tự | đầu tư vào 2 ảnh đầu |
| 6 | Upload AAB vào **Internal testing** | test trước với 5–20 người |
| 7 | Vá lỗi → Production | cần duyệt lần đầu 1–7 ngày |

**Lưu ý chính sách (dễ bị từ chối):**
- Không dùng từ khoá "hack", "mod", "cheat" trong mô tả.
- Phân loại độ tuổi phải khớp nội dung (game combat nhẹ ⇒ 12+).
- Nếu thu thập dữ liệu (analytics) ⇒ phải khai báo Data Safety.
- Không dùng tên/nhân vật có bản quyền (đừng đặt "Tu Tiên Kiếm Hiệp Truyền Kỳ" giống game khác).

---

## 7.5. Giảm size build (trước khi upload)

| Kỹ thuật | Tiết kiệm | Làm ở đâu |
|---|---:|---|
| Bỏ ARMv7 (chỉ ARM64) | 25–35% | Player Settings ▸ Target Architectures |
| ASTC 4×4 thay RGBA32 | 60–75% texture | Atlas |
| Audio OGG Vorbis 96kbps | 60% audio | Import Setting từng file |
| Strip Engine Code + Managed Stripping Medium | 5–15% | Player Settings |
| Xoá asset không dùng (`Window ▸ Analysis ▸ Asset Usage`) | 5–20% | — |
| AAB (thay APK) | 20–40% khi tải | Build App Bundle ✔ |
| `Compress Assets on Import` (Texture) | 10% | có thể tăng thời gian build |

**Kích thước mục tiêu cho game này:**
- APK universal: ~45–60 MB
- AAB download trung bình: ~25–35 MB

Nếu vượt 60 MB tải: xem lại có texture 4096 chưa compress, hoặc 6 sheet pixelfx chiếm 4.1 MB
(không đáng lo) — thủ phạm thường là nhạc/âm thanh chưa convert OGG.

---

## 7.6. Sau khi publish — những việc cần làm

| Việc | Vì sao |
|---|---|
| Gắn **Firebase Crashlytics** (hoặc AppCenter) | Không có crash report ⇒ sửa bug "mù" |
| Gắn **Remote Config** cho 6 tham số cân bằng | Chỉnh `EXP_GROWTH` mà không cần update app |
| Đặt **IAP** (nếu monetize) | Dùng Google Play Billing, không dùng SDK chợ đen |
| Tạo **Discord/Facebook group** | Game tu tiên sống bằng cộng đồng |
| Lưu **build cũ** mỗi version | Rollback khi bản mới làm hỏng save (xem 7.7) |

---

## 7.7. Migrate save khi update (rất quan trọng)

Save có trường `meta.version` (hiện `1`). Khi đổi cấu trúc `SaveData`:

```csharp
// Trong SaveManager.LoadFromFile, sau khi JsonUtility.FromJson:
if (data.meta.version < CurrentVersion)
{
    data = SaveMigrator.Migrate(data, data.meta.version, CurrentVersion);
    data.meta.version = CurrentVersion;
}
```

**Quy tắc vàng:** **không bao giờ xoá field**, chỉ **thêm** field mới với giá trị mặc định.
`JsonUtility` tự bỏ qua field lạ, tự gán mặc định cho field thiếu — nên nếu bạn chỉ thêm field,
save cũ vẫn load được **mà không cần migrate**. Chỉ cần viết migrator khi **đổi ý nghĩa** field
(ví dụ `RootMultiplier` từ hệ số ×1.2 sang bảng 5 cấp).

---

## 7.8. Checklist phát hành (in ra dán tường)

- [ ] Keystore đã backup 3 nơi, mật khẩu lưu trong password manager
- [ ] Version code tăng (1 → 2)
- [ ] Không còn `Debug.Log` quan trọng trong build Release (hoặc dùng `[Conditional("UNITY_EDITOR")]`)
- [ ] Đã test trên ≥2 máy thật (1 tầm trung 2019, 1 mới)
- [ ] Đã test mất mạng hoàn toàn: game chạy offline bình thường
- [ ] Đã test xoay máy, đa nhiệm, tai thỏ, gập màn hình (nếu có)
- [ ] Privacy policy URL còn sống
- [ ] Store listing đã review bởi 1 người khác (chính tả tiếng Việt!)
- [ ] Build AAB upload Internal testing → Play test với ≥5 người → Production

Tiếp: **`08-ke-hoach-30-ngay.md`**.
