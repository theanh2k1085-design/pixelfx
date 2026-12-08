using System.Collections;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// STATE MACHINE ĐỘ KIẾP (Lôi Kiếp + Tâm Ma Kiếp).
    ///
    ///   Preparing      → khoá di chuyển, nén tu vi (0.8 s)
    ///   CloudGathering → kiếp vân kéo tới, tối trời, sấm rền (cloudGatheringTime)
    ///   MentalDemon    → Tâm ma: 3 lượt chọn "chống đạo tâm" (từ Nguyên Anh)
    ///   Strike/Rest    → lần lượt từng đạo sét, mỗi đạo mạnh hơn 30%
    ///   Result         → thành công (thăng cấp) hoặc thất bại (tẩu hỏa nhập ma)
    ///
    /// TƯƠNG TÁC: trong lúc độ kiếp người chơi có thể bấm:
    ///   - Pháp bảo hộ thân (1 lần / đạo sét) ⇒ giảm 80% đạo sét đó
    ///   - Đan hồi máu (qua InventorySystem)
    ///   - Trận pháp dẫn lôi (đã bật trước khi độ kiếp) ⇒ giảm tổng sát thương
    ///
    /// Toàn bộ sát thương dựa trên % máu tối đa, KHÔNG dựa vào số tuyệt đối,
    /// nên không bao giờ "vỡ số" dù cảnh giới lên hàng triệu máu.
    /// </summary>
    public class TribulationStateMachine : MonoBehaviour
    {
        [Header("Hiệu ứng (gán từ scene)")]
        [SerializeField] private SpriteRenderer stormCloudFx;     // sprite storm cloud (pixelfx) — chỉ cần 1 frame
        [SerializeField] private CameraShaker cameraShaker;
        [SerializeField] private AudioSource thunderAudio;
        [SerializeField] private AudioClip[] thunderClips;

        [Header("Cấu hình khẩn cấp")]
        [Tooltip("Tự động bật pháp bảo hộ thân khi máu < 35% (nếu còn lượt).")]
        [SerializeField] private bool autoUseGuardianAtLowHealth = true;
        [Tooltip("Mỗi máu tụt quá ngưỡng này (% máu tối đa) thì cơ hội thất bại tăng thêm 10%.")]
        [Range(0f, 1f)] [SerializeField] private float failOnLowHealthThreshold = 0.15f;

        [Header("URP 2D — ánh sáng")]
        [Tooltip("Kéo GameObject chứa Light2D (Global) — hoặc Light thường — vào đây để làm tối trời khi kiếp vân tụ hội.")]
        [SerializeField] private Component globalLight2D;   // Light2D hoặc Light: dùng chung kiểu Component
        [Tooltip("Cường độ ánh sáng khi kiếp vân phủ kín (1 = sáng bình thường).")]
        [Range(0f, 1f)] [SerializeField] private float darkenedLightIntensity = 0.25f;

        // ----- Runtime -----
        private CultivationManager _cultivation;
        private CharacterStats _stats;
        private CultivationBalance _balance;
        private RealmSO.SubStage _gate;
        private int _bolts;
        private int _boltsStruck;
        private float _healthFractionPerBoltBase;
        private float _damageReduction;
        private int _guardiansLeft;
        private bool _running;
        private float _mentalDemonScore;
        private Color _originalAmbient;
        private float _successChance;          // tỉ lệ thành công tổng hợp (base + đạo tâm + đan)
        private bool _lightIsLight2D;          // globalLight2D có phải Light2D không (URP) hay Light (Built-in)
        private bool _forcedFailure;           // roll tỉ lệ thành công thất bại ⇒ ép kết quả thất bại
        private Component _light2DComponent;   // Light2D (URP) — truy cập qua reflection
        private Light _lightBuiltin;
        private float _originalLightIntensity = 1f;

        public bool IsRunning => _running;

        /// <summary>Bắt đầu độ kiếp. Gọi từ CultivationManager.StartMajorTribulation.</summary>
        public void Begin(CultivationManager cultivation, CharacterStats stats, RealmSO.SubStage gate,
                          float daoTam01, int pillsUsed, int guardianTreasures, bool formationActive)
        {
            if (_running) return;

            _cultivation = cultivation;
            _stats = stats;
            _gate = gate;
            _balance = cultivation != null && cultivation.Balance != null ? cultivation.Balance : null;

            _bolts = (int)gate.tribulation;
            if (_bolts <= 0) _bolts = 3;

            _boltsStruck = 0;
            _guardiansLeft = guardianTreasures;
            _damageReduction = _balance != null
                ? _balance.TribulationReduction(guardianTreasures, formationActive)
                : 0f;

            _healthFractionPerBoltBase = _balance != null ? _balance.firstBoltHealthFraction : 0.12f;
            _mentalDemonScore = 0f;
            _forcedFailure = false;   // BẮT BUỘC: nếu lần trước thất bại do roll, cờ này phải được xoá
            _running = true;

            // Tỉ lệ thành công tổng hợp: base của realm × (1 + Đạo Tâm) + đan Phá Cảnh.
            // Công thức nằm trong CultivationBalance.BreakthroughChance để 1 nguồn sự thật duy nhất.
            _successChance = _balance != null
                ? _balance.BreakthroughChance(gate.baseSuccessRate, daoTam01, pillsUsed)
                : Mathf.Clamp01(gate.baseSuccessRate + daoTam01 * 0.25f + pillsUsed * 0.10f);

            ResolveLightReference();

            var info = new TribulationInfo
            {
                Bolts = _bolts,
                CurrentBolt = 0,
                TotalHealthFraction = _balance != null ? _balance.TotalBoltFraction(_bolts) * (1f - _damageReduction) : 1f,
                NeedsMentalDemon = gate.requiresMentalDemon
            };
            EventBus.RaiseTribulationStarted(info);
            SwitchPhase(TribulationPhase.Preparing);

            StartCoroutine(RunTribulation(daoTam01));
        }

        // ------------------------------------------------------------------
        //  LUỒNG CHÍNH
        // ------------------------------------------------------------------

        private IEnumerator RunTribulation(float daoTam01)
        {
            // 1) PREPARING – nén tu vi
            SetPlayerLocked(true);
            yield return new WaitForSeconds(0.8f);

            // 2) CLOUD GATHERING – kiếp vân kéo đến
            SwitchPhase(TribulationPhase.CloudGathering);
            SoundThunder(soft: true);
            if (stormCloudFx != null) stormCloudFx.enabled = true;
            float gather = _balance != null ? _balance.cloudGatheringTime : 3f;
            _originalAmbient = RenderSettings.ambientLight;
            // Tối dần môi trường trong 3 giây (không dùng DOTween để không thêm dependency).
            float t = 0f;
            while (t < gather)
            {
                t += Time.deltaTime;
                float k = t / gather;
                // Built-in: ambient. URP 2D: cường độ Light2D global. Cả hai đều được lerp.
                RenderSettings.ambientLight = Color.Lerp(_originalAmbient, new Color(0.12f, 0.12f, 0.18f), k);
                SetLightIntensity(Mathf.Lerp(_originalLightIntensity, darkenedLightIntensity, k));
                yield return null;
            }

            // 3) TÂM MA (nếu có)
            if (_gate.requiresMentalDemon)
            {
                SwitchPhase(TribulationPhase.MentalDemon);
                yield return RunMentalDemon();
            }

            // 4) TỪNG ĐẠO SÉT
            float interval = _balance != null ? _balance.boltInterval : 1.8f;
            for (int i = 0; i < _bolts && _stats != null && !_stats.IsDead; i++)
            {
                SwitchPhase(TribulationPhase.Strike);
                _boltsStruck = i + 1;
                EventBus.RaiseTribulationBoltStruck(_boltsStruck);

                // Sát thương đạo sét i (0-based) theo % máu tối đa.
                float fraction = _healthFractionPerBoltBase * Mathf.Pow(1f + (_balance != null ? _balance.boltGrowth : 0.3f), i);
                fraction *= (1f - _damageReduction);

                // Pháp bảo hộ thân: nếu bật và còn lượt, "nuốt" 80% đạo sét này.
                // Tự động bật khi máu tụt dưới 35% (nếu bật tuỳ chọn), ngược lại chờ người chơi bấm nút.
                bool lowHealth = _stats.Snapshot().Health < _stats.GetStat(StatType.MaxHealth) * 0.35f;
                bool guardianActive = _guardiansLeft > 0 && autoUseGuardianAtLowHealth && lowHealth;
                if (guardianActive)
                {
                    _guardiansLeft--;
                    fraction *= 0.2f;
                    EventBus.RaiseToast($"Pháp bảo hộ thân toả sáng, chặn {_boltsStruck}/{_bolts} đạo sét!");
                }

                SpawnLightningFx();
                SoundThunder(soft: false);
                if (cameraShaker != null) cameraShaker.Shake(0.25f, 0.18f + i * 0.02f);

                float maxHp = _stats.GetStat(StatType.MaxHealth);
                var hit = new DamageInfo(this, SpiritElement.Lôi, maxHp * fraction,
                                         _stats.transform.position, "tribulation");
                _stats.TakeDamage(hit);

                if (_stats.IsDead) break;

                SwitchPhase(TribulationPhase.Rest);
                yield return new WaitForSeconds(interval);
            }

            // Nếu còn sống nhưng đã qua mọi đạo: tung xúc xắc tỉ lệ thành công.
            // (Chết giữa chừng ⇒ chắc chắn thất bại, không cần roll.)
            if (_stats != null && !_stats.IsDead)
            {
                // Snapshot().Health01 dùng máu HIỆN TẠI, nên "healthLost01" = % máu đã mất.
                float healthLost01 = 1f - _stats.Snapshot().Health01;
                // Đánh đổi: sống sót nhưng máu quá thấp ⇒ dễ "tâm cảnh bất ổn" (tăng rủi ro 10%/lần).
                int nearDeathPenalties = 0;
                if (healthLost01 > 1f - failOnLowHealthThreshold) nearDeathPenalties = 1;
                float finalChance = Mathf.Clamp01(_successChance - nearDeathPenalties * 0.10f);

                if (UnityEngine.Random.value > finalChance)
                {
                    // Thất bại "mềm": vẫn sống nhưng cảnh giới không thăng — tẩu hỏa nhập ma nhẹ.
                    _stats.TakeDamage(new DamageInfo(this, SpiritElement.Lôi,
                        _stats.GetStat(StatType.MaxHealth) * 0.05f, _stats.transform.position, "tribulation"));
                    _forcedFailure = true;
                    EventBus.RaiseToast($"Thiên kiếp không thuận (tỉ lệ {finalChance * 100f:0}%)!");
                }
            }

            // 5) KẾT QUẢ
            yield return Resolve();
        }

        /// <summary>
        /// Tâm ma: 3 lượt liên tiếp, mỗi lượt 1 câu chọn. Không có UI phức tạp:
        /// người chơi chỉ cần bấm "Giữ Đạo Tâm" khi thanh chạy vào vùng sáng.
        /// Ở bản đầy đủ, MentalDemonPanel lắng nghe TribulationPhase.MentalDemon và
        /// gọi ApplyMentalDemonChoice(0..1) cho từng lượt.
        /// </summary>
        private IEnumerator RunMentalDemon()
        {
            for (int round = 0; round < 3; round++)
            {
                EventBus.RaiseToast($"Tâm ma quấy nhiễu (lượt {round + 1}/3)…");
                float timer = 1.2f;
                bool chosen = false;
                while (timer > 0f && !chosen)
                {
                    timer -= Time.deltaTime;
                    if (Input.touchCount > 0 || Input.GetKeyDown(KeyCode.Space))
                    {
                        chosen = true;
                        // Điểm = độ chính xác "giữ đạo tâm" (dùng timer làm proxy; UI thật sẽ gửi giá trị).
                        _mentalDemonScore += Mathf.Clamp01(timer / 1.2f);
                    }
                    yield return null;
                }
            }

            // Tâm ma thất bại ⇒ mất 20% máu tối đa, tăng nhẹ tỉ lệ thất bại tinh thần.
            if (_mentalDemonScore < 1f && _stats != null)
            {
                float loss = _stats.GetStat(StatType.MaxHealth) * 0.2f * (1f - _mentalDemonScore);
                _stats.TakeDamage(new DamageInfo(this, SpiritElement.Ám, loss, _stats.transform.position, "tribulation"));
                EventBus.RaiseToast("Đạo tâm chấn động, ngươi bị tâm ma phản phệ!");
            }
            else
            {
                EventBus.RaiseToast("Đạo tâm vững như bàn thạch, tâm ma tiêu tán.");
                if (PlayerStatusEffects.Instance != null) PlayerStatusEffects.Instance.AddDaoTam(0.05f);
            }
        }

        private IEnumerator Resolve()
        {
            SwitchPhase(TribulationPhase.Result);

            // Hạ mây kiếp + trả ánh sáng.
            RenderSettings.ambientLight = _originalAmbient;
            SetLightIntensity(_originalLightIntensity);
            if (stormCloudFx != null) stormCloudFx.enabled = false;

            bool success = _stats != null && !_stats.IsDead && !_forcedFailure;
            _running = false;
            SetPlayerLocked(false);

            yield return new WaitForSeconds(0.6f);

            EventBus.RaiseTribulationEnded(success, success ? "Độ kiếp thành công!" : "Độ kiếp thất bại!");
            if (_cultivation != null) _cultivation.OnTribulationFinished(success, true);
        }

        // ------------------------------------------------------------------
        //  ÁNH SÁNG (URP 2D hoặc Built-in)
        // ------------------------------------------------------------------

        /// <summary>
        /// Nhận reference ánh sáng toàn cục. Vì không thể `using Universal` bắt buộc (project có thể
        /// dùng Built-in), ta dò component theo TÊN bằng reflection nhẹ 1 lần.
        /// </summary>
        private void ResolveLightReference()
        {
            if (globalLight2D == null) return;

            // URP 2D: Light2D nằm trong package com.unity.render-pipelines.universal.
            // Nếu ta viết `UnityEngine.Rendering.Universal.Light2D` thì project dùng Built-in
            // (không cài URP) sẽ KHÔNG compile. Giải pháp: lấy component theo TÊN,
            // đọc/ghi `intensity` bằng reflection — chạy được ở cả hai pipeline.
            Component light2D = globalLight2D.GetComponent("Light2D");
            if (light2D != null)
            {
                _light2DComponent = light2D;
                _lightIsLight2D = true;
                _originalLightIntensity = ReadIntensity(light2D);
                return;
            }

            var light = globalLight2D as Light;
            if (light != null)
            {
                _lightBuiltin = light;
                _lightIsLight2D = false;
                _originalLightIntensity = light.intensity;
            }
            else
            {
                // Gán nhầm component: thử lấy Light trên cùng GameObject.
                _lightBuiltin = globalLight2D.GetComponent<Light>();
                if (_lightBuiltin != null)
                {
                    _lightIsLight2D = false;
                    _originalLightIntensity = _lightBuiltin.intensity;
                }
            }
        }

        /// <summary>Đọc thuộc tính `intensity` (cả Light và Light2D đều có, khác kiểu assembly).</summary>
        private static float ReadIntensity(Component c)
        {
            var prop = c != null ? c.GetType().GetProperty("intensity") : null;
            if (prop == null) return 1f;
            object v = prop.GetValue(c);
            return v is float f ? f : 1f;
        }

        private static void WriteIntensity(Component c, float value)
        {
            var prop = c != null ? c.GetType().GetProperty("intensity") : null;
            if (prop != null && prop.CanWrite) prop.SetValue(c, value);
        }

        private void SetLightIntensity(float v)
        {
            if (_lightIsLight2D && _light2DComponent != null) WriteIntensity(_light2DComponent, v);
            else if (_lightBuiltin != null) _lightBuiltin.intensity = v;
        }

        // ------------------------------------------------------------------
        //  TIỆN ÍCH
        // ------------------------------------------------------------------

        private void SwitchPhase(TribulationPhase phase)
        {
            EventBus.RaiseTribulationPhaseChanged(phase);
        }

        private void SetPlayerLocked(bool locked)
        {
            var controller = FindObjectOfType<PlayerController>();
            if (controller != null) controller.SetControlLocked(locked);
        }

        private void SpawnLightningFx()
        {
            if (FxSpawner.Instance == null || _stats == null) return;
            // Đánh đúng đầu nhân vật: sprite sẽ được neo theo pivot feet của sheet.
            FxSpawner.Instance.SpawnOneShotAt("FxLightningStrike", _stats.transform.position, 1.6f);
        }

        private void SoundThunder(bool soft)
        {
            if (thunderAudio == null || thunderClips == null || thunderClips.Length == 0) return;
            var clip = thunderClips[UnityEngine.Random.Range(0, thunderClips.Length)];
            thunderAudio.pitch = soft ? 0.8f : UnityEngine.Random.Range(0.9f, 1.1f);
            thunderAudio.PlayOneShot(clip, soft ? 0.5f : 1f);
        }

        /// <summary>UI Tâm ma gọi để chấm điểm từng lượt (0..1). Bổ sung cho input fallback ở trên.</summary>
        public void ApplyMentalDemonChoice(float accuracy01)
        {
            _mentalDemonScore += Mathf.Clamp01(accuracy01);
        }

        /// <summary>Người chơi bấm "Pháp bảo hộ thân" giữa lúc độ kiếp (tuỳ chọn thủ công).</summary>
        public void UseGuardianTreasure()
        {
            if (_guardiansLeft > 0) _guardiansLeft--;
        }
    }
}
