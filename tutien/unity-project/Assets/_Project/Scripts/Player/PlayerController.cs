using UnityEngine;

namespace TuTien
{
    /// <summary>
    /// ĐIỀU KHIỂN NHÂN VẬT 2D TOP-DOWN bằng Virtual Joystick + nút ngữ cảnh.
    ///
    /// THIẾT KẾ (phương án Hybrid của tài liệu):
    ///   - Di chuyển tự do bằng joystick (khám phá động phủ, hái thuốc).
    ///   - Nút "Tĩnh Tọa" chỉ hiện khi đứng yên ⇒ chuyển sang chế độ thiền (nửa trên màn hình
    ///     vẫn hiển thị cảnh nhân vật ngồi thiền, kiếm bay quanh — đúng kiến trúc lai).
    ///   - Nút ngữ cảnh (Tương tác) tự đổi icon theo vật thể gần nhất (linh thảo, quái, lò đan).
    ///
    /// TỐI ƯU:
    ///   - Rigidbody2D.velocity gán mỗi frame (không dùng AddForce ⇒ không trôi dạt).
    ///   - Animator dùng hash int, không string mỗi frame.
    ///   - Không GetComponent trong Update; cache hết ở Awake.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private CharacterStats stats;
        [SerializeField] private CultivationManager cultivation;
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Transform visualRoot;         // child chứa sprite (để flip mà không lật collider)

        [Header("Di chuyển")]
        [SerializeField] private float acceleration = 40f;
        [SerializeField] private float deceleration = 60f;
        [Tooltip("Ngưỡng nhỏ hơn coi như đứng yên (để hiện nút Tĩnh Tọa).")]
        [SerializeField] private float idleThreshold = 0.1f;

        [Header("Nút ngữ cảnh (gán trong Inspector)")]
        [SerializeField] private GameObject meditateButton;
        [SerializeField] private GameObject interactButton;
        [SerializeField] private float interactRadius = 1.6f;
        [SerializeField] private LayerMask interactMask;

        // ----- Animator hashes -----
        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashMoveX = Animator.StringToHash("MoveX");
        private static readonly int HashMoveY = Animator.StringToHash("MoveY");
        private static readonly int HashMeditate = Animator.StringToHash("Meditate");
        private static readonly int HashAttack = Animator.StringToHash("Attack");

        // ----- Runtime -----
        private Rigidbody2D _rb;
        private Vector2 _velocity;
        private Vector2 _lastFacing = Vector2.down;
        private bool _controlLocked;
        private bool _isMeditating;
        private Collider2D _nearestInteractable;

        private static readonly Collider2D[] InteractBuffer = new Collider2D[8];

        public bool HasMoveInput => joystick != null && joystick.Input.sqrMagnitude > 0.01f;
        public bool IsMeditating => _isMeditating;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate; // quan trọng cho pixel art mượt

            if (stats == null) stats = GetComponent<CharacterStats>();
            if (cultivation == null) cultivation = FindObjectOfType<CultivationManager>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            if (_controlLocked) return;

            bool moving = HasMoveInput;
            bool dead = stats != null && stats.IsDead;

            // ----- Nút Tĩnh Tọa: chỉ hiện khi đứng yên & không thiền -----
            // (dùng tốc độ thực tế, không chỉ joystick: người chơi có thể buông tay nhưng còn trượt)
            if (meditateButton != null && !_isMeditating)
            {
                bool idle = !moving && !dead && _velocity.sqrMagnitude < idleThreshold * idleThreshold;
                if (meditateButton.activeSelf != idle) meditateButton.SetActive(idle);
            }

            // ----- Nút tương tác ngữ cảnh -----
            UpdateInteractButton();

            // ----- Animator -----
            if (animator != null)
            {
                Vector2 input = joystick != null ? joystick.Input : Vector2.zero;
                animator.SetFloat(HashSpeed, _velocity.magnitude);
                animator.SetFloat(HashMoveX, input.x);
                animator.SetFloat(HashMoveY, input.y);
                animator.SetBool(HashMeditate, _isMeditating);
            }

            // ----- Flip sprite theo hướng ngang -----
            // Ưu tiên flip visualRoot (child) để collider/point không lật theo; nếu chưa
            // tách visual thì flip thẳng SpriteRenderer.
            if (Mathf.Abs(_velocity.x) > 0.05f)
            {
                bool faceLeft = _velocity.x < 0f;
                if (visualRoot != null)
                {
                    Vector3 s = visualRoot.localScale;
                    s.x = Mathf.Abs(s.x) * (faceLeft ? -1f : 1f);
                    visualRoot.localScale = s;
                }
                else if (spriteRenderer != null)
                {
                    spriteRenderer.flipX = faceLeft;
                }
            }

        }

        private void FixedUpdate()
        {
            if (_controlLocked || _isMeditating || (stats != null && stats.IsDead))
            {
                _velocity = Vector2.MoveTowards(_velocity, Vector2.zero, deceleration * Time.fixedDeltaTime);
                _rb.velocity = _velocity;
                return;
            }

            Vector2 input = joystick != null ? joystick.Input : Vector2.zero;
            float speed = stats != null ? stats.GetStat(StatType.MoveSpeed) : 3.2f;
            Vector2 desired = input * speed;

            // Gia tốc / giảm tốc: cảm giác "nặng" hơn, đúng chất tu tiên.
            float rate = desired.sqrMagnitude > 0.01f ? acceleration : deceleration;
            _velocity = Vector2.MoveTowards(_velocity, desired, rate * Time.fixedDeltaTime);
            _rb.velocity = _velocity;

            if (_velocity.sqrMagnitude > 0.01f) _lastFacing = _velocity.normalized;
        }

        // ------------------------------------------------------------------
        //  NÚT TĨNH TỌA
        // ------------------------------------------------------------------

        /// <summary>Gắn vào OnClick của nút "Tĩnh Tọa".</summary>
        public void ToggleMeditation()
        {
            if (_controlLocked || (stats != null && stats.IsDead)) return;
            _isMeditating = !_isMeditating;

            if (_isMeditating)
            {
                _velocity = Vector2.zero;
                _rb.velocity = Vector2.zero;
                // Mở trận pháp tĩnh tọa bằng pixelfx (magic circle) — xem FxSpawner.
                if (FxSpawner.Instance != null)
                    FxSpawner.Instance.SpawnLoopingAt("FxMagicCircleCast", transform.position, 0f);
            }
            else
            {
                if (FxSpawner.Instance != null) FxSpawner.Instance.StopLoop("FxMagicCircleCast");
            }

            cultivation?.SetMeditating(_isMeditating);
            if (meditateButton != null) meditateButton.SetActive(false);
        }

        // ------------------------------------------------------------------
        //  TƯƠNG TÁC NGỮ CẢNH
        // ------------------------------------------------------------------

        private void UpdateInteractButton()
        {
            if (interactButton == null) return;

            int count = Physics2D.OverlapCircleNonAlloc(transform.position, interactRadius, InteractBuffer, interactMask);
            _nearestInteractable = null;
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var col = InteractBuffer[i];
                if (col == null || col.gameObject == gameObject) continue;
                float d = (col.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; _nearestInteractable = col; }
            }
            interactButton.SetActive(_nearestInteractable != null && !_isMeditating);
        }

        /// <summary>Gắn vào OnClick của nút "Tương Tác".</summary>
        public void Interact()
        {
            if (_nearestInteractable == null) return;
            var interactable = _nearestInteractable.GetComponentInParent<IInteractable>();
            interactable?.Interact(gameObject);
        }

        // ------------------------------------------------------------------
        //  KHOÁ ĐIỀU KHIỂN (dùng cho độ kiếp / hội thoại / cutscene)
        // ------------------------------------------------------------------

        public void SetControlLocked(bool locked)
        {
            _controlLocked = locked;
            if (locked)
            {
                _velocity = Vector2.zero;
                if (_rb != null) _rb.velocity = Vector2.zero;
                if (meditateButton != null) meditateButton.SetActive(false);
                if (interactButton != null) interactButton.SetActive(false);
            }
        }

        /// <summary>Bật animation chém (gọi từ SwordSkill).</summary>
        public void PlayAttack()
        {
            if (animator != null) animator.SetTrigger(HashAttack);
        }

        /// <summary>Đặt vị trí khi load save (tránh rơi vào collider).</summary>
        public void Teleport(Vector3 position)
        {
            _rb.position = position;
            transform.position = position;
        }
    }

    /// <summary>Vật thể tương tác được (linh thảo, lò đan, NPC, rương…).</summary>
    public interface IInteractable
    {
        void Interact(GameObject interactor);
    }
}
