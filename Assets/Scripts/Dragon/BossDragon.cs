using System.Collections;
using System.Collections.Generic;
using Mossbound.Combat;
using Mossbound.Gameplay;
using Mossbound.Level;
using Mossbound.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Mossbound.Enemies
{
    [RequireComponent(typeof(Collider2D))]
    public class BossDragon : MonoBehaviour, IDamageable, IResettable
    {
        [System.Serializable]
        public class Phase
        {
            [Tooltip("Фаза діє, коли здоров'я (0..1) не більше за це значення.")]
            [Range(0f, 1f)] public float startsBelowHealth = 1f;
            [Min(1)] public int comboMin = 2;
            [Min(1)] public int comboMax = 3;
            [Tooltip("Множник швидкості всіх рухів і атак.")]
            [Min(0.1f)] public float speedScale = 1f;
            [Tooltip("Множник часу підказок (менше = складніше).")]
            [Min(0.1f)] public float telegraphScale = 1f;
            [Tooltip("Скільки секунд дракон лежить виснажений після комбо.")]
            [Min(0.5f)] public float exhaustTime = 4f;
        }

        private enum Attack { Bite, Fire, Roar, Swoop, Sweep }
        private const int AttackCount = 5;

        [Header("Health")]
        [SerializeField, Min(1)] private int maxHealth = 20;
        [SerializeField, Min(1)] private int maxHitsPerExhaust = 5;
        [SerializeField] private Color hitFlashColor = new Color(1f, 0.5f, 0.5f);
        [SerializeField, Min(0.01f)] private float hitFlashDuration = 0.1f;

        [Header("Arena markers")]
        [Tooltip("Де дракон чекає перед боєм (і куди він переноситься після інтро).")]
        [SerializeField] private Transform perchPoint;
        [Tooltip("Точка на підлозі арени: її Y це висота підлоги.")]
        [SerializeField] private Transform landingPoint;
        [Tooltip("Ліва й права точки в повітрі: задають межі арени по X і висоту польоту.")]
        [SerializeField] private Transform airLeft;
        [SerializeField] private Transform airRight;
        [Tooltip("Точка за межами екрана, куди він летить після діалогу. Порожньо = 25 одиниць угору.")]
        [SerializeField] private Transform introExitPoint;

        [Header("Phases")]
        [SerializeField] private Phase[] phases =
        {
            new Phase { startsBelowHealth = 1f,    comboMin = 2, comboMax = 3, speedScale = 1f,    telegraphScale = 1f,    exhaustTime = 4f },
            new Phase { startsBelowHealth = 0.66f, comboMin = 3, comboMax = 4, speedScale = 1.15f, telegraphScale = 0.85f, exhaustTime = 3.5f },
            new Phase { startsBelowHealth = 0.33f, comboMin = 3, comboMax = 5, speedScale = 1.3f,  telegraphScale = 0.7f,  exhaustTime = 3f }
        };

        [Header("Common")]
        [SerializeField, Min(0f)] private float fightStartDelay = 1.5f;
        [SerializeField, Min(1f)] private float flySpeed = 7f;
        [SerializeField, Min(1f)] private float introFlySpeed = 8f;
        [SerializeField, Min(0f)] private float introRoarTime = 1f;
        [SerializeField, Min(0f)] private float deathDelay = 1.5f;
        [Tooltip("Якщо гравець вище за цю висоту над підлогою, атаки обираються інакше.")]
        [SerializeField, Min(0f)] private float highPlayerHeight = 2.5f;
        [SerializeField, Min(1)] private int damage = 1;
        [SerializeField] private LayerMask targetLayers = ~0;

        [Header("Bite (земля): ривок і укус")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 3.5f;
        [SerializeField, Min(0.1f)] private float biteWindup = 0.5f;
        [SerializeField, Min(0.05f)] private float biteActive = 0.2f;
        [SerializeField, Min(0f)] private float biteRecovery = 0.9f;
        [SerializeField, Min(0.1f)] private float biteRadius = 1.2f;
        [SerializeField] private Vector2 biteOffset = new Vector2(1.3f, 0.8f);
        [SerializeField, Min(0f)] private float biteLungeSpeed = 6f;

        [Header("Fire breath (земля): вогняний струмінь")]
        [SerializeField, Min(0.1f)] private float fireWindup = 0.8f;
        [SerializeField, Min(0.1f)] private float fireDuration = 1.2f;
        [SerializeField, Min(0f)] private float fireRecovery = 1f;
        [SerializeField, Min(1f)] private float fireLength = 6f;
        [Tooltip("Висота струменя над підлогою. Гравець на платформі вище за це в безпеці.")]
        [SerializeField, Min(0.5f)] private float fireHeight = 1.6f;

        [Header("Roar (земля): ударна хвиля")]
        [SerializeField, Min(0.1f)] private float roarWindup = 0.7f;
        [SerializeField, Min(0f)] private float roarImpactDelay = 0.35f;
        [SerializeField, Min(0f)] private float roarRecovery = 0.8f;
        [SerializeField, Min(1f)] private float roarRadius = 7f;
        [Tooltip("Хвиля б'є лише гравця на землі й не вище за цю висоту над підлогою.")]
        [SerializeField, Min(0.5f)] private float roarBand = 2.2f;
        [SerializeField] private UnityEvent onRoar;

        [Header("Swoop (повітря): пікірування на гравця")]
        [SerializeField, Min(0.1f)] private float swoopTelegraph = 0.8f;
        [SerializeField, Min(1f)] private float diveSpeed = 13f;
        [SerializeField, Min(0f)] private float diveHeightAboveFloor = 1.2f;
        [SerializeField, Min(0f)] private float sweepDistance = 3f;
        [SerializeField, Min(0f)] private float swoopRecovery = 0.8f;

        [Header("Sweep (повітря): проліт уздовж арени")]
        [SerializeField, Min(0.1f)] private float sweepTelegraph = 0.9f;
        [SerializeField, Min(1f)] private float sweepSpeed = 14f;
        [Tooltip("Висоти (над підлогою), на яких він може пролетіти. Постав їх на висоти платформ.")]
        [SerializeField] private float[] sweepLaneHeights = { 1f, 4.5f, 8f };

        [Header("Contact damage (під час пікірування й прольоту)")]
        [SerializeField, Min(0.1f)] private float contactRadius = 1.1f;
        [SerializeField] private Vector2 contactOffset;

        [Header("Підказки кольором")]
        [SerializeField] private Color biteColor = new Color(1f, 0.92f, 0.3f);
        [SerializeField] private Color fireColor = new Color(1f, 0.55f, 0.1f);
        [SerializeField] private Color roarColor = new Color(1f, 1f, 1f);
        [SerializeField] private Color swoopColor = new Color(1f, 0.25f, 0.25f);
        [SerializeField] private Color sweepColor = new Color(0.75f, 0.35f, 1f);
        [Tooltip("Легкий відтінок, поки дракона можна бити.")]
        [SerializeField] private Color vulnerableColor = new Color(0.7f, 0.88f, 1f);

        [Header("Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [Tooltip("Увімкни, якщо оригінальний спрайт дракона дивиться вправо.")]
        [SerializeField] private bool spriteFacesRight = true;
        [Tooltip("Параметри аніматора. Якщо такого параметра нема, виклик просто пропускається.")]
        [SerializeField] private string flyParameter = "Flying";
        [SerializeField] private string walkParameter = "Walking";
        [SerializeField] private string biteTrigger = "Bite";
        [SerializeField] private string fireTrigger = "Fire";
        [SerializeField] private string roarTrigger = "Roar";
        [SerializeField] private string hurtTrigger = "Hurt";
        [SerializeField] private string dieTrigger = "Die";

        [Header("Finale (діалог і вибір)")]
        [Tooltip("Якщо є BossFinale, дракон не гине від ударів, а здається, коли здоров'я падає до цього значення.")]
        [SerializeField] private bool surrenderBeforeDeath = true;
        [SerializeField, Min(1)] private int surrenderAtHealth = 2;
        [SerializeField, Min(0f)] private float surrenderPause = 0.8f;

        [Header("Hooks")]
        [SerializeField] private BossArenaTrigger arena;
        [SerializeField] private UnityEvent onDefeated;

        private readonly HashSet<string> animatorParams = new HashSet<string>();
        private Collider2D bodyCollider;
        private Transform player;
        private PlayerController playerController;
        private Color baseColor = Color.white;
        private int currentHealth;
        private int hitsThisWindow;
        private int lastAttack = -1;
        private int prevAttack = -1;
        private int facingDir = 1;
        private bool introDone;
        private bool introRunning;
        private bool fightRunning;
        private bool contactActive;
        private bool vulnerable;
        private bool grounded;
        private bool defeated;
        private bool surrendered;

        public event System.Action<int, int> HealthChanged;

        public event System.Action Surrendered;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public bool IsDefeated => defeated;

        private float FloorY => landingPoint.position.y;
        private float HoverY => (airLeft.position.y + airRight.position.y) * 0.5f;
        private float DiveLowY => FloorY + diveHeightAboveFloor;
        private float PlayerX => player != null ? player.position.x : transform.position.x;
        private float PlayerY => player != null ? player.position.y : FloorY;

        private Phase CurrentPhase
        {
            get
            {
                float ratio = (float)currentHealth / maxHealth;
                Phase chosen = phases[0];
                foreach (Phase phase in phases)
                {
                    if (ratio <= phase.startsBelowHealth)
                        chosen = phase;
                }
                return chosen;
            }
        }

        private void Awake()
        {
            bodyCollider = GetComponent<Collider2D>();
            bodyCollider.isTrigger = true;

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (spriteRenderer != null)
                baseColor = spriteRenderer.color;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                foreach (AnimatorControllerParameter parameter in animator.parameters)
                    animatorParams.Add(parameter.name);
            }

            currentHealth = maxHealth;

            if (perchPoint == null || landingPoint == null || airLeft == null || airRight == null
                || phases == null || phases.Length == 0)
            {
                Debug.LogError($"{nameof(BossDragon)} on '{name}': призначте Perch, Landing, Air Left, Air Right і хоча б одну фазу.", this);
                enabled = false;
                return;
            }

            WorldReset.Register(this);
        }

        private void Start()
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                player = playerObject.transform;
                playerController = playerObject.GetComponentInParent<PlayerController>();
            }
        }

        private void OnDestroy()
        {
            WorldReset.Unregister(this);
        }

        private void FixedUpdate()
        {
            if (contactActive)
                DamageCircle((Vector2)transform.position + contactOffset, contactRadius);
        }

        public void PlayIntroLeave()
        {
            if (!enabled || introDone || introRunning)
                return;

            introRunning = true;
            StartCoroutine(IntroLeaveRoutine());
        }

        public void BeginFight()
        {
            if (!enabled || defeated || fightRunning)
                return;

            if (!introDone)
            {
                introDone = true;
                introRunning = false;
                StopAllCoroutines();
                MoveToPerch();
            }

            fightRunning = true;
            StartCoroutine(FightLoop());
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (defeated || surrendered || !vulnerable)
                return false;

            bool hasFinale = surrenderBeforeDeath && Surrendered != null;

            int next = currentHealth - info.Amount;
            currentHealth = Mathf.Max(hasFinale ? 1 : 0, next);

            hitsThisWindow++;
            HealthChanged?.Invoke(currentHealth, maxHealth);
            SetTrigger(hurtTrigger);
            StartCoroutine(HitFlash());

            if (currentHealth == 0)
                Die();
            else if (hasFinale && currentHealth <= surrenderAtHealth)
                Surrender();

            return true;
        }

        public void SaveState() { }

        public void RestoreState()
        {
            if (defeated || surrendered || !introDone)
                return;

            StopAllCoroutines();
            contactActive = false;
            vulnerable = false;
            fightRunning = false;
            grounded = false;
            hitsThisWindow = 0;
            lastAttack = -1;
            prevAttack = -1;
            currentHealth = maxHealth;
            HealthChanged?.Invoke(currentHealth, maxHealth);

            MoveToPerch();
            RefreshColor();
            SetFlying(false);
            SetWalking(false);
        }


        private IEnumerator IntroLeaveRoutine()
        {
            SetTrigger(roarTrigger);
            yield return new WaitForSeconds(introRoarTime);

            SetFlying(true);
            Vector2 exit = introExitPoint != null
                ? (Vector2)introExitPoint.position
                : (Vector2)transform.position + Vector2.up * 25f;
            yield return MoveTo(exit, introFlySpeed);

            MoveToPerch();
            SetFlying(false);
            introDone = true;
            introRunning = false;
        }


        private IEnumerator FightLoop()
        {
            grounded = false;
            SetFlying(true);

            yield return new WaitForSeconds(fightStartDelay);
            yield return MoveTo(new Vector2(transform.position.x, HoverY), flySpeed);

            while (true)
            {
                Phase phase = CurrentPhase;
                int steps = Random.Range(phase.comboMin, Mathf.Max(phase.comboMin, phase.comboMax) + 1);

                for (int i = 0; i < steps; i++)
                {
                    Attack attack = PickAttack();
                    prevAttack = lastAttack;
                    lastAttack = (int)attack;
                    yield return RunAttack(attack, phase);
                }

                yield return Exhaust(phase);
            }
        }

        private IEnumerator RunAttack(Attack attack, Phase phase)
        {
            switch (attack)
            {
                case Attack.Bite: return BiteAttack(phase);
                case Attack.Fire: return FireAttack(phase);
                case Attack.Roar: return RoarAttack(phase);
                case Attack.Swoop: return SwoopAttack(phase);
                default: return SweepAttack(phase);
            }
        }

        private Attack PickAttack()
        {
            float dx = Mathf.Abs(PlayerX - transform.position.x);
            bool high = PlayerY - FloorY > highPlayerHeight;

            float[] weights = new float[AttackCount];
            weights[(int)Attack.Bite] = high ? 0.3f : (dx < 5f ? 3f : 1.2f);
            weights[(int)Attack.Fire] = high ? 0.8f : (dx > 3f ? 2.5f : 1.2f);
            weights[(int)Attack.Roar] = high ? 0.4f : (dx < roarRadius ? 2f : 0.8f);
            weights[(int)Attack.Swoop] = high ? 3f : 1.5f;
            weights[(int)Attack.Sweep] = 2f;

            if (Random.value < 0.15f)
            {
                for (int i = 0; i < AttackCount; i++)
                    weights[i] = 1f;
            }

            if (lastAttack >= 0)
                weights[lastAttack] = 0f;
            if (prevAttack >= 0)
                weights[prevAttack] *= 0.4f;

            float total = 0f;
            foreach (float weight in weights)
                total += weight;

            float roll = Random.value * total;
            for (int i = 0; i < AttackCount; i++)
            {
                roll -= weights[i];
                if (roll <= 0f && weights[i] > 0f)
                    return (Attack)i;
            }

            return Attack.Swoop;
        }


        private IEnumerator BiteAttack(Phase phase)
        {
            float s = phase.speedScale;
            yield return EnsureGrounded();

            yield return WalkTowardsPlayer(biteRadius + 0.8f, walkSpeed * s, 1.5f);

            yield return Tell(biteWindup * phase.telegraphScale, biteColor, 0f, true);
            SetTrigger(biteTrigger);

            float timer = 0f;
            while (timer < biteActive)
            {
                timer += Time.deltaTime;
                SetX(ClampX(transform.position.x + facingDir * biteLungeSpeed * s * Time.deltaTime));
                DamageCircle((Vector2)transform.position + new Vector2(biteOffset.x * facingDir, biteOffset.y), biteRadius);
                yield return null;
            }

            yield return Recover(biteRecovery);
        }

        private IEnumerator FireAttack(Phase phase)
        {
            yield return EnsureGrounded();

            yield return Tell(fireWindup * phase.telegraphScale, fireColor, 0f, true);
            SetTrigger(fireTrigger);

            Vector2 size = new Vector2(fireLength, fireHeight);
            float timer = 0f;
            while (timer < fireDuration)
            {
                timer += Time.deltaTime;
                Vector2 center = new Vector2(
                    transform.position.x + facingDir * (fireLength * 0.5f + 0.5f),
                    FloorY + fireHeight * 0.5f);
                DamageBox(center, size);
                yield return null;
            }

            yield return Recover(fireRecovery);
        }

        private IEnumerator RoarAttack(Phase phase)
        {
            yield return EnsureGrounded();

            yield return Tell(roarWindup * phase.telegraphScale, roarColor, 0f, true);
            SetTrigger(roarTrigger);
            yield return new WaitForSeconds(roarImpactDelay);

            onRoar.Invoke();

            bool playerGrounded = playerController != null && playerController.Sensor.IsGrounded;
            bool inRange = Mathf.Abs(PlayerX - transform.position.x) <= roarRadius
                        && Mathf.Abs(PlayerY - FloorY) <= roarBand;

            if (playerGrounded && inRange && player != null)
            {
                IDamageable target = player.GetComponentInParent<IDamageable>();
                if (target != null)
                    target.TakeDamage(new DamageInfo(damage, transform.position));
            }

            yield return Recover(roarRecovery);
        }


        private IEnumerator SwoopAttack(Phase phase)
        {
            float s = phase.speedScale;
            yield return EnsureAirborne();

            yield return MoveTo(new Vector2(ClampX(PlayerX), HoverY), flySpeed * s);
            yield return Tell(swoopTelegraph * phase.telegraphScale, swoopColor, flySpeed * 0.5f * s, true);

            float targetY = Mathf.Max(DiveLowY, Mathf.Min(PlayerY, HoverY - 1f));
            Vector2 target = new Vector2(ClampX(PlayerX), targetY);
            float startX = transform.position.x;

            contactActive = true;
            yield return MoveTo(target, diveSpeed * s);

            float direction = Mathf.Sign(target.x - startX);
            Vector2 sweepEnd = new Vector2(ClampX(target.x + direction * sweepDistance), target.y);
            yield return MoveTo(sweepEnd, diveSpeed * 0.8f * s);
            contactActive = false;

            if (target.y <= DiveLowY + 0.75f)
                yield return Recover(swoopRecovery);

            yield return MoveTo(new Vector2(sweepEnd.x, HoverY), flySpeed * s);
        }

        private IEnumerator SweepAttack(Phase phase)
        {
            float s = phase.speedScale;
            yield return EnsureAirborne();

            float laneY = ChooseLaneY();
            bool fromLeft = Random.value < 0.5f;
            Vector2 start = new Vector2(fromLeft ? airLeft.position.x : airRight.position.x, laneY);
            Vector2 end = new Vector2(fromLeft ? airRight.position.x : airLeft.position.x, laneY);

            yield return MoveTo(start, flySpeed * 1.4f * s);
            FaceTowards(end.x - start.x);
            yield return Tell(sweepTelegraph * phase.telegraphScale, sweepColor, 0f, false);

            contactActive = true;
            yield return MoveTo(end, sweepSpeed * s);
            contactActive = false;

            yield return MoveTo(new Vector2(end.x, HoverY), flySpeed * s);
        }

        private float ChooseLaneY()
        {
            if (sweepLaneHeights == null || sweepLaneHeights.Length == 0)
                return FloorY + 1f;

            float playerHeight = PlayerY - FloorY;
            int index = Random.Range(0, sweepLaneHeights.Length);

            if (Random.value < 0.6f)
            {
                float best = float.MaxValue;
                for (int i = 0; i < sweepLaneHeights.Length; i++)
                {
                    float distance = Mathf.Abs(sweepLaneHeights[i] - playerHeight);
                    if (distance < best)
                    {
                        best = distance;
                        index = i;
                    }
                }
            }

            return FloorY + sweepLaneHeights[index];
        }


        private IEnumerator Recover(float duration)
        {
            OpenWindow();
            yield return new WaitForSeconds(duration);
            CloseWindow();
        }

        private IEnumerator Exhaust(Phase phase)
        {
            yield return EnsureGrounded();

            OpenWindow();
            float timer = 0f;
            while (timer < phase.exhaustTime && hitsThisWindow < maxHitsPerExhaust)
            {
                timer += Time.deltaTime;
                FaceTowards(PlayerX - transform.position.x);
                yield return null;
            }
            CloseWindow();
        }

        private void OpenWindow()
        {
            vulnerable = true;
            hitsThisWindow = 0;
            RefreshColor();
        }

        private void CloseWindow()
        {
            vulnerable = false;
            RefreshColor();
        }


        private void Surrender()
        {
            surrendered = true;
            fightRunning = false;
            contactActive = false;
            vulnerable = false;
            StopAllCoroutines();
            StartCoroutine(SurrenderRoutine());
        }

        private IEnumerator SurrenderRoutine()
        {
            RefreshColor();
            SetWalking(false);

            if (!grounded)
            {
                yield return MoveTo(new Vector2(ClampX(transform.position.x), FloorY), flySpeed * 1.3f);
                grounded = true;
            }

            SetFlying(false);
            FaceTowards(PlayerX - transform.position.x);

            yield return new WaitForSeconds(surrenderPause);
            Surrendered?.Invoke();
        }

        public void Spare()
        {
            if (!surrendered || defeated)
                return;

            StartCoroutine(SpareRoutine());
        }

        private IEnumerator SpareRoutine()
        {
            SetFlying(true);
            grounded = false;
            yield return MoveTo(new Vector2(transform.position.x, HoverY), flySpeed * 0.6f);

            Vector2 exit = introExitPoint != null
                ? (Vector2)introExitPoint.position
                : (Vector2)transform.position + Vector2.up * 25f;
            yield return MoveTo(exit, flySpeed * 0.8f);
        }

        public void Kill()
        {
            if (defeated)
                return;

            currentHealth = 0;
            HealthChanged?.Invoke(currentHealth, maxHealth);
            Die();
        }


        private void Die()
        {
            defeated = true;
            fightRunning = false;
            contactActive = false;
            vulnerable = false;
            StopAllCoroutines();
            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            bodyCollider.enabled = false;
            SetFlying(false);
            SetWalking(false);
            SetTrigger(dieTrigger);

            if (spriteRenderer != null)
                spriteRenderer.color = baseColor;

            yield return new WaitForSeconds(deathDelay);

            onDefeated.Invoke();
            if (arena != null)
                arena.WinFight();
        }

        private IEnumerator HitFlash()
        {
            if (spriteRenderer == null)
                yield break;

            spriteRenderer.color = hitFlashColor;
            yield return new WaitForSeconds(hitFlashDuration);
            RefreshColor();
        }


        private IEnumerator EnsureGrounded()
        {
            if (grounded)
                yield break;

            float x = ClampX(transform.position.x);
            yield return MoveTo(new Vector2(x, FloorY), flySpeed * 1.3f);
            grounded = true;
            SetFlying(false);
        }

        private IEnumerator EnsureAirborne()
        {
            if (!grounded)
                yield break;

            grounded = false;
            SetFlying(true);
            yield return MoveTo(new Vector2(transform.position.x, HoverY), flySpeed);
        }

        private IEnumerator WalkTowardsPlayer(float stopDistance, float speed, float maxTime)
        {
            SetWalking(true);
            float timer = 0f;
            while (timer < maxTime)
            {
                float dx = PlayerX - transform.position.x;
                if (Mathf.Abs(dx) <= stopDistance)
                    break;

                timer += Time.deltaTime;
                FaceTowards(dx);
                SetX(Mathf.MoveTowards(transform.position.x, ClampX(PlayerX), speed * Time.deltaTime));
                yield return null;
            }
            SetWalking(false);
            FaceTowards(PlayerX - transform.position.x);
        }

        private IEnumerator Tell(float duration, Color color, float trackSpeed, bool facePlayer)
        {
            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;

                if (spriteRenderer != null)
                    spriteRenderer.color = Color.Lerp(baseColor, color, Mathf.PingPong(timer * 8f, 1f));

                if (trackSpeed > 0f)
                    SetX(Mathf.MoveTowards(transform.position.x, ClampX(PlayerX), trackSpeed * Time.deltaTime));
                if (facePlayer)
                    FaceTowards(PlayerX - transform.position.x);

                yield return null;
            }

            RefreshColor();
        }

        private IEnumerator MoveTo(Vector2 target, float speed)
        {
            while (((Vector2)transform.position - target).sqrMagnitude > 0.0025f)
            {
                Vector2 current = transform.position;
                Vector2 next = Vector2.MoveTowards(current, target, speed * Time.deltaTime);
                FaceTowards(next.x - current.x);
                transform.position = new Vector3(next.x, next.y, transform.position.z);
                yield return null;
            }

            transform.position = new Vector3(target.x, target.y, transform.position.z);
        }

        private void MoveToPerch()
        {
            transform.position = new Vector3(perchPoint.position.x, perchPoint.position.y, transform.position.z);
        }

        private void SetX(float x)
        {
            transform.position = new Vector3(x, transform.position.y, transform.position.z);
        }

        private float ClampX(float x)
        {
            return Mathf.Clamp(x, airLeft.position.x, airRight.position.x);
        }

        private void FaceTowards(float deltaX)
        {
            if (Mathf.Abs(deltaX) < 0.01f)
                return;

            bool lookingRight = deltaX > 0f;
            facingDir = lookingRight ? 1 : -1;

            if (spriteRenderer != null)
                spriteRenderer.flipX = spriteFacesRight ? !lookingRight : lookingRight;
        }

        private void RefreshColor()
        {
            if (spriteRenderer != null)
                spriteRenderer.color = vulnerable ? vulnerableColor : baseColor;
        }


        private bool DamageCircle(Vector2 center, float radius)
        {
            return DamageTargets(Physics2D.OverlapCircleAll(center, radius, targetLayers));
        }

        private bool DamageBox(Vector2 center, Vector2 size)
        {
            return DamageTargets(Physics2D.OverlapBoxAll(center, size, 0f, targetLayers));
        }

        private bool DamageTargets(Collider2D[] hits)
        {
            bool any = false;
            foreach (Collider2D hit in hits)
            {
                if (hit.gameObject == gameObject)
                    continue;

                if (hit.CompareTag("Player") && hit.TryGetComponent(out IDamageable damageable))
                {
                    if (damageable.TakeDamage(new DamageInfo(damage, transform.position)))
                        any = true;
                }
            }
            return any;
        }


        private void SetFlying(bool flying)
        {
            if (animator != null && animatorParams.Contains(flyParameter))
                animator.SetBool(flyParameter, flying);
        }

        private void SetWalking(bool walking)
        {
            if (animator != null && animatorParams.Contains(walkParameter))
                animator.SetBool(walkParameter, walking);
        }

        private void SetTrigger(string parameter)
        {
            if (animator != null && animatorParams.Contains(parameter))
                animator.SetTrigger(parameter);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere((Vector2)transform.position + contactOffset, contactRadius);

            if (airLeft == null || airRight == null || landingPoint == null)
                return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(airLeft.position, airRight.position);

            Gizmos.color = Color.green;
            Gizmos.DrawLine(new Vector3(airLeft.position.x, FloorY, 0f), new Vector3(airRight.position.x, FloorY, 0f));

            Gizmos.color = new Color(0.75f, 0.35f, 1f);
            if (sweepLaneHeights != null)
            {
                foreach (float lane in sweepLaneHeights)
                {
                    Vector3 a = new Vector3(airLeft.position.x, FloorY + lane, 0f);
                    Vector3 b = new Vector3(airRight.position.x, FloorY + lane, 0f);
                    Gizmos.DrawLine(a, b);
                }
            }

            if (perchPoint != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(perchPoint.position, 0.4f);
            }
        }
    }
}