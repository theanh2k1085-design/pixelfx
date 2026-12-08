using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// CHẾ ĐỘ "TREO MÁY TĨNH TỌA" — tự động chiến đấu & thu nhặt khi màn hình "sân khấu".
    ///
    /// Vai trò: mỗi 0.25 s quét quanh người chơi, chọn mục tiêu gần nhất trong bán kính, và
    /// báo cho FlyingSwordController (nếu có) hoặc tự bắn skill của công pháp chủ tu.
    ///
    /// TỐI ƯU: dùng OverlapCircleNonAlloc + timer, KHÔNG chạy mỗi frame; tự tắt khi
    /// CultivationManager.IsTribulationActive (độ kiếp phải do người chơi xử lý tay).
    ///
    /// GẮN: Player (cùng chỗ CharacterStats). Bật/tắt bằng nút "Treo Máy" trên HUD.
    /// </summary>
    public class AutoBattleController : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private CharacterStats stats;
        [SerializeField] private ManualSO activeManual;          // công pháp chủ tu (có skill)
        [SerializeField] private Transform skillOrigin;

        [Header("Cấu hình")]
        [SerializeField] private bool autoBattleEnabled = true;
        [SerializeField] private float scanInterval = 0.25f;
        [SerializeField] private float scanRadius = 5f;
        [SerializeField] private LayerMask enemyMask;
        [SerializeField] private float skillCooldownMultiplier = 1f;

        private static readonly Collider2D[] Buffer = new Collider2D[16];

        private float _scanTimer;
        private float _skillTimer;
        private ICombatTarget _currentTarget;

        public bool Enabled { get => autoBattleEnabled; set => autoBattleEnabled = value; }
        public ICombatTarget CurrentTarget => _currentTarget;

        private void Awake()
        {
            if (stats == null) stats = GetComponent<CharacterStats>();
            if (skillOrigin == null) skillOrigin = transform;
        }

        private void Update()
        {
            if (!autoBattleEnabled || stats == null || stats.IsDead) return;

            // Độ kiếp: tắt hoàn toàn để người chơi tự xử lý.
            var cultivation = GameManager.Instance != null ? GameManager.Instance.Cultivation : null;
            if (cultivation != null && cultivation.IsTribulationActive) return;

            float dt = Time.deltaTime;
            _scanTimer -= dt;
            _skillTimer -= dt;

            if (_scanTimer <= 0f)
            {
                _scanTimer = scanInterval;
                Scan();
            }

            if (_currentTarget == null || _currentTarget.IsDead)
            {
                _currentTarget = null;
                return;
            }

            // Quay mặt về mục tiêu (nếu có sprite).
            Vector2 dir = (Vector2)_currentTarget.TargetTransform.position - (Vector2)transform.position;
            if (Mathf.Abs(dir.x) > 0.05f)
            {
                var sr = GetComponentInChildren<SpriteRenderer>();
                if (sr != null) sr.flipX = dir.x < 0f;
            }

            // Bắn skill khi hồi xong.
            if (_skillTimer <= 0f && activeManual != null)
            {
                float cost = activeManual.spiritCost;
                if (stats.SpendSpirit(cost))
                {
                    _skillTimer = Mathf.Max(0.2f, activeManual.cooldown * skillCooldownMultiplier);
                    CastSkill(dir.normalized);
                }
            }
        }

        private void Scan()
        {
            // Tìm mục tiêu gần nhất; nếu đang có mục tiêu còn sống trong tầm thì giữ (đỡ đổi mục tiêu liên tục).
            if (_currentTarget != null && !_currentTarget.IsDead)
            {
                float d = ((Vector2)_currentTarget.TargetTransform.position - (Vector2)transform.position).sqrMagnitude;
                if (d <= scanRadius * scanRadius) return;
            }

            _currentTarget = null;
            int count = Physics2D.OverlapCircleNonAlloc(transform.position, scanRadius, Buffer, enemyMask);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var col = Buffer[i];
                if (col == null) continue;
                // GetComponentInParent<T>() với T là interface: Unity hỗ trợ từ 2019.3.
                var target = col.GetComponentInParent<ICombatTarget>();
                if (target == null || target.IsDead) continue;
                float d = ((Vector2)target.TargetTransform.position - (Vector2)transform.position).sqrMagnitude;
                if (d < best) { best = d; _currentTarget = target; }
            }
        }

        private void CastSkill(Vector2 direction)
        {
            if (_currentTarget == null) return;

            // Sát thương: ATK × damageMultiplier × hệ số ngũ hành.
            float attack = stats.GetStat(StatType.Attack);
            bool crit = UnityEngine.Random.value < stats.GetStat(StatType.CritChance);
            float dmg = attack * activeManual.damageMultiplier * (crit ? stats.GetStat(StatType.CritDamage) : 1f);
            dmg *= ElementRules.ElementDamageMultiplier(activeManual.element, _currentTarget.Element);

            var info = new DamageInfo(stats, activeManual.element, dmg, _currentTarget.TargetTransform.position, "skill", crit);
            _currentTarget.TakeDamage(info);
            _currentTarget.OnHitFeedback(info);

            // Hiệu ứng pixelfx theo công pháp (fxId).
            if (FxSpawner.Instance != null && !string.IsNullOrEmpty(activeManual.fxId))
            {
                FxSpawner.Instance.SpawnOneShotAt(activeManual.fxId, skillOrigin.position, 2.5f);
            }

            if (FloatingTextPool.Instance != null)
                FloatingTextPool.Instance.Spawn(_currentTarget.TargetTransform.position, Mathf.RoundToInt(dmg), crit, ElementRules.UiColor(activeManual.element));
        }

        /// <summary>Đổi công pháp chủ tu (gọi khi trang bị bí tịch).</summary>
        public void SetManual(ManualSO manual) => activeManual = manual;

        /// <summary>Gắn vào nút "Treo Máy" trên HUD.</summary>
        public void ToggleAutoBattle()
        {
            autoBattleEnabled = !autoBattleEnabled;
            EventBus.RaiseToast(autoBattleEnabled ? "Đã bật tự động chiến đấu." : "Đã tắt tự động chiến đấu.");
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, scanRadius);
        }
    }
}
