using System.Collections.Generic;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// HỆ THỐNG PHI KIẾM (Ngự Kiếm) – linh hồn của combat Tu Tiên.
    ///
    /// HÀNH VI:
    ///   1. Kiếm bay quanh nhân vật theo quỹ đạo ELIP nghiêng (perspective giả 3D).
    ///   2. Tự quét quái trong bán kính bằng `Physics2D.OverlapCircleNonAlloc` (zero-GC).
    ///   3. Khi tìm được mục tiêu: kiếm "lao tới" (state DASHING) → gây sát thương đúng MỘT lần
    ///      khi đi qua mục tiêu → quay về quỹ đạo (RETURNING).
    ///   4. Số kiếm tăng theo cảnh giới: Luyện Khí 1, Trúc Cơ 3, Kim Đan 6, Nguyên Anh 9
    ///      (lấy từ RealmSO.flyingSwordCount, cộng thêm trang bị).
    ///
    /// TỐI ƯU:
    ///   - Không cấp phát trong Update: mảng collider dùng lại, mỗi kiếm là một struct trạng thái.
    ///   - Tách tính toán khỏi transform: chỉ gán position khi có thay đổi (kiếm luôn bay nên có).
    ///   - Sát thương tính một lần theo frame, không mỗi kiếm (dùng attack chung).
    /// </summary>
    public class FlyingSwordController : MonoBehaviour
    {
        // Bộ nhớ tạm dùng chung cho OverlapCircleNonAlloc – capacity 24 là đủ cho 1 màn hình.
        private static readonly Collider2D[] OverlapBuffer = new Collider2D[24];

        [Header("Tham chiếu")]
        [SerializeField] private CharacterStats owner;
        [SerializeField] private Transform orbitCenter;          // thường là nhân vật hoặc một child "SwordRoot"
        [SerializeField] private Sprite swordSprite;             // sprite phi kiếm 16×8 (hoặc dùng prefab)
        [SerializeField] private GameObject swordPrefab;         // prefab visual (SpriteRenderer + trail)
        [SerializeField] private LayerMask enemyMask;
        [SerializeField] private SpiritElement swordElement = SpiritElement.Kim;

        [Header("Quỹ đạo")]
        // Ghi chú: quỹ đạo elip dẹt (Y < X) tạo cảm giác kiếm bay trong không gian 3D nhìn nghiêng.
        [SerializeField] private float orbitRadiusX = 1.6f;
        [SerializeField] private float orbitRadiusY = 0.65f;      // elip: trục Y ngắn ⇒ nghiêng
        [SerializeField] private float orbitSpeedDegPerSec = 110f;
        [SerializeField] private float dashSpeed = 16f;
        [SerializeField] private float returnSpeed = 10f;

        [Header("Chiến đấu")]
        [SerializeField] private float scanRadius = 4.5f;
        [SerializeField] private float attackCooldown = 0.55f;
        [SerializeField] private float globalDamageMultiplier = 1f;  // hạ nếu muốn quái yếu đi
        [SerializeField] private float dashOvershoot = 2.2f;         // bay xuyên qua mục tiêu thêm 2.2 unit

        [Header("Số kiếm")]
        [SerializeField] private int baseSwordCount = 1;
        [SerializeField] private int bonusSwordCount;                // từ trang bị / kỹ năng

        /// <summary>4 trạng thái rời rạc – không cần enum cho 3 phần tử, dùng const int cho rẻ.</summary>
        private const int StateOrbit = 0;
        private const int StateDashing = 1;
        private const int StateReturning = 2;

        /// <summary>Trạng thái một thanh kiếm (struct, không cấp phát).</summary>
        private struct SwordRuntime
        {
            public Transform Visual;
            public SpriteRenderer Renderer;
            public TrailRenderer Trail;
            public int State;
            public float AngleDeg;
            public Vector3 Position;
            public Transform TargetRef;
            public Vector2 DashDestination;
            public bool HasDealtDamage;
            public float Cooldown;
        }

        private SwordRuntime[] _swords = new SwordRuntime[0];
        private float _scanTimer;
        private float _cooldownTimer;
        private readonly List<Transform> _scratchTargets = new List<Transform>(8);

        public int SwordCount => _swords.Length;
        public SpiritElement Element => swordElement;

        // ==================================================================

        private AutoBattleController _autoBattle;

        private void Awake()
        {
            _autoBattle = GetComponent<AutoBattleController>();
            if (owner == null) owner = GetComponent<CharacterStats>();
            if (owner == null) owner = GetComponentInParent<CharacterStats>();
            if (orbitCenter == null) orbitCenter = transform;
        }

        private void OnEnable()
        {
            if (owner != null) SetSwordCount(baseSwordCount + bonusSwordCount);
        }

        private void Update()
        {
            if (owner == null || owner.IsDead) return;

            // Nếu có AutoBattleController và nó bị tắt thủ công ⇒ kiếm chỉ bay, không tự đánh.
            if (_autoBattle != null && !_autoBattle.Enabled)
            {
                UpdateOrbitOnly(Time.deltaTime);
                return;
            }

            if (GameManager.Instance != null && GameManager.Instance.Cultivation != null &&
                GameManager.Instance.Cultivation.IsTribulationActive)
            {
                UpdateOrbitOnly(Time.deltaTime); // độ kiếp: kiếm không đánh, chỉ nhập kiếm trận hộ thân
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            _cooldownTimer -= dt;
            _scanTimer -= dt;

            // Quét lại mục tiêu mỗi 0.15s (không quét mỗi frame để tiết kiệm pin).
            if (_scanTimer <= 0f && _cooldownTimer <= 0f)
            {
                _scanTimer = 0.15f;
                ScanForTargets();
                if (_scratchTargets.Count > 0)
                {
                    _cooldownTimer = attackCooldown;
                    AssignTargetsToIdleSwords();
                }
            }

            for (int i = 0; i < _swords.Length; i++)
                UpdateSword(ref _swords[i], dt);
        }

        // ------------------------------------------------------------------
        //  QUÉT MỤC TIÊU
        // ------------------------------------------------------------------

        private void ScanForTargets()
        {
            _scratchTargets.Clear();

            // OverlapCircleNonAlloc: 0 byte GC.
            int count = Physics2D.OverlapCircleNonAlloc(
                orbitCenter.position, scanRadius, OverlapBuffer, enemyMask);

            for (int i = 0; i < count; i++)
            {
                Collider2D col = OverlapBuffer[i];
                if (col == null) continue;
                var target = col.GetComponentInParent<ICombatTarget>();
                if (target == null || target.IsDead) continue;
                if (_scratchTargets.Contains(target.TargetTransform)) continue;
                _scratchTargets.Add(target.TargetTransform);
                if (_scratchTargets.Count >= _swords.Length) break; // đủ kiếm cho đủ mục tiêu
            }
        }

        private void AssignTargetsToIdleSwords()
        {
            int targetIdx = 0;
            for (int i = 0; i < _swords.Length && targetIdx < _scratchTargets.Count; i++)
            {
                if (_swords[i].State != StateOrbit) continue;
                Transform t = _scratchTargets[targetIdx++];
                if (t == null) continue;
                _swords[i].State = StateDashing;
                _swords[i].TargetRef = t;
                _swords[i].HasDealtDamage = false;
                _swords[i].DashDestination = ComputeDashThroughPoint(t.position);
            }
        }

        private Vector2 ComputeDashThroughPoint(Vector3 targetPos)
        {
            Vector2 dir = ((Vector2)targetPos - (Vector2)orbitCenter.position).normalized;
            return (Vector2)targetPos + dir * dashOvershoot;
        }

        // ------------------------------------------------------------------
        //  CẬP NHẬT TỪNG KIẾM
        // ------------------------------------------------------------------

        private void UpdateSword(ref SwordRuntime sword, float dt)
        {
            switch (sword.State)
            {
                case StateOrbit:
                    sword.AngleDeg += orbitSpeedDegPerSec * dt;
                    float rad = sword.AngleDeg * Mathf.Deg2Rad;
                    // Elip nghiêng + nhún nhẹ theo sin để kiếm "lơ lửng".
                    float x = Mathf.Cos(rad) * orbitRadiusX;
                    float y = Mathf.Sin(rad) * orbitRadiusY + Mathf.Sin(rad * 2f) * 0.08f;
                    sword.Position = orbitCenter.position + new Vector3(x, y, 0f);
                    // (Tuỳ chọn) xoay mũi kiếm theo tiếp tuyến quỹ đạo:
                    // sword.Visual.rotation = Quaternion.Euler(0f, 0f, sword.AngleDeg - 90f);
                    break;

                case StateDashing:
                    sword.Position = Vector2.MoveTowards(sword.Position, sword.DashDestination, dashSpeed * dt);
                    if (!sword.HasDealtDamage && sword.TargetRef != null)
                    {
                        float dist = Vector2.Distance(sword.Position, sword.TargetRef.position);
                        if (dist < 0.65f)
                        {
                            DealSwordDamage(sword.TargetRef, sword.Position);
                            sword.HasDealtDamage = true;
                        }
                    }
                    if (Vector2.Distance(sword.Position, sword.DashDestination) < 0.05f)
                    {
                        sword.State = StateReturning;
                        sword.TargetRef = null;
                    }
                    break;

                case StateReturning:
                    sword.AngleDeg += orbitSpeedDegPerSec * dt;
                    float r2 = sword.AngleDeg * Mathf.Deg2Rad;
                    Vector3 orbitPoint = orbitCenter.position + new Vector3(
                        Mathf.Cos(r2) * orbitRadiusX,
                        Mathf.Sin(r2) * orbitRadiusY,
                        0f);
                    sword.Position = Vector3.MoveTowards(sword.Position, orbitPoint, returnSpeed * dt);
                    if (Vector3.Distance(sword.Position, orbitPoint) < 0.05f)
                    {
                        sword.State = StateOrbit;
                        if (sword.Trail != null) sword.Trail.Clear();
                    }
                    break;
            }

            if (sword.Visual != null)
                sword.Visual.position = sword.Position;
        }

        /// <summary>Kiếm chỉ quay vòng quanh người (chế độ độ kiếp).</summary>
        private void UpdateOrbitOnly(float dt)
        {
            for (int i = 0; i < _swords.Length; i++)
            {
                ref SwordRuntime s = ref _swords[i];
                s.AngleDeg += orbitSpeedDegPerSec * 0.6f * dt;
                float rad = s.AngleDeg * Mathf.Deg2Rad;
                // Kiếm trận siết gần người hơn khi độ kiếp (hộ thân).
                Vector3 p = orbitCenter.position + new Vector3(
                    Mathf.Cos(rad) * orbitRadiusX * 0.6f,
                    Mathf.Sin(rad) * orbitRadiusY * 0.6f, 0f);
                s.Position = p;
                if (s.Visual != null) s.Visual.position = p;
            }
        }

        // ------------------------------------------------------------------
        //  SÁT THƯƠNG
        // ------------------------------------------------------------------

        private void DealSwordDamage(Transform targetTransform, Vector3 hitPosition)
        {
            var damageable = targetTransform.GetComponentInParent<IDamageable>();
            if (damageable == null || damageable.IsDead) return;

            SpiritElement targetElement = SpiritElement.None;
            if (damageable is ICombatTarget combatTarget) targetElement = combatTarget.Element;

            // Hệ của phi kiếm lấy theo linh căn chính của chủ nhân (Kim căn ⇒ kiếm Kim).
            SpiritElement atkElement = owner.AttackElement != SpiritElement.None ? owner.AttackElement : swordElement;

            float attack = owner.GetStat(StatType.Attack) * globalDamageMultiplier;
            bool crit = UnityEngine.Random.value < owner.GetStat(StatType.CritChance);
            float dmg = attack * (crit ? owner.GetStat(StatType.CritDamage) : 1f);
            dmg *= ElementRules.ElementDamageMultiplier(atkElement, targetElement);

            var info = new DamageInfo(owner, atkElement, dmg, hitPosition, "sword", crit);
            damageable.TakeDamage(info);

            if (damageable is ICombatTarget ct) ct.OnHitFeedback(info);

            // Hút máu (Lifesteal) cho người chơi.
            float lifesteal = owner.GetStat(StatType.Lifesteal);
            if (lifesteal > 0f) owner.Heal(dmg * lifesteal);

            // Số sát thương bay lên + hit flash.
            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.Spawn(hitPosition, Mathf.RoundToInt(dmg), crit, ElementRules.UiColor(atkElement));
        }

        // ------------------------------------------------------------------
        //  TẠO / ĐỔI SỐ KIẾM
        // ------------------------------------------------------------------

        /// <summary>Đặt tổng số kiếm. Gọi khi đột phá cảnh giới / thay pháp bảo.</summary>
        public void SetSwordCount(int total)
        {
            total = Mathf.Clamp(total, 0, 24);
            if (total == _swords.Length) return;

            // Thêm kiếm mới.
            while (_swords.Length < total)
            {
                System.Array.Resize(ref _swords, _swords.Length + 1);
                int idx = _swords.Length - 1;
                _swords[idx] = CreateSwordVisual(idx);
            }

            // Bớt kiếm (huỷ visual).
            while (_swords.Length > total)
            {
                int last = _swords.Length - 1;
                if (_swords[last].Visual != null) Destroy(_swords[last].Visual.gameObject);
                System.Array.Resize(ref _swords, last);
            }

            // Dàn lại góc ban đầu để các kiếm không chồng nhau.
            float step = _swords.Length > 0 ? 360f / _swords.Length : 0f;
            for (int i = 0; i < _swords.Length; i++)
            {
                _swords[i].AngleDeg = step * i;
                _swords[i].State = StateOrbit;
            }
        }

        private SwordRuntime CreateSwordVisual(int index)
        {
            GameObject go;
            if (swordPrefab != null)
            {
                go = Instantiate(swordPrefab, orbitCenter.position, Quaternion.identity, transform);
            }
            else
            {
                go = new GameObject($"PhiKiem_{index:00}");
                go.transform.SetParent(transform, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = swordSprite;
                sr.sortingOrder = 20;
            }

            var rend = go.GetComponent<SpriteRenderer>();
            var trail = go.GetComponent<TrailRenderer>();
            return new SwordRuntime
            {
                Visual = go.transform,
                Renderer = rend,
                Trail = trail,
                State = StateOrbit,
                Position = orbitCenter.position,
                Cooldown = 0f,
            };
        }

        public void SetBonusSwords(int bonus)
        {
            bonusSwordCount = Mathf.Max(0, bonus);
            SetSwordCount(baseSwordCount + bonusSwordCount);
        }

        /// <summary>Gọi từ CultivationManager khi đột phá để cập nhật số kiếm theo cảnh giới.</summary>
        public void OnRealmChanged(RealmSO realm, int bonusFromEquipment = 0)
        {
            if (realm != null) baseSwordCount = Mathf.Max(1, realm.flyingSwordCount);
            SetBonusSwords(bonusFromEquipment);
        }

        /// <summary>Vẽ gizmo bán kính quét để dễ chỉnh trong Editor.</summary>
        private void OnDrawGizmosSelected()
        {
            if (orbitCenter == null) orbitCenter = transform;
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(orbitCenter.position, scanRadius);
        }
    }
}
