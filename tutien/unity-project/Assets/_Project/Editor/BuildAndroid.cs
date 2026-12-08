#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TuTien.EditorTools
{
    /// <summary>
    /// BUILD APK / AAB TỰ ĐỘNG — một cú bấm hoặc một dòng lệnh, không cần mở Build Settings.
    ///
    /// VÌ SAO CẦN SCRIPT NÀY:
    ///   Build Settings thủ công dễ sai 6 thứ mà KHÔNG báo lỗi, chỉ hỏng âm thầm:
    ///   1. Scene In Build rỗng → APK cài được nhưng mở ra màn hình đen.
    ///   2. Scripting Backend = Mono → Play Store từ chối (bắt buộc ARM64 + IL2CPP).
    ///   3. Architecture chỉ ARMv7 → máy 64-bit không cài được.
    ///   4. Thiếu keystore → Unity ký bằng debug key → không thể cập nhật app.
    ///   5. Min SDK < 24 → Play Store cảnh báo, một số API Android 7+ không dùng được.
    ///   6. Development Build bật → APK nặng gấp đôi, chậm 20–40%, có DebugConsole.
    ///
    /// Script này đặt TẤT CẢ bằng API, kiểm tra trước khi build, và in báo cáo size.
    ///
    /// MENU:
    ///   Tu Tiên ▸ 7. Build APK (Test)          — APK cài tay, ký debug, nhanh
    ///   Tu Tiên ▸ 7b. Build APK (Development)  — có DebugConsole + profiler
    ///   Tu Tiên ▸ 7c. Build AAB (Play Store)   — bundle cho Google Play
    ///   Tu Tiên ▸ 7d. Kiểm tra cấu hình build  — chỉ validate, không build
    ///
    /// DÒNG LỆNH (CI / không mở Editor):
    ///   Unity -quit -batchmode -projectPath tutien/unity-project \
    ///         -executeMethod TuTien.EditorTools.BuildAndroid.BuildApkFromCommandLine \
    ///         -logFile build.log
    /// </summary>
    public static class BuildAndroid
    {
        // ==================================================================
        //  CẤU HÌNH — sửa ở đây là đủ cho toàn bộ pipeline
        // ==================================================================

        // Định danh mặc định — chỉ dùng khi Player Settings còn trống.
        // Trùng với ProjectSettings/ProjectSettings.asset: companyName / productName /
        // applicationIdentifier.Android = com.tenstudio.tutienpixel
        private const string DefaultCompany = "TenStudio";
        private const string DefaultProduct = "Tu Tien Pixel";
        private const string DefaultPackageId = "com.tenstudio.tutienpixel";

        private const string BuildFolder = "Builds/Android";
        private const string ApkName = "tutien-v{0}.apk";
        private const string AabName = "tutien-v{0}.aab";

        /// <summary>Scene bắt buộc có trong build. Scene khác trong project bị bỏ qua.</summary>
        private static readonly string[] RequiredScenes =
        {
            "Assets/_Project/Scenes/Demo_Cave.unity",
        };

        /// <summary>Nơi PlayableSceneBuilder ghi scene mặc định.</summary>
        private const string BuilderScenePath = "Assets/_Project/Scenes/Demo_Cave.unity";

        // ==================================================================
        //  MENU
        // ==================================================================

        [MenuItem("Tu Tiên/7. Build APK (Test)", priority = 70)]
        public static void BuildApkMenu()
        {
            BuildApk(development: false);
        }

        [MenuItem("Tu Tiên/7b. Build APK (Development)", priority = 71)]
        public static void BuildApkDevelopmentMenu()
        {
            BuildApk(development: true);
        }

        [MenuItem("Tu Tiên/7c. Build AAB (Play Store)", priority = 72)]
        public static void BuildAabMenu()
        {
            BuildAab();
        }

        [MenuItem("Tu Tiên/7d. Kiểm tra cấu hình build", priority = 73)]
        public static void ValidateMenu()
        {
            ApplyPlayerSettings(development: false, appBundle: false);

            var problems = Validate(out var notes);
            foreach (string n in notes) Debug.Log("[BuildCheck] " + n);

            if (problems.Count == 0)
                EditorDialogs.Info("Cấu hình OK", "Sẵn sàng build Android.\n\nChi tiết xem Console.");
            else
                EditorDialogs.Error("Có vấn đề", string.Join("\n", problems));
        }

        // ==================================================================
        //  ENTRY POINT CHO DÒNG LỆNH (batchmode)
        // ==================================================================

        /// <summary>
        /// Gọi từ `Unity -batchmode -quit -executeMethod`.
        ///
        /// QUY ƯỚC THOÁT CODE (rất quan trọng cho CI):
        ///   - `EditorApplication.Exit(0)` = thành công
        ///   - `EditorApplication.Exit(1)` = thất bại
        /// Nếu chỉ `return` thì Unity thoát với code 0 dù build fail → CI báo "xanh" sai.
        /// </summary>
        public static void BuildApkFromCommandLine()
        {
            ExecuteFromCommandLine(development: false, appBundle: false);
        }

        public static void BuildAabFromCommandLine()
        {
            ExecuteFromCommandLine(development: false, appBundle: true);
        }

        public static void BuildDevApkFromCommandLine()
        {
            ExecuteFromCommandLine(development: true, appBundle: false);
        }

        private static void ExecuteFromCommandLine(bool development, bool appBundle)
        {
            try
            {
                bool ok = development || appBundle
                    ? (appBundle ? BuildAab() : BuildApk(development: true))
                    : BuildApk(development: false);

                EditorApplication.Exit(ok ? 0 : 1);
            }
            catch (Exception e)
            {
                // In đầy đủ stack — CI chỉ có log để debug.
                Debug.LogError($"[BuildAndroid] Ngoại lệ: {e}");
                EditorApplication.Exit(1);
            }
        }

        // ==================================================================
        //  BUILD APK
        // ==================================================================

        public static bool BuildApk(bool development)
        {
            if (!PrepareBuild(development, appBundle: false)) return false;

            // Đọc từ PlayerSettings (không phải Application.version) để hoạt động cả khi
            // chưa vào Play Mode. `Application.version` trong batchmode trước Awake
            // có thể trả chuỗi rỗng trên một số bản Unity.
            string version = SafeVersion();
            string fileName = string.Format(ApkName, version);
            if (development) fileName = fileName.Replace(".apk", "-dev.apk");
            string outputPath = ResolveOutputPath(fileName);

            var options = new BuildPlayerOptions
            {
                scenes = CollectScenes(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development
                    ? BuildOptions.Development | BuildOptions.AllowDebugging
                    : BuildOptions.None,
            };

            Debug.Log($"[BuildAndroid] Bắt đầu build APK → {outputPath}");
            return RunBuild(options, development);
        }

        // ==================================================================
        //  BUILD AAB
        // ==================================================================

        public static bool BuildAab()
        {
            if (!PrepareBuild(development: false, appBundle: true)) return false;

            string version = SafeVersion();
            string outputPath = ResolveOutputPath(string.Format(AabName, version));

            var options = new BuildPlayerOptions
            {
                scenes = CollectScenes(),
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            Debug.Log($"[BuildAndroid] Bắt đầu build AAB → {outputPath}");
            return RunBuild(options, development: false);
        }

        // ==================================================================
        //  CHUẨN BỊ: Player Settings + kiểm tra
        // ==================================================================

        /// <summary>Đặt toàn bộ Player Settings cần thiết. Chạy TRƯỚC mỗi lần build.</summary>
        private static void ApplyPlayerSettings(bool development, bool appBundle)
        {
            // ----- Định danh -----
            // CHỈ điền khi đang trống. Nếu bạn đã đổi tên game / package trong Player Settings
            // thì tôn trọng — ghi đè vô điều kiện sẽ làm build sau "tự dưng đổi tên" rất khó hiểu.
            if (string.IsNullOrWhiteSpace(PlayerSettings.companyName))
                PlayerSettings.companyName = DefaultCompany;
            if (string.IsNullOrWhiteSpace(PlayerSettings.productName))
                PlayerSettings.productName = DefaultProduct;

            string currentId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (string.IsNullOrWhiteSpace(currentId))
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, DefaultPackageId);
            // KHÔNG gán `PlayerSettings.bundleVersion = Application.version` — đó là đọc rồi
            // ghi lại chính nó. Version đã có trong ProjectSettings.asset (`bundleVersion: 0.4.0`).
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, PlayerSettings.Android.bundleVersionCode);

            // ----- Màn hình: PORTRAIT (kiến trúc lai của Chương 1) -----
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.use32BitDisplayBuffer = true;

            // ----- API level -----
            // Ép int thay vì dùng enum `AndroidSdkVersions.AndroidApiLevel24`: tên enum đổi giữa các
            // bản Unity (AndroidApiLevel23 / 24 / 26…), còn GIÁ TRỊ SỐ thì cố định (24 = Android 7.0).
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // ----- Kiến trúc -----
            // CHỈ đặt khi chưa có gì (0). Nếu ProjectSettings đã khai báo (mặc định 3 =
            // ARMv7|ARM64) hoặc user đã gọi SetArm64Only() (2) thì GIỮ NGUYÊN lựa chọn đó.
            // Ghi đè vô điều kiện sẽ âm thầm phá ý định "chỉ ARM64" của người dùng.
            if (PlayerSettings.Android.targetArchitectures == 0)
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

            // ----- Backend: IL2CPP (Play Store bắt buộc khi có ARM64) -----
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);

            // ----- Nén texture cho Android (ASTC: nhỏ + chất lượng tốt trên GPU mobile) -----
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

            // ----- APK hay AAB -----
            EditorUserBuildSettings.buildAppBundle = appBundle;

            // ----- Development -----
            EditorUserBuildSettings.development = development;
            EditorUserBuildSettings.allowDebugging = development;
            EditorUserBuildSettings.connectProfiler = development;

            // ----- Cấu hình IL2CPP -----
            // Il2CppCompilerConfiguration: Debug = 0, Release = 1.
            PlayerSettings.SetIl2CppCompilerConfiguration(BuildTargetGroup.Android,
                (Il2CppCompilerConfiguration)(development ? 0 : 1));
            // ManagedStrippingLevel: Low cho dev (dễ debug), Medium cho release (giảm size).
            // Ép int vì tên mức có thể khác giữa các bản (Minimal/Low/Medium/High).
            PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android,
                (ManagedStrippingLevel)(development ? 1 : 2));

            // ----- Android cụ thể -----
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.forceSDCardPermission = false;
            // KHÔNG đặt `targetDevices` (obsolete) hay `blitType` (đã bị bỏ ở 2022.3) —
            // chỉ những API ổn định giữa các bản LTS mới được dùng ở đây.

            // ----- Màu sắc / API đồ hoạ: Gamma để pixel art không bị tối -----
            PlayerSettings.colorSpace = ColorSpace.Gamma;

            Debug.Log("[BuildAndroid] Đã áp PlayerSettings: portrait · API24 · IL2CPP · ARMv7+ARM64 · ASTC · " +
                      (appBundle ? "AAB" : "APK") + (development ? " (development)" : " (release)"));
        }

        /// <summary>Chỉ ARM64 — dùng trước khi upload Play Store (giảm ~30% size).</summary>
        public static void SetArm64Only()
        {
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            Debug.Log("[BuildAndroid] Đã chuyển sang ARM64-only.");
        }

        private static bool PrepareBuild(bool development, bool appBundle)
        {
            // ----- 1. Phải là project Android -----
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("[BuildAndroid] Đang chuyển platform sang Android (mất 1–3 phút lần đầu)…");
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildTargetGroup.Android, BuildTarget.Android);

                if (!switched)
                {
                    Debug.LogError("[BuildAndroid] Không chuyển được sang Android. " +
                                   "Mở File ▸ Build Settings kiểm tra Android Build Support đã cài chưa " +
                                   "(Unity Hub ▸ Installs ▸ Add Modules).");
                    return false;
                }
            }

            // ----- 2. Cấu hình import (atlas phải Read/Write, Point, không nén) -----
            // Nếu ai đó vừa clone repo, các .meta chưa có → Unity import mặc định
            // (không readable) → Sprite.Create fail → toàn bộ FX im lặng trên APK.
            // Cấu hình lại mỗi lần build là rẻ (chỉ reimport khi khác) và chống quên.
            AssetImportSetup.EnsureAll(markDone: true);

            // ----- 3. Áp PlayerSettings -----
            ApplyPlayerSettings(development, appBundle);

            // ----- 4. Scene: tự sinh nếu thiếu (không bắt user làm 6 bước bằng tay) -----
            if (CollectScenes().Length == 0)
            {
                Debug.Log("[BuildAndroid] Chưa có scene trong build — tự chạy pipeline sinh scene…");
                if (!PlayableSceneBuilder.EnsurePlayableScene())
                {
                    Debug.LogError("[BuildAndroid] KHÔNG có scene nào để build và tự sinh cũng thất bại.\n" +
                                   "Chạy tay để xem lỗi cụ thể: Tu Tiên ▸ 6. Tạo Scene Chơi Được (Demo)");
                    return false;
                }

                if (CollectScenes().Length == 0)
                {
                    Debug.LogError("[BuildAndroid] Đã sinh scene nhưng nó không nằm trong Build Settings.\n" +
                                   "Mở File ▸ Build Settings và thêm scene vào danh sách.");
                    return false;
                }
            }

            // ----- 5. Kiểm tra & in cảnh báo -----
            List<string> problems = Validate(out var notes);
            foreach (string n in notes) Debug.Log("[BuildCheck] " + n);

            if (problems.Count > 0)
            {
                // Lỗi cứng (chặn build) — chỉ những thứ chắc chắn hỏng.
                Debug.LogError("[BuildAndroid] Không thể build:\n  • " + string.Join("\n  • ", problems));
                return false;
            }

            return true;
        }

        /// <summary>
        /// Kiểm tra cấu hình. Trả về `problems` = lỗi chặn build, `notes` = thông tin/cảnh báo.
        /// Tách hai danh sách để không chặn build vì lý do "chỉ là gợi ý".
        /// </summary>
        private static List<string> Validate(out List<string> notes)
        {
            var problems = new List<string>();
            notes = new List<string>();

            // ----- Scene -----
            string[] scenes = CollectScenes();
            if (scenes.Length == 0)
            {
                problems.Add("Chưa có scene trong Build Settings. Chạy Tu Tiên ▸ 6 để sinh scene.");
            }
            else
            {
                notes.Add($"Scene: {scenes.Length} ({string.Join(", ", scenes.Select(Path.GetFileName))})");
            }

            // ----- Định danh -----
            string id = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            if (string.IsNullOrEmpty(id) || !id.Contains('.'))
                problems.Add("Application Identifier phải dạng com.congty.tengame");
            else
                notes.Add($"Package name: {id}");

            // ----- Kiến trúc + backend -----
            AndroidArchitecture arch = PlayerSettings.Android.targetArchitectures;
            if ((arch & AndroidArchitecture.ARM64) == 0)
                problems.Add("Thiếu ARM64 — Play Store từ 2019 bắt buộc có ARM64.");

            ScriptingImplementation backend =
                PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android);
            if (backend != ScriptingImplementation.IL2CPP)
                problems.Add("Scripting Backend phải là IL2CPP khi có ARM64.");

            notes.Add($"Kiến trúc: {arch} · Backend: {backend}");

            // ----- API level -----
            AndroidSdkVersions min = PlayerSettings.Android.minSdkVersion;
            if ((int)min < 24)
                problems.Add($"Min SDK {(int)min} < 24 — Android 7.0 là mức tối thiểu đã chốt của dự án.");
            else
                notes.Add($"Min SDK: {(int)min} · Target: {PlayerSettings.Android.targetSdkVersion}");

            // ----- Keystore (chỉ cảnh báo: vẫn build được bằng debug key) -----
            bool hasCustomKey = PlayerSettings.Android.useCustomKeystore;
            if (!hasCustomKey)
            {
                notes.Add("⚠ Chưa có keystore riêng → Unity ký bằng debug key. " +
                          "Bản test thì được; bản Play Store BẮT BUỘC có keystore (xem 07 §7.2).");
            }
            else
            {
                notes.Add($"Keystore: {Path.GetFileName(PlayerSettings.Android.keystoreName)}");
            }

            // ----- Graphics -----
            if (PlayerSettings.GetGraphicsAPIs(BuildTarget.Android).Length == 0)
                notes.Add("Graphics API: Automatic (Vulkan → OpenGLES3).");

            // ----- Atlas hiệu ứng phải readable -----
            string[] unreadable = AssetImportSetup.FindUnreadableAtlases();
            if (unreadable.Length > 0)
            {
                // Không chặn build (game vẫn chạy), nhưng phải cảnh báo RẤT rõ vì
                // triệu chứng là "Editor có FX, APK không có" — cực khó đoán nguyên nhân.
                notes.Add($"⚠ {unreadable.Length} atlas CHƯA bật Read/Write → hiệu ứng sẽ không chạy: " +
                          string.Join(", ", unreadable) +
                          " · Sửa: Tu Tiên ▸ 9. Cấu hình lại import");
            }
            else if (Directory.Exists("Assets/_Project/Resources/Atlas"))
            {
                notes.Add("Atlas hiệu ứng: readable ✓ (Pixel FX sẽ chạy trên máy thật)");
            }

            // ----- Icon -----
            if (PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Android).Length == 0)
                notes.Add("⚠ Chưa gán icon Android — Play Store yêu cầu icon 512×512. " +
                          "Chạy Tu Tiên ▸ 6b nếu cần sinh icon tạm.");

            return problems;
        }

        // ==================================================================
        //  SCENE
        // ==================================================================

        /// <summary>
        /// Lấy danh sách scene để build.
        ///
        /// Ưu tiên: (1) scene đã có trong EditorBuildSettings, (2) scene builder mặc định.
        /// Nhờ vậy user tự thêm scene của mình vào Build Settings là được dùng ngay.
        /// </summary>
        private static string[] CollectScenes()
        {
            var scenes = new List<string>();

            var configured = EditorBuildSettings.scenes;
            for (int i = 0; i < configured.Length; i++)
            {
                if (!configured[i].enabled) continue;
                if (!File.Exists(configured[i].path)) continue;
                scenes.Add(configured[i].path);
            }

            if (scenes.Count == 0 && File.Exists(BuilderScenePath))
                scenes.Add(BuilderScenePath);

            // Các scene bắt buộc khác (Chương 3 sẽ thêm Boot, MainMenu…)
            for (int i = 0; i < RequiredScenes.Length; i++)
            {
                if (scenes.Contains(RequiredScenes[i])) continue;
                if (File.Exists(RequiredScenes[i])) scenes.Add(RequiredScenes[i]);
            }

            return scenes.ToArray();
        }

        // ==================================================================
        //  CHẠY BUILD & BÁO CÁO
        // ==================================================================

        private static bool RunBuild(BuildPlayerOptions options, bool development)
        {
            DateTime start = DateTime.UtcNow;
            BuildReport report = BuildPipeline.BuildPlayer(options);
            TimeSpan elapsed = DateTime.UtcNow - start;

            BuildSummary summary = report.summary;
            bool ok = summary.result == BuildResult.Succeeded;

            if (ok)
            {
                double mb = summary.totalSize / (1024.0 * 1024.0);
                string path = summary.outputPath;

                Debug.Log($"[BuildAndroid] ✅ BUILD THÀNH CÔNG sau {elapsed.TotalSeconds:0}s\n" +
                          $"  File     : {path}\n" +
                          $"  Kích thước: {mb:0.0} MB\n" +
                          $"  Lỗi      : {summary.totalErrors} · Cảnh báo: {summary.totalWarnings}\n" +
                          (development ? "  (bản Development: có DebugConsole, chậm hơn ~20–40%)\n" : "") +
                          "  Cài lên máy: adb install -r \"" + path + "\"");

                // Mở thư mục chứa file — tiện cho người dùng lấy APK.
                if (!Application.isBatchMode)
                {
                    string dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir)) EditorUtility.RevealInFinder(dir);
                }
            }
            else
            {
                Debug.LogError($"[BuildAndroid] ❌ BUILD THẤT BẠI sau {elapsed.TotalSeconds:0}s · " +
                               $"result={summary.result} · lỗi={summary.totalErrors}\n" +
                               "Xem chi tiết trong Console hoặc Editor.log. " +
                               "Bảng lỗi thường gặp: docs/tu-tien/07-build-va-publish.md §7.3.2");
            }

            return ok;
        }

        /// <summary>
        /// Lấy version an toàn: ưu tiên PlayerSettings, fallback "0.0.0-dev" nếu rỗng.
        /// Dùng trong tên file nên KHÔNG được chứa ký tự lạ (khoảng trắng, dấu /).
        /// </summary>
        private static string SafeVersion()
        {
            string v = PlayerSettings.bundleVersion;
            if (string.IsNullOrWhiteSpace(v)) v = Application.version;
            if (string.IsNullOrWhiteSpace(v)) v = "0.0.0-dev";

            // Lọc ký tự không hợp lệ cho tên file (Windows cấm \ / : * ? " < > |).
            var sb = new System.Text.StringBuilder(v.Length);
            for (int i = 0; i < v.Length; i++)
                sb.Append(char.IsLetterOrDigit(v[i]) || v[i] == '.' || v[i] == '-' ? v[i] : '-');

            return sb.ToString();
        }

        private static string ResolveOutputPath(string fileName)
        {
            // Builds/Android tương đối với project root — KHÔNG đặt trong Assets (Unity sẽ import .apk).
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? ".";
            string dir = Path.Combine(projectRoot, BuildFolder);

            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, fileName);
        }

        // ==================================================================
        //  TIỆN ÍCH: build toàn bộ pipeline (sinh scene + build)
        // ==================================================================

        /// <summary>
        /// Pipeline hoàn chỉnh cho người mới: nếu chưa có scene thì sinh scene trước, rồi build APK.
        /// Dùng khi muốn "một nút là có APK" mà không cần biết thứ tự.
        /// </summary>
        [MenuItem("Tu Tiên/8. Pipeline đầy đủ: Sinh Scene → Build APK", priority = 80)]
        public static void FullPipeline()
        {
            bool ok = RunFullPipeline(development: false, appBundle: false);
            if (!ok && !Application.isBatchMode)
            {
                EditorDialogs.Error("Pipeline thất bại",
                    "Không tạo được APK. Xem Console để biết bước nào hỏng \n" +
                    "(import CSV → seed content → seed nhiệm vụ → sinh scene → build).");
            }
        }

        /// <summary>
        /// ENTRY POINT CHO CI — pipeline đầy đủ từ con số 0 tới file APK.
        ///
        /// Đây là method mà `tutien/build-apk.sh` và GitHub Actions gọi:
        ///   Unity -quit -batchmode -projectPath tutien/unity-project \
        ///         -executeMethod TuTien.EditorTools.BuildAndroid.FullPipelineFromCommandLine
        ///
        /// Làm được cả khi repo vừa clone: chưa có .meta, chưa có GameBalance.asset,
        /// chưa có scene, chưa có atlas readable.
        /// </summary>
        public static void FullPipelineFromCommandLine()
        {
            bool ok = false;
            try
            {
                ok = RunFullPipeline(development: false, appBundle: false);
            }
            catch (Exception e)
            {
                Debug.LogError($"[BuildAndroid] Ngoại lệ trong pipeline: {e}");
            }

            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Như trên nhưng bản Development (có DebugConsole, profiler).</summary>
        public static void FullPipelineDevFromCommandLine()
        {
            bool ok = false;
            try
            {
                ok = RunFullPipeline(development: true, appBundle: false);
            }
            catch (Exception e)
            {
                Debug.LogError($"[BuildAndroid] Ngoại lệ trong pipeline: {e}");
            }

            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>AAB chỉ ARM64 — nhỏ hơn ~30%, dùng khi publish Play Store.</summary>
        public static void FullPipelineAabArm64FromCommandLine()
        {
            bool ok = false;
            try
            {
                SetArm64Only();                     // phải gọi TRƯỚC PrepareBuild
                ok = RunFullPipeline(development: false, appBundle: true);
            }
            catch (Exception e)
            {
                Debug.LogError($"[BuildAndroid] Ngoại lệ trong pipeline: {e}");
            }

            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static void FullPipelineAabFromCommandLine()
        {
            bool ok = false;
            try
            {
                ok = RunFullPipeline(development: false, appBundle: true);
            }
            catch (Exception e)
            {
                Debug.LogError($"[BuildAndroid] Ngoại lệ trong pipeline: {e}");
            }

            EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Chuỗi bước: scene (tự sinh) → PlayerSettings → build. Trả true nếu có file ra.</summary>
        public static bool RunFullPipeline(bool development, bool appBundle)
        {
            // Bước 1: đảm bảo scene tồn tại (tự chạy import/seed nếu cần).
            if (!PlayableSceneBuilder.EnsurePlayableScene())
            {
                Debug.LogError("[BuildAndroid] Không sinh được scene. " +
                               "Xem log phía trên để biết bước nào hỏng.");
                return false;
            }

            // Bước 2: build (PrepareBuild sẽ áp PlayerSettings + validate lần nữa).
            return appBundle ? BuildAab() : BuildApk(development);
        }
    }
}
#endif
