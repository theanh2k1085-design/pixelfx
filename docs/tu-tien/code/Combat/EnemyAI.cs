using System.Collections;
using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// AI YÊU THÚ 2D — 3 trạng thái: TUẦN TRA → ĐUỔI → TẤN CÔNG (cận chiến hoặc bắn đạn).
    ///
    /// KIẾN TRÚC:
    ///   - State machine rời rạc bằng int (rẻ, dễ đọc log) thay vì class Strategy.
    ///   - Phát hiện người chơi bằng khoảng cách bình phương (không sqrt mỗi frame).
    ///   - Đòn đánh theo cooldown, KHÔNG dùng coroutine cho từng đòn (tránh cấp phát).
    ///   - Thanh máu mini: 1 SpriteRenderer "fill" bị scale X theo % máu.
    ///   - Rơi đồ: LootDropper lắng nghe Died.
    ///   - Zero-GC: không LINQ, không string mỗi frame.
    ///
    /// GẮN VÀO PREFAB QUÁI:
    ///   Rigidbody2D (gravity 0, freeze rotation), CapsuleCollider2D, SpriteRenderer,
    ///   Animator (Idle/Walk/Attack/Hurt/Death), CharacterStats, EnemyAI, LootDropper.
    /// </summary>
    public class EnemyAI : MonoBehaviour, ICombatTarget
    {
        private enum AiState { Idle, Patrol, Chase, Attack, Hurt, Dead }

        [Header("Tham chiếu")]
        [SerializeField] private CharacterStats stats;
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform healthBarFill;      // child có scale.x = % máu
        [SerializeField] private GameObject projectilePrefab;
        [SerializeField] private Transform projectileSpawn;

        [Header("Nhận diện")]
        [SerializeField] private string enemyId = "yeu_thu_lang";
        [SerializeField] private int enemyLevel = 1;
        [SerializeField] private SpiritElement element = SpiritElement.Mộc;
        [SerializeField] private float detectRadius = 5f;
        [SerializeField] private float loseRadius = 8f;
        [SerializeField] private float attackRange = 1.1f;

        [Header("Di chuyển")]
        [SerializeField] private float patrolRadius = 2.5f;
        [SerializeField] private float moveSpeed = 1.6f;
        [SerializeField] private float chaseSpeed = 2.2f;

        [Header("Tấn công")]
        [SerializeField] private bool ranged = false;
        [SerializeField] private float attackCooldown = 1.4f;
        [SerializeField] private float damage = 12f;
        [SerializeField] private float projectileSpeed = 6f;

        [Header("Thưởng")]
        [SerializeField] private long cultivationReward = 8;
        [SerializeField] private float hurtKnockback = 1.6f;

        // ----- Runtime -----
        private AiState _state = AiState.Patrol;
        private Rigidbody2D _rb;
        private Transform _target;
        private Vector2 _patrolOrigin;
        private Vector2 _patrolTarget;
        private float _attackTimer;
        private float _stateTimer;
        private float _hitFlashTimer;
        private Color _originalColor;
        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashAttack = Animator.StringToHash("Attack");
        private static readonly int HashHurt = Animator.StringToHash("Hurt");
        private static readonly int HashDead = Animator.StringToHash("Dead");

        public bool IsDead => _state == AiState.Dead;
        public SpiritElement Element => element;
        public Transform TargetTransform => transform;
        public float CurrentHealth01 => stats != null ? stats.Snapshot().Health01 : 0f;
        public string EnemyId => enemyId;
        public long CultivationReward => cultivationReward;

        // ==================================================================

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            if (stats == null) stats = GetComponent<CharacterStats>();
            if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (bodyRenderer != null) _originalColor = bodyRenderer.color;

            _patrolOrigin = transform.position;
            PickPatrolTarget();
        }

        private void OnEnable()
        {
            if (stats != null) stats.Died += HandleDied;
        }

        private void OnDisable()
        {
            if (stats != null) stats.Died -= HandleDied;
        }

        private void Update()
        {
            if (_state == AiState.Dead) return;

            float dt = Time.deltaTime;
            _attackTimer -= dt;
            _stateTimer -= dt;

            // ----- Hồi màu sau hit flash (không dùng material, chỉ color tint) -----
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= dt;
                if (bodyRenderer != null)
                    bodyRenderer.color = _hitFlashTimer > 0f ? Color.white : _originalColor;
            }

            switch (_state)
            {
                case AiState.Patrol:
                    if (FindPlayer()) { _state = AiState.Chase; break; }
                    PatrolTick(dt);
                    break;

                case AiState.Chase:
                    if (_target == null) { _state = AiState.Patrol; break; }
                    float sqr = ((Vector2)_target.position - (Vector2)transform.position).sqrMagnitude;
                    if (sqr > loseRadius * loseRadius) { _target = null; _state = AiState.Patrol; break; }
                    if (sqr <= attackRange * attackRange && !ranged) { _state = AiState.Attack; break; }
                    if (ranged && sqr <= detectRadius * detectRadius * 0.8f) { _state = AiState.Attack; break; }
                    ChaseTick(dt);
                    break;

                case AiState.Attack:
                    if (_target == null) { _state = AiState.Patrol; break; }
                    _rb.velocity = Vector2.zero;
                    FaceTarget();
                    if (_attackTimer <= 0f)
                    {
                        _attackTimer = attackCooldown;
                        PerformAttack();
                    }
                    // Rời xa quá tầm thì đuổi lại.
                    float sqrAtk = ((Vector2)_target.position - (Vector2)transform.position).sqrMagnitude;
                    float leaveRange = ranged ? detectRadius * 0.9f : attackRange * 1.3f;
                    if (sqrAtk > leaveRange * leaveRange) _state = AiState.Chase;
                    break;

                case AiState.Hurt:
                    if (_stateTimer <= 0f) _state = _target != null ? AiState.Chase : AiState.Patrol;
                    break;
            }

            UpdateHealthBar();
            if (animator != null && _rb != null) animator.SetFloat(HashSpeed, _rb.velocity.magnitude);
        }

        // ------------------------------------------------------------------
        //  PHÁT HIỆN & DI CHUYỂN
        // ------------------------------------------------------------------

        private bool FindPlayer()
        {
            // Tìm 1 lần rồi giữ target. Player là singleton scene.
            if (_target != null) return true;
            var controller = GameManager.Instance != null ? GameManager.Instance.PlayerController : null;
            if (controller == null) return false;

            float sqr = ((Vector2)controller.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sqr <= detectRadius * detectRadius)
            {
                _target = controller.transform;
                return true;
            }
            return false;
        }

        private void PatrolTick(float dt)
        {
            Vector2 pos = transform.position;
            if ((pos - _patrolTarget).sqrMagnitude < 0.09f || _stateTimer <= 0f)
                PickPatrolTarget();

            Vector2 dir = (_patrolTarget - pos).normalized;
            _rb.velocity = dir * moveSpeed;
            if (dir.sqrMagnitude > 0.01f && bodyRenderer != null)
                bodyRenderer.flipX = dir.x < 0f;
        }

        private void ChaseTick(float dt)
        {
            if (_target == null) return;
            Vector2 dir = ((Vector2)_target.position - (Vector2)transform.position).normalized;
            _rb.velocity = dir * chaseSpeed;
            if (bodyRenderer != null && Mathf.Abs(dir.x) > 0.05f)
                bodyRenderer.flipX = dir.x < 0f;
        }

        private void PickPatrolTarget()
        {
            Vector2 rand = UnityEngine.Random.insideUnitCircle * patrolRadius;
            _patrolTarget = _patrolOrigin + rand;
            _stateTimer = UnityEngine.Random.Range(1.5f, 3.5f);
        }

        private void FaceTarget()
        {
            if (_target == null || bodyRenderer == null) return;
            bodyRenderer.flipX = _target.position.x < transform.position.x;
        }

        // ------------------------------------------------------------------
        //  TẤN CÔNG
        // ------------------------------------------------------------------

        private void PerformAttack()
        {
            if (animator != null) animator.SetTrigger(HashAttack);

            if (ranged)
            {
                if (projectilePrefab == null) return;
                Vector3 origin = projectileSpawn != null ? projectileSpawn.position : transform.position;
                Vector2 dir = ((Vector2)_target.position - (Vector2)origin).normalized;
                var proj = ObjectPooler.Instance != null
                    ? ObjectPooler.Instance.Spawn(projectilePrefab, origin)
                    : Instantiate(projectilePrefab, origin, Quaternion.identity);
                var pc = proj.GetComponent<EnemyProjectile>();
                if (pc != null) pc.Launch(dir * projectileSpeed, damage, element, stats);
            }
            else
            {
                // Cận chiến: chỉ trúng nếu mục tiêu còn trong tầm khi đòn đánh "chạm".
                if (_target == null) return;
                float sqr = ((Vector2)_target.position - (Vector2)transform.position).sqrMagnitude;
                if (sqr > (attackRange * 1.25f) * (attackRange * 1.25f)) return;

                var damageable = _target.GetComponentInParent<IDamageable>();
                if (damageable == null || damageable.IsDead) return;

                var info = new DamageInfo(stats, element, damage, _target.position, "enemy");
                damageable.TakeDamage(info);

                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.Spawn(_target.position, Mathf.RoundToInt(damage), false, new Color(1f, 0.45f, 0.4f));
            }
        }

        // ------------------------------------------------------------------
        //  NHẬN ĐÒN
        // ------------------------------------------------------------------

        /// <summary>
        /// IDamageable: game (phi kiếm / đạn) gọi hàm này.
        /// Chuyển tiếp sang CharacterStats để trừ máu + kích hoạt phản hồi.
        /// </summary>
        public void TakeDamage(in DamageInfo info)
        {
            if (stats == null) { OnHitFeedback(info); return; }
            stats.TakeDamage(info);   // CharacterStats.TakeDamage phát Damaged; OnHitFeedback gọi riêng bên dưới
            OnHitFeedback(info);
        }

        /// <summary>CharacterStats gọi qua DamageDealer hoặc khi nhận đòn trực tiếp.</summary>
        public void OnHitFeedback(in DamageInfo info)
        {
            if (_state == AiState.Dead) return;

            _hitFlashTimer = 0.08f;                       // nháy trắng 80ms
            if (bodyRenderer != null)
            {
                var c = _originalColor;
                c.a = 1f;
                bodyRenderer.color = new Color(1f, 1f, 1f, c.a);
            }

            // Knockback nhẹ ngược hướng đòn.
            Vector2 knockDir = ((Vector2)transform.position - info.HitPoint).normalized;
            if (knockDir.sqrMagnitude < 0.01f) knockDir = Vector2.up;
            _rb.velocity += knockDir * hurtKnockback;

            if (animator != null) animator.SetTrigger(HashHurt);
            _state = AiState.Hurt;
            _stateTimer = 0.18f;

            // Nếu chưa từng thấy người chơi, giờ biết rồi.
            if (info.Source != null)
            {
                var statsOwner = info.Source as Component;
                if (statsOwner != null && _target == null) _target = statsOwner.transform;
            }
        }

        // ------------------------------------------------------------------
        //  MÁU, CHẾT, RƠI ĐỒ
        // ------------------------------------------------------------------

        private void UpdateHealthBar()
        {
            if (healthBarFill == null || stats == null) return;
            float p = CurrentHealth01;
            var s = healthBarFill.localScale;
            healthBarFill.localScale = new Vector3(Mathf.Clamp01(p), s.y, s.z);
            healthBarFill.gameObject.SetActive(p < 0.999f); // ẩn khi đầy máu cho gọn
        }

        private void HandleDied()
        {
            _state = AiState.Dead;
            if (animator != null) animator.SetTrigger(HashDead);
            if (_rb != null) _rb.velocity = Vector2.zero;

            EventBus.RaiseEnemyKilled(new EnemyKilledInfo
            {
                EnemyId = enemyId,
                Position = transform.position,
                EnemyLevel = enemyLevel,
                CultivationReward = cultivationReward,
            });

            gameObject.SetActive(false);   // LootDropper lắng nghe EnemyKilled để rơi đồ
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectRadius);
            Gizmos.color = new Color(1f, 0.3f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
        }
    }

    /// <summary>Đạn linh lực của quái (ranged). Dùng IPoolable để trả về pool.</summary>
    public class EnemyProjectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private float lifetime = 3f;

        private Vector2 _velocity;
        private float _damage;
        private SpiritElement _element;
        private CharacterStats _owner;
        private float _age;

        public void Launch(Vector2 velocity, float damage, SpiritElement element, CharacterStats owner)
        {
            _velocity = velocity;
            _damage = damage;
            _element = element;
            _owner = owner;
            _age = 0f;
        }

        private void Update()
        {
            transform.position += (Vector3)(_velocity * Time.deltaTime);
            _age += Time.deltaTime;
            if (_age >= lifetime)
            {
                DespawnSelf();
                return;
            }

            // Va chạm với người chơi (OverlapCircle cực nhỏ, không cần collider).
            var player = GameManager.Instance != null ? GameManager.Instance.PlayerStats : null;
            if (player == null || player.IsDead) return;

            float sqr = ((Vector2)player.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (sqr < 0.25f)
            {
                player.TakeDamage(new DamageInfo(_owner, _element, _damage, transform.position, "enemy_projectile"));
                if (FloatingTextPool.Instance != null)
                    FloatingTextPool.Instance.Spawn(transform.position, Mathf.RoundToInt(_damage), false, new Color(1f, 0.4f, 0.4f));
                DespawnSelf();
            }
        }

        private void DespawnSelf()
        {
            if (ObjectPooler.Instance != null) ObjectPooler.Instance.Despawn(gameObject);
            else Destroy(gameObject);
        }

        public void OnDespawn()
        {
            _velocity = Vector2.zero;
            _age = 0f;
        }
    }
}
