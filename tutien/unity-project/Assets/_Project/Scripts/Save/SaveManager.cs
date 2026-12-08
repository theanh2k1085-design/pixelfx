using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace TuTien
{
    /// <summary>Lý do lưu – dùng để log và quyết định có toast hay không.</summary>
    public enum SaveReason { Manual, Auto, Breakthrough, AppPause, AppQuit }

    /// <summary>
    /// HỆ THỐNG LƯU / TẢI AN TOÀN CHO ANDROID.
    ///
    /// ĐỊNH DẠNG FILE (`save_v1.dat`) theo từng lớp:
    ///   [4 byte magic "TT01"] [1 byte version] [4 byte độ dài payload]
    ///   [payload = AES-256-CBC(JSON)] [16 byte IV] [32 byte SHA-256 checksum]
    ///
    ///   - AES dùng key sinh từ máy + mật khẩu cố định (PBKDF2) ⇒ người thường không sửa được.
    ///   - Checksum SHA-256 chống việc mở file sửa tay (kể cả giải mã được cũng phải khớp hash).
    ///   - Ghi qua FILE TẠM rồi Replace ⇒ không bao giờ mất save khi app bị kill giữa chừng.
    ///
    /// LƯU Ý BẢO MẬT: đây là chống "hack đơn giản", không phải bảo mật tuyệt đối.
    /// Với game offline 1 người, thế là đủ. Nếu có server, hãy xác thực save phía server.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        private const string Magic = "TT01";
        private const byte CurrentVersion = 1;
        private const string FileName = "save_v1.dat";
        private const string BackupName = "save_v1.bak";

        // Salt cố định cho PBKDF2. Đổi thành GUID riêng của bạn trước khi release.
        private const string Salt = "PIXEL_TU_TIEN_2026_SALT_#7f3a9c";
        private const string Password = "x9F2!tutIen@Pixel#Guardian";

        [Header("Cấu hình")]
        [Tooltip("Bật để lưu dạng JSON thường (debug trong Editor). Build Android luôn mã hoá.")]
        [SerializeField] private bool debugPlainJson;
        [SerializeField] private bool autoSaveOnPause = true;

        [Header("Tham chiếu dữ liệu")]
        [SerializeField] private CultivationManager cultivation;
        [SerializeField] private InventorySystem inventory;
        [SerializeField] private PlayerStatusEffects statusEffects;
        [SerializeField] private AlchemySystem alchemy;
        [SerializeField] private SettingsState settings = new SettingsState();

        private string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        private string BackupPath => Path.Combine(Application.persistentDataPath, BackupName);
        private static byte[] _key;
        private static byte[] _iv;

        public SaveData Current { get; private set; } = new SaveData();

        public event Action<SaveData> Loaded;
        public event Action<SaveReason> Saved;

        // ==================================================================

        private void Awake()
        {
            if (cultivation == null) cultivation = FindObjectOfType<CultivationManager>();
            if (inventory == null) inventory = FindObjectOfType<InventorySystem>();
            if (statusEffects == null) statusEffects = PlayerStatusEffects.Instance;
            if (alchemy == null) alchemy = FindObjectOfType<AlchemySystem>();
            BuildKey();
        }

        // ------------------------------------------------------------------
        //  KEY (sinh 1 lần / phiên chạy)
        // ------------------------------------------------------------------

        /// <summary>
        /// Sinh Key/IV từ PBKDF2 + máy. Dùng `Application.persistentDataPath` làm "yếu tố máy"
        /// để save chép sang máy khác sẽ không đọc được (chống share save giữa máy).
        /// </summary>
        private void BuildKey()
        {
            if (_key != null && _iv != null) return;
            string machine = SystemInfo.deviceUniqueIdentifier + "|" + Application.persistentDataPath.Length;
            using var kdf = new Rfc2898DeriveBytes(Password + machine, Encoding.UTF8.GetBytes(Salt), 50_000, HashAlgorithmName.SHA256);
            _key = kdf.GetBytes(32);
            _iv = kdf.GetBytes(16);
        }

        // ------------------------------------------------------------------
        //  SAVE
        // ------------------------------------------------------------------

        /// <summary>Thu thập dữ liệu từ các hệ thống → SaveData → mã hoá → ghi file.</summary>
        public void SaveGame(SaveReason reason)
        {
            try
            {
                Current = CaptureData();
                Current.meta.savedAtUtcTicks = DateTime.UtcNow.Ticks;
                Current.meta.version = CurrentVersion;
                Current.meta.saveCount++;

                string json = JsonUtility.ToJson(Current, prettyPrint: false);

                if (debugPlainJson && Application.isEditor)
                {
                    AtomicWrite(Encoding.UTF8.GetBytes(json));
                }
                else
                {
                    byte[] payload = Encrypt(json);
                    AtomicWrite(payload);
                }

                Saved?.Invoke(reason);
                EventBus.RaiseSaveCompleted();

                if (reason == SaveReason.Manual)
                    EventBus.RaiseToast("Đã lưu.");
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Lưu thất bại: {e}");
                EventBus.RaiseToast("Lưu thất bại! Kiểm tra dung lượng máy.");
            }
        }

        /// <summary>Ghi ra file tạm rồi thay thế (an toàn khi app bị kill giữa chừng).</summary>
        private void AtomicWrite(byte[] encryptedPayload)
        {
            // Trước khi ghi, đổi save cũ thành .bak (một lớp phục hồi).
            if (File.Exists(SavePath))
            {
                try { File.Copy(SavePath, BackupPath, overwrite: true); }
                catch (Exception) { /* bỏ qua: bản backup chỉ là tuỳ chọn */ }
            }

            string tmp = SavePath + ".tmp";
            using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            using (var bw = new BinaryWriter(fs))
            {
                byte[] checksum = Sha256(encryptedPayload);

                bw.Write(Encoding.ASCII.GetBytes(Magic));  // "TT01"
                bw.Write(CurrentVersion);
                bw.Write(encryptedPayload.Length);
                bw.Write(encryptedPayload);
                bw.Write(checksum);
                bw.Flush();
                fs.Flush(true);
            }

            // Replace nguyên tử trên Android (API 26+). Fallback: xoá + move.
            try { File.Replace(tmp, SavePath, null); }
            catch (PlatformNotSupportedException) { File.Delete(SavePath); File.Move(tmp, SavePath); }
            // Một số máy Android báo IOException khi replace ⇒ tự xử lý thủ công.
            catch (IOException)
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
            }
        }

        private SaveData CaptureData()
        {
            var data = Current ?? new SaveData();
            data.cultivation = cultivation != null ? cultivation.Capture() : data.cultivation;
            data.inventory = inventory != null ? inventory.Capture() : data.inventory;
            data.effects = statusEffects != null ? statusEffects.Capture() : data.effects;
            data.alchemy = alchemy != null ? alchemy.Capture() : data.alchemy;
            data.settings = settings;

            // Shop: chép số lượt mua (giữ lạm phát giá giữa các phiên).
            var shop = FindObjectOfType<ShopSystem>();
            if (shop != null) data.shopSoldCounts = shop.CaptureSoldCounts();

            // Nhiệm vụ: tiến độ từng mục tiêu (dùng khoá questId + chỉ số, không theo thứ tự mảng).
            var quests = FindObjectOfType<QuestManager>();
            if (quests != null) data.quests = quests.Capture();

            return data;
        }

        // ------------------------------------------------------------------
        //  LOAD
        // ------------------------------------------------------------------

        public void LoadGame()
        {
            try
            {
                SaveData loaded = LoadFromFile(SavePath);
                if (loaded == null)
                {
                    Debug.Log("[SaveManager] Không có save, tạo dữ liệu mới.");
                    Current = SaveData.CreateNew(DateTime.UtcNow.Ticks);
                }
                else Current = loaded;

                ApplyToSystems(Current);
                Loaded?.Invoke(Current);
            }
            catch (Exception e)
            {
                Debug.LogError($"[SaveManager] Load lỗi: {e.Message} — thử backup.");
                SaveData backup = null;
                try { backup = LoadFromFile(BackupPath); } catch { /* ignore */ }
                Current = backup ?? SaveData.CreateNew(DateTime.UtcNow.Ticks);
                ApplyToSystems(Current);
                if (backup != null) EventBus.RaiseToast("Save chính hỏng, đã phục hồi từ bản sao lưu.");
            }
        }

        private SaveData LoadFromFile(string path)
        {
            if (!File.Exists(path)) return null;

            byte[] raw = File.ReadAllBytes(path);
            // Tối thiểu: 4 magic + 1 version + 4 length + 32 checksum
            if (raw.Length < 41) throw new InvalidDataException("File quá ngắn.");

            string magic = Encoding.ASCII.GetString(raw, 0, 4);
            if (magic != Magic) throw new InvalidDataException("Sai magic số —— file không phải save của game.");

            byte version = raw[4];
            if (version > CurrentVersion) throw new InvalidDataException("Save từ phiên bản mới hơn — hãy cập nhật game.");

            int payloadLength = BitConverter.ToInt32(raw, 5);
            if (payloadLength <= 0 || raw.Length < 9 + payloadLength + 32) throw new InvalidDataException("Độ dài payload không hợp lệ.");

            byte[] payload = new byte[payloadLength];
            Buffer.BlockCopy(raw, 9, payload, 0, payloadLength);

            byte[] checksumExpected = new byte[32];
            Buffer.BlockCopy(raw, 9 + payloadLength, checksumExpected, 0, 32);
            byte[] checksumActual = Sha256(payload);
            if (!FixedEquals(checksumExpected, checksumActual))
                throw new InvalidDataException("Checksum sai — file save đã bị chỉnh sửa.");

            string json = debugPlainJson && Application.isEditor
                ? Encoding.UTF8.GetString(payload)
                : Decrypt(payload);

            if (string.IsNullOrEmpty(json) || json[0] != '{')
                throw new InvalidDataException("Giải mã thất bại (sai máy hoặc sai key).");

            var data = JsonUtility.FromJson<SaveData>(json);
            if (data == null) throw new InvalidDataException("JSON hỏng.");
            return data;
        }

        private void ApplyToSystems(SaveData data)
        {
            if (data == null) return;

            // Nhiệm vụ nạp TRƯỚC: EvaluateInstantObjectives cần biết cảnh giới/túi đồ cũ…
            // nhưng tiến độ đã lưu là chính xác, nên chỉ cần Restore là đủ. Đặt trước để
            // QuestManager.Restore có _byId sẵn (BuildIndex đã chạy trong Awake).
            var questManager = FindObjectOfType<QuestManager>();
            if (questManager != null) questManager.Restore(data.quests);

            if (cultivation != null) cultivation.Restore(data.cultivation);
            if (inventory != null) inventory.Restore(data.inventory);
            if (statusEffects != null) statusEffects.Restore(data.effects);
            if (alchemy != null) alchemy.Restore(data.alchemy);
            settings = data.settings ?? new SettingsState();

            // Shop: lưu số lượt mua để giá không "reset" qua mỗi phiên (chống exploit mua rẻ).
            var shop = FindObjectOfType<ShopSystem>();
            if (shop != null) shop.RestoreSoldCounts(data.shopSoldCounts);

            // Áp audio / haptics / FPS ngay.
            ApplySettings();
        }

        public void ApplySettings()
        {
            AudioListener.volume = settings.masterVolume;
            if (GameManager.Instance != null && GameManager.Instance.Balance != null)
                Application.targetFrameRate = settings.batterySaver
                    ? GameManager.Instance.Balance.idleFrameRate
                    : GameManager.Instance.Balance.combatFrameRate;
        }

        public SettingsState Settings => settings;
        public void SetSettings(SettingsState s) { settings = s; ApplySettings(); }

        // ------------------------------------------------------------------
        //  MÃ HOÁ
        // ------------------------------------------------------------------

        private static byte[] Encrypt(string plain)
        {
            using var aes = Aes.Create();
            aes.Key = _key;
            aes.IV = _iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using var enc = aes.CreateEncryptor(_key, _iv);
            byte[] data = Encoding.UTF8.GetBytes(plain);
            return enc.TransformFinalBlock(data, 0, data.Length);
        }

        private static string Decrypt(byte[] cipher)
        {
            using var aes = Aes.Create();
            aes.Key = _key;
            aes.IV = _iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using var dec = aes.CreateDecryptor(_key, _iv);
            byte[] data = dec.TransformFinalBlock(cipher, 0, cipher.Length);
            return Encoding.UTF8.GetString(data);
        }

        private static byte[] Sha256(byte[] data)
        {
            using var sha = SHA256.Create();
            return sha.ComputeHash(data);
        }

        /// <summary>So sánh mảng theo thời gian hằng (chống timing attack) — dù gần như không cần ở offline game.</summary>
        private static bool FixedEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        // ------------------------------------------------------------------
        //  TIỆN ÍCH KHÁC
        // ------------------------------------------------------------------

        public void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            Current = SaveData.CreateNew(DateTime.UtcNow.Ticks);
            EventBus.RaiseToast("Đã xoá save.");
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused && autoSaveOnPause) SaveGame(SaveReason.AppPause);
        }
    }

    // =====================================================================
    //  DỮ LIỆU SAVE – [Serializable], TẤT CẢ FIELD PUBLIC để JsonUtility đọc.
    //  Giữ phẳng (flat) để dễ migrate phiên bản sau này.
    // =====================================================================

    [Serializable]
    public class SaveData
    {
        public SaveMeta meta = new SaveMeta();
        public CultivationState cultivation = new CultivationState();
        public InventoryState inventory = new InventoryState();
        public StatusEffectsState effects = new StatusEffectsState();
        public AlchemyState alchemy = new AlchemyState();
        public SettingsState settings = new SettingsState();
        [Tooltip("Số lượt đã mua ở ShopSystem — giữ lạm phát giá giữa các phiên chơi.")]
        public int[] shopSoldCounts = new int[0];

        [Tooltip("Tiến độ nhiệm vụ (đang theo / đã xong / từng mục tiêu).")]
        public QuestSaveState quests = new QuestSaveState();

        public static SaveData CreateNew(long nowTicks) => new SaveData
        {
            meta = new SaveMeta { createdAtUtcTicks = nowTicks, savedAtUtcTicks = nowTicks, version = 1, saveCount = 0 },
            cultivation = new CultivationState(),
            inventory = new InventoryState(),
            effects = new StatusEffectsState(),
            alchemy = new AlchemyState(),
            settings = new SettingsState(),
            shopSoldCounts = new int[0],
            quests = new QuestSaveState(),
        };
    }

    [Serializable]
    public class SaveMeta
    {
        public byte version;
        public long createdAtUtcTicks;
        public long savedAtUtcTicks;
        public int saveCount;
        public string playerName = "Đạo Hữu";
    }

    [Serializable]
    public class SettingsState
    {
        public float masterVolume = 0.8f; // 0..1, set từ UI Settings
        public float musicVolume = 0.6f;  // 0..1
        public bool hapticsEnabled = true;
        public bool batterySaver;      // 30 FPS
        public bool autoCultivateOffline = true;
        public int languageIndex;      // 0 = tiếng Việt
    }
}
