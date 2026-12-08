using System;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// TRÁI TIM CỦA GAME: quản lý tu luyện thời gian thực, tu luyện offline,
    /// vòng lặp đột phá (bậc nhỏ) và mở màn độ kiếp (ải lớn).
    ///
    /// LUỒNG DỮ LIỆU:
    ///   Update() → hấp thụ tu vi → đủ thì đẩy sang TryBreakthrough() →
    ///   nếu là ải lớn: khởi động TribulationStateMachine (độ kiếp) →
    ///   thắng: ApplyStageUp() (gọi CharacterStats.ApplyStage) + EventBus
    ///
    /// TỐI ƯU:
    ///   - Không cấp phát trong Update (không LINQ, không string concat mỗi frame).
    ///   - Thanh Tu Vi chỉ phát sự kiện khi giá trị đổi ≥ 0.5% hoặc mỗi 0.1 s.
    ///   - Tu vi offline tính 1 lần lúc khởi động, không tick mỗi giây.
    /// </summary>
    public class CultivationManager : MonoBehaviour
    {
        // ----- Config -----
        [Header("Tham chiếu")]
        [SerializeField] private CharacterStats stats;
        [SerializeField] private GameBalance balance;

        // ----- Trạng thái tu luyện -----
        [SerializeField] private int globalStage = 1;
        [SerializeField] private float currentCultivation;
        [SerializeField] private float manualMultiplier = 1f;
        [SerializeField] private SpiritDensity density = SpiritDensity.Thuong;
        [SerializeField] private bool isMeditating;

        // ----- Linh căn (bốc 1 lần / load từ save) -----
        [SerializeField] private SpiritRootSnapshot spiritRoot;
        [SerializeField] private bool hasSpiritRoot;

        // ----- Tu luyện offline -----
        [SerializeField] private long lastActiveUtcTicks;   // mốc thời gian UTC lúc rời game
        [SerializeField] private bool offlinePending;

        // ----- Hồi máu khi thiền -----
        [SerializeField] private float meditationHealPerSecond = 0.02f;

        // ----- Cache -----
        private float _uiTimer;
        private float _lastReportedProgress = -1f;
        private float _gainPerSecond;
        private RealmSO _currentRealm;
        private int _stageInRealm;
        private RealmSO.SubStage _currentSub;
        private TribulationStateMachine _tribulation;
        private float _meditationSeconds;   // bộ đếm để báo nhiệm vụ theo từng giây

        // ----- Public -----
        public int GlobalStage => globalStage;
        public float CurrentCultivation => currentCultivation;
        public float RequiredCultivation => _currentSub != null ? _currentSub.requiredCultivation : 100f;
        public SpiritRootSnapshot SpiritRoot => spiritRoot;
        public bool IsMeditating => isMeditating;
        public bool IsTribulationActive => _tribulation != null && _tribulation.IsRunning;
        public CultivationBalance Balance => balance != null ? balance.cultivation : null;

        // ==================================================================

        private void Awake()
        {
            if (stats == null) stats = GetComponent<CharacterStats>();
            if (balance == null) balance = GameManager.Instance != null ? GameManager.Instance.Balance : GameBalance.LoadOrDefault(null);
            // Thứ tự ưu tiên tìm "đạo trường" lôi kiếp:
            //   1. Component cùng GameObject (gắn tay vào Player — đơn giản nhất).
            //   2. GameObject "TribulationDirector" trong scene (nơi gán sẵn FX + CameraShaker).
            //   3. Tự tạo — CHỈ để game không crash; khi đó FX phải tìm bằng FindObjectOfType.
            _tribulation = GetComponent<TribulationStateMachine>();
            if (_tribulation == null) _tribulation = FindObjectOfType<TribulationStateMachine>();
            if (_tribulation == null)
            {
                _tribulation = gameObject.AddComponent<TribulationStateMachine>();
                Debug.LogWarning("[CultivationManager] Không tìm thấy TribulationStateMachine — đã tự tạo. " +
                                 "Hãy gắn component này vào scene và gán stormCloudFx/cameraShaker trong Inspector.");
            }
        }

        /// <summary>
        /// Gọi MỘT LẦN sau khi SaveManager.LoadGame() nạp dữ liệu vào các trường.
        /// Nếu là người chơi mới, bốc linh căn + dùng item tân thủ.
        /// </summary>
        public void InitializeFromSave()
        {
            if (!hasSpiritRoot)
            {
                int seed = balance != null && balance.fixedRootSeed != 0
                    ? balance.fixedRootSeed
                    : Environment.TickCount;
                spiritRoot = SpiritRootSO.Roll(seed);
                hasSpiritRoot = true;
                EventBus.RaiseSpiritRootAssigned(spiritRoot);
            }

            RecalculateCurrentStage();
            ApplyStatsForStage(false);
            _gainPerSecond = ComputeGainPerSecond();

            // Tu luyện offline: nếu có mốc cũ thì tính bù.
            if (lastActiveUtcTicks > 0 && offlinePending)
                ApplyOfflineProgress(lastActiveUtcTicks);

            UpdateDisplay(force: true);
        }

        private void Update()
        {
            if (IsTribulationActive) return; // độ kiếp khoá tu luyện thường

            float dt = Time.deltaTime;
            if (dt <= 0f) return; // game đang pause

            // ----- 1. Tính tốc độ tu luyện hiện tại -----
            _gainPerSecond = ComputeGainPerSecond();

            // ----- 2. Cộng tu vi (không cộng khi đã đủ — chờ người chơi bấm Đột Phá) -----
            if (currentCultivation < RequiredCultivation)
            {
                currentCultivation += _gainPerSecond * dt;
            }

            // ----- 3. Hồi máu khi thiền -----
            if (isMeditating && stats != null && !stats.IsDead)
                stats.Heal(stats.GetStat(StatType.MaxHealth) * meditationHealPerSecond * dt);

            // ----- 3b. Báo giây tĩnh tọa cho hệ nhiệm vụ (mục tiêu "thiền N giây") -----
            // Cộng theo TỪNG GIÂY thay vì mỗi frame: tránh gọi event 60 lần/giây và tránh
            // sai số khi game bị hạ FPS ở chế độ tiết kiệm pin.
            if (isMeditating)
            {
                _meditationSeconds += dt;
                while (_meditationSeconds >= 1f)
                {
                    _meditationSeconds -= 1f;
                    if (QuestManager.Instance != null) QuestManager.Instance.ReportMeditationSecond();
                }
            }
            else
            {
                _meditationSeconds = 0f;
            }

            // ----- 4. UI: phát sự kiện có tiết chế -----
            _uiTimer += dt;
            if (_uiTimer >= 0.1f)
            {
                _uiTimer = 0f;
                UpdateDisplay(false);
            }
        }

        // ------------------------------------------------------------------
        //  TÍNH TỐC ĐỘ
        // ------------------------------------------------------------------

        public float ComputeGainPerSecond()
        {
            if (balance == null || balance.cultivation == null) return 1f;
            var b = balance.cultivation;

            bool meditating = isMeditating;
            return b.ComputeGainPerSecond(
                globalStage,
                spiritRoot.Multiplier <= 0f ? 1f : spiritRoot.Multiplier,
                manualMultiplier,
                density,
                meditating,
                ComputeOtherBonus());
        }

        /// <summary>
        /// Các bonus ngoài công thức chuẩn: buff đan dược, trạng thái tông môn, …
        /// Hiện tại: +20% nếu đã có "Tụ Linh Trận" (cờ trên InventorySystem), trừ khi Đạo Thương.
        /// </summary>
        private float ComputeOtherBonus()
        {
            float bonus = 1f;
            if (PlayerStatusEffects.Instance != null)
            {
                bonus *= PlayerStatusEffects.Instance.CultivationMultiplier;
            }
            return bonus;
        }

        // ------------------------------------------------------------------
        //  BẬT / TẮT THIỀN
        // ------------------------------------------------------------------

        /// <summary>Bật ngồi thiền (do PlayerController gọi khi bấm nút Thiền và đứng yên).</summary>
        public void SetMeditating(bool value)
        {
            if (isMeditating == value) return;
            isMeditating = value;
            if (value) PlayerStatusEffects.Instance?.StopRegen();
            UpdateDisplay(force: true);
            EventBus.RaiseToast(value ? "Ngươi ngồi xuống, linh khí xung quanh tụ lại…" : "Ngươi đứng dậy.");
        }

        /// <summary>Đổi môi trường linh khí (khi vào động phủ / phúc địa).</summary>
        public void SetDensity(SpiritDensity d)
        {
            density = d;
            UpdateDisplay(force: true);
        }

        /// <summary>Đặt hệ số công pháp chủ tu (gọi khi trang bị đổi).</summary>
        public void SetManualMultiplier(float multiplier)
        {
            manualMultiplier = Mathf.Max(0.1f, multiplier);
            UpdateDisplay(force: true);
        }

        // ------------------------------------------------------------------
        //  ĐỘT PHÁ (BẬC NHỎ + KIỂM TRA ẢI LỚN)
        // ------------------------------------------------------------------

        /// <summary>Người chơi bấm nút "Đột Phá". Trả về false nếu chưa đủ tu vi.</summary>
        public bool TryBreakthrough()
        {
            if (IsTribulationActive) return false;
            if (currentCultivation < RequiredCultivation) return false;
            if (_currentSub == null) return false;

            // Ải lớn nằm ở BẬC ĐẦU của realm đích: ví dụ đang ở Luyện Khí Tầng 9 (bậc 10),
            // bậc kế tiếp là Trúc Cơ Sơ kỳ (bậc 11) — bậc 11 có isMajorGate = true.
            // ⇒ phải xét BẬC KẾ TIẾP, không phải bậc hiện tại.
            RealmSO.SubStage nextSub = balance != null
                ? balance.ResolveStage(globalStage + 1, out _, out _)
                : null;

            if (nextSub != null && nextSub.isMajorGate && nextSub.tribulation != TribulationType.KhongCo)
            {
                // Ải lớn: mở màn độ kiếp (TribulationStateMachine lo toàn bộ).
                StartMajorTribulation(nextSub);
                return true;
            }

            // Ải nhỏ: tỉ lệ gần như chắc chắn, nhưng vẫn có 5% "tẩu hỏa" nhẹ nếu tu vi sát ngưỡng.
            float chance = balance != null && balance.cultivation != null
                ? balance.cultivation.minorBreakthroughBaseRate
                : 1f;

            if (UnityEngine.Random.value <= chance)
            {
                ApplyStageUp();
                var result = new BreakthroughResult
                {
                    Success = true, MajorGate = false, NewStage = globalStage,
                    Message = "Đột phá thành công!"
                };
                EventBus.RaiseBreakthroughResolved(result);
                EventBus.RaiseToast(result.Message);
            }
            else
            {
                var result = new BreakthroughResult
                {
                    Success = false, MajorGate = false, NewStage = globalStage,
                    Message = "Khí tức bất ổn, đột phá thất bại (mất 10% tu vi)."
                };
                currentCultivation *= 0.9f;
                EventBus.RaiseBreakthroughResolved(result);
                EventBus.RaiseToast(result.Message);
            }
            UpdateDisplay(force: true);
            return true;
        }

        private void StartMajorTribulation(RealmSO.SubStage gate)
        {
            if (_tribulation == null) return;

            float daoTam = PlayerStatusEffects.Instance != null ? PlayerStatusEffects.Instance.DaoTam01 : 0f;
            int pills = PlayerStatusEffects.Instance != null ? PlayerStatusEffects.Instance.ConsumeBreakthroughPills() : 0;
            int guardians = PlayerStatusEffects.Instance != null ? PlayerStatusEffects.Instance.GuardianTreasureCount : 0;
            bool formation = PlayerStatusEffects.Instance != null && PlayerStatusEffects.Instance.HasLightningFormation;

            _tribulation.Begin(this, stats, gate, daoTam, pills, guardians, formation);
        }

        /// <summary>Được gọi bởi TribulationStateMachine khi kết thúc (thành công/thất bại).</summary>
        public void OnTribulationFinished(bool success, bool wasMajorGate)
        {
            if (success)
            {
                ApplyStageUp();
                var result = new BreakthroughResult
                {
                    Success = true, MajorGate = wasMajorGate, NewStage = globalStage,
                    Message = $"Độ kiếp thành công! Ngươi đã bước vào {CurrentStageName()}."
                };
                EventBus.RaiseBreakthroughResolved(result);
                EventBus.RaiseToast(result.Message);
            }
            else
            {
                ApplyTribulationFailure();
                var result = new BreakthroughResult
                {
                    Success = false, MajorGate = wasMajorGate, NewStage = globalStage,
                    Message = "Độ kiếp thất bại! Ngươi tẩu hỏa nhập ma."
                };
                EventBus.RaiseBreakthroughResolved(result);
                EventBus.RaiseToast(result.Message);
            }
            UpdateDisplay(force: true);
        }

        // ------------------------------------------------------------------
        //  ÁP DỤNG THAY ĐỔI CẢNH GIỚI
        // ------------------------------------------------------------------

        /// <summary>Tăng 1 bậc, trừ tu vi, gán chỉ số, phát sự kiện.</summary>
        public void ApplyStageUp()
        {
            int oldStage = globalStage;
            currentCultivation = Mathf.Max(0f, currentCultivation - RequiredCultivation);

            int total = balance != null ? balance.TotalStages : 42;
            globalStage = Mathf.Min(globalStage + 1, total);

            RecalculateCurrentStage();
            ApplyStatsForStage(true);

            // Cập nhật số phi kiếm theo đại cảnh giới mới (Luyện Khí 1 → Nguyên Anh 9).
            if (stats != null)
            {
                var swords = stats.GetComponent<FlyingSwordController>();
                if (swords != null && _currentRealm != null) swords.OnRealmChanged(_currentRealm);
            }

            EventBus.RaiseStageChanged(oldStage, globalStage);
            UpdateDisplay(force: true);

            // Hiệu ứng thăng cảnh giới (dùng pixelfx via UnityFxLoader).
            if (FxSpawner.Instance != null)
                FxSpawner.Instance.SpawnLoopingAt("FxBlessing", stats.transform.position, 3f);
        }

        /// <summary>Gán chỉ số gốc theo bậc mới. ApplyStage đã tự Recalculate + hồi đầy.</summary>
        private void ApplyStatsForStage(bool resetResources)
        {
            if (stats == null || _currentSub == null) return;
            stats.ApplyStage(globalStage, _currentSub, spiritRoot.Primary);
            // resetResources hiện luôn = true ở các luồng đột phá/quay lại save; giữ tham số
            // để sau này có thể gán chỉ số "không hồi máu" (ví dụ khi bị đánh rớt bậc).
            if (!resetResources) { /* ApplyStage đã hồi đầy; muốn không hồi thì gọi stats.Recalculate(false) sau khi kẹp */ }
        }

        private void RecalculateCurrentStage()
        {
            if (balance == null) { _currentSub = new RealmSO.SubStage { requiredCultivation = 100f, name = "Phàm Nhân" }; return; }
            _currentSub = balance.ResolveStage(globalStage, out _currentRealm, out _stageInRealm);
            if (_currentSub == null) _currentSub = new RealmSO.SubStage { requiredCultivation = 100f, name = "Phàm Nhân" };
        }

        private void ApplyTribulationFailure()
        {
            var b = balance != null ? balance.cultivation : null;

            currentCultivation *= 1f - (b != null ? b.failureCultivationLoss : 0.5f);
            int drop = b != null ? Mathf.Max(1, b.failureStageDrop) : 1;
            globalStage = Mathf.Max(1, globalStage - drop);
            RecalculateCurrentStage();
            ApplyStatsForStage(true);

            if (PlayerStatusEffects.Instance != null && b != null)
                PlayerStatusEffects.Instance.ApplyDaoThuong(b.daoThuongMinutes * 60f, b.daoThuongPenalty);

            if (stats != null) stats.Revive(0.3f); // sống dậy với 30% máu
            EventBus.RaisePlayerDebuffChanged("DaoThuong", b != null ? b.daoThuongMinutes * 60f : 600f);
        }

        // ------------------------------------------------------------------
        //  TU LUYỆN OFFLINE
        // ------------------------------------------------------------------

        /// <summary>GameManager gọi khi app bị pause: ghi mốc UTC.</summary>
        public void MarkOfflineStart()
        {
            lastActiveUtcTicks = DateTime.UtcNow.Ticks;
            offlinePending = true;
        }

        /// <summary>GameManager gọi khi quay lại app (không kill process).</summary>
        public void ApplyOfflineProgressOnResume()
        {
            if (!offlinePending || lastActiveUtcTicks <= 0) return;
            ApplyOfflineProgress(lastActiveUtcTicks);
        }

        /// <summary>
        /// Tính tu vi nhận được trong thời gian vắng mặt.
        /// Dùng DateTime.UtcNow (không bị ảnh hưởng múi giờ). Chống chỉnh đồng hồ:
        /// nếu thời gian âm hoặc vô lý (> 1 năm) thì bỏ qua.
        /// </summary>
        private void ApplyOfflineProgress(long lastTicks)
        {
            offlinePending = false;
            if (balance == null || balance.cultivation == null) return;

            DateTime last = new DateTime(lastTicks, DateTimeKind.Utc);
            double seconds = (DateTime.UtcNow - last).TotalSeconds;

            if (seconds < 60) return;                 // vắng < 1 phút: không báo
            if (seconds > 365 * 86400) seconds = 0;   // đồng hồ bị lùi/vô lý: bỏ qua

            float gain = balance.cultivation.ComputeOfflineGain(
                globalStage, spiritRoot.Multiplier, manualMultiplier, density, seconds,
                out long counted, out bool capped);

            // Cộng dồn và "tràn" sang bậc kế nếu vượt ngưỡng (không mất tu vi oan).
            // Tối đa 3 bậc / lần bế quan để tránh nhảy quá xa nếu để máy lâu.
            float remaining = gain;
            int guard = 0;
            while (remaining > 0f && guard++ < 3 && currentCultivation + remaining >= RequiredCultivation)
            {
                // KHÔNG tự vượt ải lớn khi offline: người chơi phải chủ động độ kiếp.
                RealmSO.SubStage nextSub = balance != null ? balance.ResolveStage(globalStage + 1, out _, out _) : null;
                bool nextIsGate = nextSub != null && nextSub.isMajorGate && nextSub.tribulation != TribulationType.KhongCo;
                if (nextIsGate)
                {
                    // Dừng ngay dưới ngưỡng: tu vi đầy nhưng chờ người chơi bấm Đột Phá.
                    currentCultivation = RequiredCultivation;
                    remaining = 0f;
                    break;
                }

                float needed = RequiredCultivation - currentCultivation;
                remaining -= needed;
                ApplyStageUp();
            }
            if (remaining > 0f)
                currentCultivation = Mathf.Min(currentCultivation + remaining, RequiredCultivation);

            var report = new OfflineReport
            {
                OfflineSeconds = (long)seconds,
                CountedSeconds = counted,
                CultivationGained = gain,
                Capped = capped,
                Title = capped
                    ? $"Bế quan {counted / 3600f:0.#} giờ (đã chạm trần {balance.cultivation.offlineCapHours} giờ):"
                    : $"Bế quan {counted / 3600f:0.#} giờ:"
            };

            UpdateDisplay(force: true);
            EventBus.RaiseOfflineReportReady(report);
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        /// <summary>
        /// DEBUG (Dev build): nhảy +1 bậc không cần đủ tu vi, KHÔNG mở độ kiếp.
        /// Dùng để test nhanh cảnh giới cuối. Không ảnh hưởng save thật — chỉ nhớ xoá save sau khi test.
        /// Bọc trong #if để bản release KHÔNG chứa hàm này (không thể bị gọi từ mod/injection).
        /// </summary>
        public void DebugForceStageUp()
        {
            if (balance == null) return;
            RealmSO.SubStage next = balance.ResolveStage(globalStage + 1, out _, out _);
            if (next == null) return;
            ApplyStageUp();
        }
#endif

        /// <summary>Cộng tu vi từ nguồn ngoài (đan dược, nhiệm vụ). Đi qua event để UI cập nhật.</summary>
        public void AddCultivation(float amount)
        {
            if (amount <= 0f) return;
            currentCultivation += amount;
            UpdateDisplay(force: true);
        }

        // ------------------------------------------------------------------
        //  NÂNG CẤP PHÁP BẢO (+1 → +15) — xem docs/03-so-lieu.md §3.5
        // ------------------------------------------------------------------

        /// <summary>
        /// Chi phí nâng cấp cấp `nextLevel` (1..15). Công thức: 50 × 1.55^(nextLevel−1).
        /// Để static để UI hiển thị được mà không cần instance.
        /// </summary>
        public static int UpgradeCost(int nextLevel)
        {
            return Mathf.RoundToInt(50f * Mathf.Pow(1.55f, Mathf.Max(1, nextLevel) - 1));
        }

        /// <summary>Tỉ lệ thành công: max(0.35, 0.95 − 0.04×(nextLevel−1)).</summary>
        public static float UpgradeSuccessChance(int nextLevel)
        {
            return Mathf.Clamp(0.95f - 0.04f * (Mathf.Max(1, nextLevel) - 1), 0.35f, 0.95f);
        }

        /// <summary>
        /// Thử nâng cấp trang bị đang mặc. Trả về true nếu thành công.
        /// Tiêu linh thạch dù thành công hay thất bại (chỉ mất tiền, KHÔNG mất trang bị).
        /// `out` message để UI popup hiển thị.
        /// </summary>
        public bool TryUpgradeWeapon(int currentPlus, out int newPlus, out string message)
        {
            newPlus = currentPlus;
            var inv = GameManager.Instance != null ? GameManager.Instance.Inventory : FindObjectOfType<InventorySystem>();
            if (inv == null) { message = "Không tìm thấy túi đồ."; return false; }
            if (currentPlus >= 15) { message = "Pháp bảo đã đạt +15 (tối đa)."; return false; }

            int next = currentPlus + 1;
            int cost = UpgradeCost(next);
            if (!inv.SpendSpiritStones(cost))
            {
                message = $"Cần {cost} linh thạch để nâng cấp +{next}.";
                return false;
            }

            float chance = UpgradeSuccessChance(next);
            if (UnityEngine.Random.value <= chance)
            {
                newPlus = next;
                ApplyWeaponPlusBuff(currentPlus, newPlus);
                message = $"Nâng cấp thành công +{newPlus}! (tỉ lệ {chance * 100f:0}%)";
                return true;
            }

            message = $"Nâng cấp +{next} thất bại — mất {cost} linh thạch, pháp bảo vẫn nguyên vẹn.";
            return false;
        }

        /// <summary>
        /// Cộng/trừ modifier theo cấp "+" của pháp bảo: mỗi cấp +3% Công, +2% Thủ.
        /// Dùng Source = chính CultivationManager (không phải ItemSO) để gỡ riêng khi nâng cấp lại.
        /// </summary>
        private void ApplyWeaponPlusBuff(int oldPlus, int newPlus)
        {
            if (stats == null) return;
            stats.RemoveModifiersFrom(this);

            // oldPlus giữ lại để sau này trừ UI animation; công thức chỉ dùng newPlus.
            _ = oldPlus;
            float attackPercent = newPlus * 0.03f;
            float defensePercent = newPlus * 0.02f;
            if (attackPercent > 0f)
                stats.AddModifier(new StatModifier(StatType.Attack, ModifierKind.Percent, attackPercent, this));
            if (defensePercent > 0f)
                stats.AddModifier(new StatModifier(StatType.Defense, ModifierKind.Percent, defensePercent, this));
        }

        // ------------------------------------------------------------------
        //  UI SNAPSHOT
        // ------------------------------------------------------------------

        private void UpdateDisplay(bool force)
        {
            if (!force && Mathf.Abs(RequiredCultivation <= 0f ? 0f : currentCultivation / RequiredCultivation - _lastReportedProgress) < 0.002f)
            {
                // vẫn cần cập nhật khi trạng thái (thiền/không) đổi; đoán rẻ bằng so sánh 0.2%
                return;
            }
            _lastReportedProgress = RequiredCultivation <= 0f ? 0f : Mathf.Clamp01(currentCultivation / RequiredCultivation);

            var snapshot = new CultivationSnapshot
            {
                GlobalStage = globalStage,
                RealmName = _currentRealm != null ? _currentRealm.displayName : "Phàm Nhân",
                StageName = _currentSub != null ? _currentSub.name : "",
                Current = currentCultivation,
                Required = RequiredCultivation,
                RatePerSecond = _gainPerSecond,
                IsMeditating = isMeditating,
                IsTribulation = IsTribulationActive,
            };
            EventBus.RaiseCultivationChanged(snapshot);
        }

        public string CurrentStageName()
        {
            string realm = _currentRealm != null ? _currentRealm.displayName : "Phàm Nhân";
            string sub = _currentSub != null ? _currentSub.name : "";
            return string.IsNullOrEmpty(sub) || sub == realm ? realm : realm + " · " + sub;
        }

        // ------------------------------------------------------------------
        //  SAVE / LOAD HOOK
        // ------------------------------------------------------------------

        /// <summary>Chụp dữ liệu để SaveManager ghi xuống JSON (struct nhỏ, không serialize MonoBehaviour).</summary>
        public CultivationState Capture()
        {
            return new CultivationState
            {
                GlobalStage = globalStage,
                CurrentCultivation = currentCultivation,
                HasSpiritRoot = hasSpiritRoot,
                RootQuality = spiritRoot.Quality,
                RootMultiplier = spiritRoot.Multiplier,
                RootPrimary = spiritRoot.Primary,
                RootSecondary = spiritRoot.Secondary,
                RootTertiary = spiritRoot.Tertiary,
                RootSeed = spiritRoot.Seed,
                RootDisplayName = spiritRoot.DisplayName,
                ManualMultiplier = manualMultiplier,
                Density = (int)density,
                LastActiveUtcTicks = DateTime.UtcNow.Ticks,
            };
        }

        public void Restore(CultivationState state)
        {
            if (state == null) return;
            globalStage = Mathf.Max(1, state.GlobalStage);
            currentCultivation = Mathf.Max(0f, state.CurrentCultivation);
            hasSpiritRoot = state.HasSpiritRoot;
            spiritRoot = new SpiritRootSnapshot
            {
                Quality = (SpiritRootQuality)state.RootQuality,
                Multiplier = state.RootMultiplier <= 0f ? 1f : state.RootMultiplier,
                Primary = (SpiritElement)state.RootPrimary,
                Secondary = (SpiritElement)state.RootSecondary,
                Tertiary = (SpiritElement)state.RootTertiary,
                Seed = state.RootSeed,
                DisplayName = state.RootDisplayName ?? "Linh căn",
            };
            manualMultiplier = Mathf.Max(0.1f, state.ManualMultiplier);
            density = (SpiritDensity)state.Density;
            lastActiveUtcTicks = state.LastActiveUtcTicks;
            offlinePending = lastActiveUtcTicks > 0;

            RecalculateCurrentStage();
        }

        /// <summary>GameManager gọi khi chuyển chế độ treo máy.</summary>
        public void OnIdleModeChanged(bool idle)
        {
            // Treo máy = tự động ngồi thiền (nếu đang không độ kiếp).
            if (!IsTribulationActive) SetMeditating(idle);
        }

        private void OnDestroy()
        {
            if (stats != null) stats.MarkDirty();
        }
    }

    /// <summary>Dữ liệu tu luyện được serialize vào save (phải là class/struct public có field public).</summary>
    [Serializable]
    public class CultivationState
    {
        public int GlobalStage = 1;
        public float CurrentCultivation;
        public bool HasSpiritRoot;
        public SpiritRootQuality RootQuality;
        public float RootMultiplier = 1f;
        public SpiritElement RootPrimary = SpiritElement.Kim;
        public SpiritElement RootSecondary = SpiritElement.None;
        public SpiritElement RootTertiary = SpiritElement.None;
        public int RootSeed;
        public string RootDisplayName;
        public float ManualMultiplier = 1f;
        public int Density = 1;
        public long LastActiveUtcTicks;
    }
}
