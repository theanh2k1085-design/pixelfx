using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// Bộ chỉ số động của nhân vật.
    ///
    /// MÔ HÌNH TÍNH (theo thứ tự cố định, dễ debug):
    ///   1. Base   = chỉ số theo cảnh giới (RealmSO) + chỉ số phẳng hậu thiên (đan dược vĩnh viễn)
    ///   2. Flat   = Σ modifier Flat  (trang bị, buff)
    ///   3. Percent= Σ modifier Percent (cộng dồn tuyến tính: +10% +15% = +25%)
    ///   4. Override (nếu có) thay thế toàn bộ kết quả trên
    ///   Final = (Base + Flat) × (1 + Percent) × (1 + realmBonus)
    ///
    /// Tối ưu mobile:
    ///   - `_statsDirty` chỉ bật khi Base/Modifier đổi ⇒ GetStat() trong Update của 20 quái không tốn gì.
    ///   - Mọi collection là List<T> với capacity cố định, không dùng LINQ, không cấp phát mỗi frame.
    ///   - Khi recalculation, dùng for + index để tránh enumerator boxing.
    /// </summary>
    public class CharacterStats : MonoBehaviour, IDamageable
    {
        public const int StatCount = 10;

        [Header("Tham chiếu dữ liệu")]
        [Tooltip("Bảng cảnh giới (10 asset). Kéo cả 10 vào đây theo thứ tự realmIndex.")]
        [SerializeField] private RealmSO[] realms;

        [Header("Trạng thái hiện tại")]
        [SerializeField] private int globalStage = 1;     // 1..42, khớp CultivationManager
        [SerializeField] private bool isPlayer = true;

        [Header("Chỉ số cơ bản (được ghi đè khi load save / khi đột phá)")]
        [SerializeField] private float baseHealth = 180f;
        [SerializeField] private float baseSpirit = 60f;
        [SerializeField] private float baseAttack = 18f;
        [SerializeField] private float baseDefense = 6f;
        [SerializeField] private float baseMoveSpeed = 3.2f;
        [SerializeField] private float baseCritChance = 0.05f;
        [SerializeField] private float baseCritDamage = 1.5f;
        [SerializeField] private float baseDivineSense = 8f;

        [Header("Hậu thiên (đan dược dùng vĩnh viễn, cộng thêm vào Base)")]
        [SerializeField] private float innateHealth;
        [SerializeField] private float innateSpirit;
        [SerializeField] private float innateAttack;
        [SerializeField] private float innateDefense;

        // ----- Trạng thái runtime -----
        // Mảng cố định dùng lại mỗi lần tính ⇒ KHÔNG cấp phát trong Recalculate (zero-GC).
        private readonly float[] _final = new float[StatCount];   // kết quả sau tính toán
        private readonly float[] _baseCache = new float[StatCount];
        private readonly float[] _flatCache = new float[StatCount];
        private readonly float[] _percentCache = new float[StatCount];
        private readonly float[] _overrideCache = new float[StatCount];
        private readonly bool[] _overriddenCache = new bool[StatCount];
        private readonly List<StatModifier> _modifiers = new List<StatModifier>(16);

        // `_statsDirty`: chỉ số gốc / modifier đổi ⇒ phải tính lại toàn bộ.
        // Máu/linh lực đổi KHÔNG bật cờ này (chỉ kẹp giá trị) ⇒ Update không tốn CPU.
        private bool _statsDirty = true;
        private SpiritElement _attackElement = SpiritElement.Kim;

        private float _health;
        private float _spirit;
        private float _invulnUntil;
        private bool _dead;

        public bool IsPlayer => isPlayer;
        public bool IsDead => _dead;
        public int GlobalStage => globalStage;
        public SpiritElement AttackElement => _attackElement;
        public IReadOnlyList<StatModifier> Modifiers => _modifiers;

        // Không dùng Action<..., in DamageInfo>: generic type argument không nhận `in`.
        // Mọi thông báo sát thương đi qua EventBus.DamageDealt (Action<DamageInfo>).
        public event Action<CharacterStats> Died;

        // ------------------------------------------------------------------
        //  LIFECYCLE
        // ------------------------------------------------------------------

        private void Awake()
        {
            _modifiers.Clear();
            Recalculate(true);
        }

        private void OnEnable()
        {
            _statsDirty = true;
        }

        private void Update()
        {
            // Hồi linh lực tự nhiên: 1.5% linh lực tối đa mỗi giây (chỉ khi còn sống, player).
            if (!_dead && isPlayer)
            {
                float maxSpirit = _final[(int)StatType.MaxSpirit];
                if (_spirit < maxSpirit)
                {
                    _spirit = Mathf.Min(maxSpirit, _spirit + maxSpirit * 0.015f * Time.deltaTime);
                    RaiseSnapshot(); // đẩy HUD mượt, không đụng tới việc tính lại chỉ số
                }
            }
        }

        // ------------------------------------------------------------------
        //  PUBLIC API
        // ------------------------------------------------------------------

        /// <summary>Đọc một chỉ số cuối cùng. Rẻ: chỉ một phép so sánh khi đã sạch.</summary>
        public float GetStat(StatType type)
        {
            if (_statsDirty) Recalculate(false);
            return _final[(int)type];
        }

        public StatSnapshot Snapshot()
        {
            if (_statsDirty) Recalculate(false);
            return new StatSnapshot
            {
                Health = _health,
                MaxHealth = _final[(int)StatType.MaxHealth],
                Spirit = _spirit,
                MaxSpirit = _final[(int)StatType.MaxSpirit],
                Attack = _final[(int)StatType.Attack],
                Defense = _final[(int)StatType.Defense],
                MoveSpeed = _final[(int)StatType.MoveSpeed],
                CritChance = _final[(int)StatType.CritChance],
                CritDamage = _final[(int)StatType.CritDamage],
                DivineSense = _final[(int)StatType.DivineSense],
                DamageReduction = _final[(int)StatType.DamageReduction],
                Lifesteal = _final[(int)StatType.Lifesteal],
            };
        }

        /// <summary>Đổi chỉ số gốc khi đột phá (gọi từ CultivationManager) và hồi đầy.</summary>
        public void ApplyStage(int newGlobalStage, RealmSO.SubStage sub, SpiritElement element)
        {
            globalStage = Mathf.Max(1, newGlobalStage);
            if (sub != null)
            {
                baseHealth = sub.maxHealth;
                baseSpirit = sub.maxSpirit;
                baseAttack = sub.attack;
                baseDefense = sub.defense;
                baseMoveSpeed = sub.moveSpeed;
                baseCritChance = sub.critChance;
                baseCritDamage = sub.critDamage;
                baseDivineSense = sub.divineSense;
            }
            _attackElement = element;
            Recalculate(true);      // resetResources = true ⇒ hồi đầy máu linh lực
        }

        /// <summary>Cộng chỉ số vĩnh viễn (đan dược hậu thiên), không hồi máu.</summary>
        public void AddInnate(StatType type, float amount)
        {
            switch (type)
            {
                case StatType.MaxHealth: innateHealth += amount; break;
                case StatType.MaxSpirit: innateSpirit += amount; break;
                case StatType.Attack: innateAttack += amount; break;
                case StatType.Defense: innateDefense += amount; break;
                default:
                    AddModifier(new StatModifier(type, ModifierKind.Flat, amount, null, true));
                    return;
            }
            MarkDirty();
        }

        // ------------------------------------------------------------------
        //  MODIFIER
        // ------------------------------------------------------------------

        /// <summary>Thêm một modifier. `source` để gỡ đúng nguồn khi tháo trang bị / hết buff.</summary>
        public void AddModifier(StatModifier m)
        {
            _modifiers.Add(m);
            MarkDirty();
        }

        /// <summary>Gỡ toàn bộ modifier từ một nguồn (Object trang bị / kỹ năng).</summary>
        public void RemoveModifiersFrom(object source)
        {
            if (source == null) return;
            for (int i = _modifiers.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_modifiers[i].Source, source))
                    _modifiers.RemoveAt(i);
            }
            MarkDirty();
        }

        public void ClearModifiers()
        {
            _modifiers.Clear();
            MarkDirty();
        }

        /// <summary>Đánh dấu cần tính lại chỉ số (gọi khi đổi Base/Modifier).</summary>
        public void MarkDirty() => _statsDirty = true;

        /// <summary>Chỉ đẩy snapshot lên UI (máu/linh lực đổi), không tính lại chỉ số.</summary>
        private void RaiseSnapshot()
        {
            if (isPlayer) EventBus.RaiseStatsChanged(Snapshot());
        }

        // ------------------------------------------------------------------
        //  TÍNH LẠI
        // ------------------------------------------------------------------

        /// <summary>
        /// Tính lại toàn bộ chỉ số. `resetResources`: hồi đầy HP/linh lực (dùng khi đột phá, load save).
        /// </summary>
        public void Recalculate(bool resetResources)
        {
            // --- 1. BASE (không cấp phát: mảng cache dùng lại) ---
            for (int i = 0; i < StatCount; i++) { _baseCache[i] = 0f; _flatCache[i] = 0f; _percentCache[i] = 0f; _overrideCache[i] = 0f; _overriddenCache[i] = false; }

            _baseCache[(int)StatType.MaxHealth] = baseHealth + innateHealth;
            _baseCache[(int)StatType.MaxSpirit] = baseSpirit + innateSpirit;
            _baseCache[(int)StatType.Attack] = baseAttack + innateAttack;
            _baseCache[(int)StatType.Defense] = baseDefense + innateDefense;
            _baseCache[(int)StatType.MoveSpeed] = baseMoveSpeed;
            _baseCache[(int)StatType.CritChance] = baseCritChance;
            _baseCache[(int)StatType.CritDamage] = baseCritDamage;
            _baseCache[(int)StatType.DivineSense] = baseDivineSense;

            // --- 2,3. FLAT & PERCENT (một pass, không LINQ) ---
            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier m = _modifiers[i];
                int idx = (int)m.Stat;
                if (idx < 0 || idx >= StatCount) continue;
                switch (m.Kind)
                {
                    case ModifierKind.Flat: _flatCache[idx] += m.Value; break;
                    case ModifierKind.Percent: _percentCache[idx] += m.Value; break;
                    case ModifierKind.Override:
                        _overriddenCache[idx] = true;
                        _overrideCache[idx] = m.Value;
                        break;
                }
            }

            // --- 4. FINAL ---
            for (int i = 0; i < StatCount; i++)
            {
                float value = (_baseCache[i] + _flatCache[i]) * (1f + _percentCache[i]);
                _final[i] = _overriddenCache[i] ? _overrideCache[i] : value;
            }

            // Giới hạn hợp lý: tỷ lệ chí mạng ≤ 100%, giảm thương ≤ 80%.
            _final[(int)StatType.CritChance] = Mathf.Clamp(_final[(int)StatType.CritChance], 0f, 1f);
            _final[(int)StatType.DamageReduction] = Mathf.Clamp(_final[(int)StatType.DamageReduction], 0f, 0.8f);
            _final[(int)StatType.Lifesteal] = Mathf.Clamp(_final[(int)StatType.Lifesteal], 0f, 1f);
            _final[(int)StatType.MoveSpeed] = Mathf.Max(0.5f, _final[(int)StatType.MoveSpeed]);

            // Hồi hoặc kẹp HP/MP theo max mới.
            float maxHp = _final[(int)StatType.MaxHealth];
            float maxMp = _final[(int)StatType.MaxSpirit];
            if (resetResources || maxHp <= 0f)
            {
                _health = maxHp;
                _spirit = maxMp;
                _dead = false;
            }
            else
            {
                _health = Mathf.Min(_health, maxHp);
                _spirit = Mathf.Min(_spirit, maxMp);
            }

            _statsDirty = false;
            if (isPlayer) EventBus.RaiseStatsChanged(Snapshot());
        }

        // ------------------------------------------------------------------
        //  NHẬN SÁT THƯƠNG
        // ------------------------------------------------------------------

        /// <inheritdoc />
        public void TakeDamage(in DamageInfo info)
        {
            if (_dead) return;

            // Khung bất tử ngắn (i-frame) khi trúng đòn của cùng một nguồn – chống "một giây chết 10 lần".
            if (Time.time < _invulnUntil && info.SourceTag != "tribulation") return;

            float defense = GetStat(StatType.Defense);
            float reduction = GetStat(StatType.DamageReduction);

            // Công thức giảm thương: Damage = Amount × 100/(100+DEF) × (1−Reduction)
            // DEF 100 ⇒ giảm 50%; DEF tăng tuyến tính không bao giờ về 0 ⇒ game không vỡ số.
            float afterDef = info.Amount * (100f / (100f + Mathf.Max(0f, defense)));
            float finalDamage = Mathf.Max(1f, afterDef * (1f - reduction));

            // Sát thương lôi kiếp luôn xuyên giáp một phần (thiên uy), theo tỷ lệ máu tuỳ cảnh giới.
            if (info.SourceTag == "tribulation")
                finalDamage = finalDamage * 0.65f + info.Amount * 0.35f;

            _health -= finalDamage;
            _invulnUntil = Time.time + 0.12f;

            var applied = info;
            applied.Amount = finalDamage;
            EventBus.RaiseDamageDealt(applied);

            // Hút máu: người chơi có Lifesteal sẽ hồi máu theo sát thương gây ra.
            // (Được xử lý ở phía gây đòn – xem DamageDealer.ApplyHit – để tránh phụ thuộc vòng.)

            if (_health <= 0f)
            {
                _health = 0f;
                _dead = true;
                Died?.Invoke(this);
                if (isPlayer) EventBus.RaisePlayerDied(this);
            }
            else RaiseSnapshot();
        }

        public void Heal(float amount)
        {
            if (_dead || amount <= 0f) return;
            _health = Mathf.Min(GetStat(StatType.MaxHealth), _health + amount);
            RaiseSnapshot();
        }

        public void RestoreSpirit(float amount)
        {
            _spirit = Mathf.Min(GetStat(StatType.MaxSpirit), _spirit + amount);
            RaiseSnapshot();
        }

        public bool SpendSpirit(float amount)
        {
            if (amount <= 0f) return true;
            if (_spirit < amount) return false;
            _spirit -= amount;
            RaiseSnapshot();
            return true;
        }

        /// <summary>Hồi sinh sau khi chết (dùng cho trận pháp hồi sinh / load save).</summary>
        public void Revive(float healthPercent = 0.5f)
        {
            _dead = false;
            _health = GetStat(StatType.MaxHealth) * Mathf.Clamp01(healthPercent);
            _spirit = GetStat(StatType.MaxSpirit) * Mathf.Clamp01(healthPercent);
            RaiseSnapshot();
        }

        // ------------------------------------------------------------------
        //  BỔ TRỢ CÂN BẰNG– GỌI TỪ CULTIVATION MANAGER
        // ------------------------------------------------------------------

        /// <summary>Tra SubStage từ globalStage (1..42) để CultivationManager gán chỉ số khi đột phá.</summary>
        public RealmSO.SubStage ResolveSubStage(int stage, out RealmSO realm, out int subIndex)
        {
            realm = null;
            subIndex = 0;
            if (realms == null || realms.Length == 0) return null;

            int remaining = Mathf.Max(1, stage);
            // Phàm Nhân = 1 bậc, Luyện Khí = 9, các realm sau = 4. Duyệt theo dữ liệu thực tế
            // để không phụ thuộc vào bảng cứng (an toàn khi bạn thêm cảnh giới mới).
            var ordered = GetRealmsInOrder();
            for (int r = 0; r < ordered.Length; r++)
            {
                RealmSO candidate = ordered[r];
                int count = candidate.SubStageCount;
                if (remaining <= count)
                {
                    realm = candidate;
                    subIndex = remaining - 1;
                    return candidate.GetSubStage(subIndex);
                }
                remaining -= count;
            }

            // Vượt bảng: kẹp ở bậc cuối của cảnh giới cao nhất.
            RealmSO last = ordered[ordered.Length - 1];
            realm = last;
            subIndex = Mathf.Max(0, last.SubStageCount - 1);
            return last.GetSubStage(subIndex);
        }

        private RealmSO[] GetRealmsInOrder()
        {
            // Sắp xếp một lần rồi cache – không cấp phát lại mỗi lần đột phá.
            if (_realmsOrdered == null)
            {
                var list = new List<RealmSO>(realms);
                list.Sort((a, b) => a.realmIndex.CompareTo(b.realmIndex));
                _realmsOrdered = list.ToArray();
            }
            return _realmsOrdered;
        }
        private RealmSO[] _realmsOrdered;

        /// <summary>Tổng số bậc trong toàn bộ bảng (kèm cache) – dùng cho save/load kiểm tra hợp lệ.</summary>
        public int TotalStages()
        {
            int total = 0;
            RealmSO[] ordered = GetRealmsInOrder();
            for (int i = 0; i < ordered.Length; i++) total += ordered[i].SubStageCount;
            return total;
        }
    }

    /// <summary>
    /// Một dòng chỉ số cộng thêm. Struct ⇒ nằm gọn trong List, không cấp phát.
    /// </summary>
    [Serializable]
    public struct StatModifier
    {
        public StatType Stat;
        public ModifierKind Kind;
        public float Value;
        public UnityEngine.Object Source; // trang bị/kỹ năng tạo ra modifier (để gỡ theo nguồn)
        public bool Permanent;        // modifier vĩnh viễn (đan dược hậu thiên) thì không gỡ khi đổi trang bị

        public StatModifier(StatType stat, ModifierKind kind, float value, UnityEngine.Object source, bool permanent = false)
        {
            Stat = stat; Kind = kind; Value = value; Source = source; Permanent = permanent;
        }
    }

    /// <summary>Interface chung để phi kiếm / đạn / quái đều đánh được mục tiêu.</summary>
    public interface IDamageable
    {
        void TakeDamage(in DamageInfo info);
        bool IsDead { get; }
    }

    /// <summary>Interface cho mục tiêu có máu + thanh máu mini + thuộc tính hệ (quái dùng).</summary>
    /// <remarks>
    /// EnemyAI (Giai đoạn 5) sẽ implement interface này. Phi kiếm chỉ cần biết mục tiêu
    /// có Transform + Element + % máu để quyết định đâm; không cần biết đó là loại quái gì.
    /// </remarks>
    public interface ICombatTarget : IDamageable
    {
        Transform TargetTransform { get; }
        SpiritElement Element { get; }
        float CurrentHealth01 { get; }
        void OnHitFeedback(in DamageInfo info);
    }
}
