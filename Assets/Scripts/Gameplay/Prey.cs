using System;
using System.Collections;
using UnityEngine;

namespace Shoot.Gameplay
{
    public enum PreyState
    {
        Idle,
        Wander,
        Flee,
        Dead
    }

    public struct PreyHitResult
    {
        public bool Killed;
        public float RemainingHealth;
    }

    /// <summary>
    /// 猎物行为：待机 / 游走 / 受惊逃跑 / 中弹倒地。
    /// 模型未附带动画时用程序化位移模拟步态，接入 Animator 后自动切换。
    /// </summary>
    public class Prey : MonoBehaviour
    {
        [Header("身份")]
        [SerializeField] string displayName = "猎物";
        [SerializeField] int baseScore = 100;

        [Header("生命")]
        [SerializeField] float maxHealth = 100f;

        [Header("移动")]
        [SerializeField] float wanderSpeed = 1.6f;
        [SerializeField] float fleeSpeed = 6.5f;
        [SerializeField] float wanderRadius = 12f;
        [SerializeField] float idleTimeMin = 1.2f;
        [SerializeField] float idleTimeMax = 3.5f;
        [SerializeField] float turnSpeed = 220f;
        [SerializeField] float arriveDistance = 1.2f;
        [Tooltip("游走时与玩家保持的最小距离，避免贴到镜头前显得悬空")]
        [SerializeField] float minStandoffFromThreat = 13f;

        [Header("飞行模式（鸟类猎物）")]
        [Tooltip("开启后不走地面逻辑，改为沿空中航路飞行，中弹后坠地")]
        [SerializeField] bool flyingPrey;
        [SerializeField] float flightSpeed = 9f;
        [SerializeField] float flightBobAmplitude = 1.2f;
        [Tooltip("横向蛇形机动的速度（米/秒）：0 = 直线飞行")]
        [SerializeField] float flightWeaveAmplitude;
        [SerializeField] float flightWeaveFrequency = 0.9f;
        [SerializeField] float fallGravity = 16f;
        [SerializeField] float flightDespawnDistance = 220f;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] float groundProbeHeight = 6f;

        [Header("迁徙模式（大迁徙地图）")]
        [Tooltip("开启后不走游走逻辑，沿出生朝向匀速穿越场地，走出后回收")]
        [SerializeField] bool migratingPrey;
        [SerializeField] float migrateSpeed = 3.2f;
        [SerializeField] float migrateDistance = 110f;

        [Header("表现")]
        [Tooltip("用于程序化步态的视觉根节点，留空则使用模型根")]
        [SerializeField] Transform visualRoot;
        [Tooltip("模型带动画时拖入，参数名 Speed / Die 为可选")]
        [SerializeField] Animator animator;
        [Tooltip("Walk 剪辑在 1 倍速下对应的地面速度（米/秒），用来让步频跟上位移")]
        [SerializeField] float walkClipSpeed = 1.42f;
        [Tooltip("Run 剪辑在 1 倍速下对应的地面速度（米/秒）")]
        [SerializeField] float runClipSpeed = 8.08f;
        [Tooltip("每隔多少米留下一个脚印（仅雪原场景生效）")]
        [SerializeField] float footprintStride = 1.15f;
        [Tooltip("受惊后钻进雪堆消失（雪原的野兔），而不是一直跑到场外")]
        [SerializeField] bool burrowWhenFleeing;
        [Tooltip("控制器没有 Die 触发参数时，直接播放这个状态名（留空则用 SetTrigger）")]
        [SerializeField] string deathStateName = "";
        [Tooltip("死亡动画会把身体翻成仰面的模型：冻结当前姿势改用程序化侧倒")]
        [SerializeField] bool useProceduralDeath;
        [Tooltip("剪辑自带根节点位移的模型（如仓鸮）：每帧把视觉根搬回原位，避免整只鸟被搬离本体")]
        [SerializeField] bool lockVisualToRoot;
        [SerializeField] float deathFallDuration = 0.9f;
        [SerializeField] float corpseLinger = 1.6f;

        [Header("音效")]
        [Tooltip("猎物身上的 3D 音源，留空则运行时自动补一个")]
        [SerializeField] AudioSource audioSource;
        [Tooltip("中弹但未死时的痛叫")]
        [SerializeField] AudioClip[] hitClips;
        [Tooltip("致命一击的死亡叫声")]
        [SerializeField] AudioClip[] deathClips;
        [Tooltip("待机时偶尔发出的叫声")]
        [SerializeField] AudioClip[] callClips;
        [Tooltip("物种基础音高：兔子这类小体型调高，驯鹿调低，复用同一批素材也不出戏")]
        [SerializeField] float vocalPitch = 1f;
        [SerializeField] Vector2 callIntervalRange = new Vector2(7f, 18f);

        [Header("程序化步态（模型无 AnimatorController 时驱动）")]
        [SerializeField] Transform legFrontLeft;
        [SerializeField] Transform legFrontRight;
        [SerializeField] Transform legBackLeft;
        [SerializeField] Transform legBackRight;
        [Tooltip("鹿的腿骨绕 X 轴前后摆，野猪绕 Z 轴，按模型实测决定")]
        [SerializeField] bool legSwingAroundZ;
        [SerializeField] float legSwingDegrees = 34f;
        [Tooltip("倒毙时前腿往尾部方向收的角度：单段腿骨没有膝关节，靠收拢才不像四根棍子支棱着")]
        [SerializeField] float deathFrontFoldDegrees = 56f;
        [Tooltip("倒毙时后腿往头部方向收的角度")]
        [SerializeField] float deathBackFoldDegrees = 44f;
        [Tooltip("侧倒角度：90 度是标准侧躺，略大于 90 让身体压住腿，腿不会水平支棱出去")]
        [SerializeField] float deathRollDegrees = 96f;
        [Tooltip("一个完整步态周期对应的前进距离（米）")]
        [SerializeField] float strideLength = 0.55f;
        [SerializeField] float legDamping = 9f;

        readonly RaycastHit[] groundHits = new RaycastHit[8];

        float health;
        PreyState state;
        Transform threat;
        Vector3 homePoint;
        Vector3 wanderTarget;
        float stateTimer;
        float bobPhase;
        float currentSpeed;
        float moveSpeed;
        bool initialized;
        bool deathStarted;
        PreySpawner owner;

        Quaternion restFrontLeft;
        Quaternion restFrontRight;
        Quaternion restBackLeft;
        Quaternion restBackRight;
        // 猎物自身横轴在腿骨父级坐标系里的方向，倒毙收腿时绕它前后摆
        Vector3 legFoldAxis = Vector3.right;
        bool legsCached;
        bool hasWalkGait;
        bool hasRunGait;
        // 飞行类模型的控制器参数（仓鸮那套按 Forward / UpDown / IsSoaring 切扇翅与滑翔）
        bool hasFlyForward;
        bool hasFlyUpDown;
        bool hasFlySoaring;
        bool hasEat;
        Vector3 visualRestPosition;
        float footprintDistance;
        float fleeTime;
        float fleeDuration = 5f;
        float gaitPhase;
        float corpseLieHeight = 0.4f;
        Mesh bakedPoseMesh;
        float nextCallTime;
        float flightBaseY;

        public event Action<Prey> Died;
        public event Action<Prey> Despawned;

        public string DisplayName => displayName;
        public int BaseScore => baseScore;
        public bool IsDead => state == PreyState.Dead;
        public PreyState State => state;
        public float Health => health;
        public float MaxHealth => maxHealth;
        public PreySpawner Owner => owner;

        /// <summary>有 AnimatorController 时走真实动画，否则退回程序化步态。</summary>
        public bool HasAnimatorController =>
            animator != null && animator.runtimeAnimatorController != null;

        /// <summary>是否是空中猎物，生成器据此选择生成方式。</summary>
        public bool IsFlying => flyingPrey;

        /// <summary>
        /// 远狙图要让猎物始终待在远处，生成时由生成器覆写这个距离；
        /// 预制体上的值对所有地图通用，不能直接改。
        /// </summary>
        public void SetMinStandoffFromThreat(float value)
        {
            minStandoffFromThreat = Mathf.Max(0f, value);
        }

        /// <summary>飞行类猎物的速度/机动由地图覆写：同一个猫头鹰预制体在不同图里手感不同。</summary>
        public void SetFlightSpeed(float value)
        {
            flightSpeed = Mathf.Max(1f, value);
        }

        /// <summary>横向蛇形机动：amplitude 是侧向速度（米/秒），frequency 是摆动快慢。</summary>
        public void SetFlightWeave(float amplitude, float frequency)
        {
            flightWeaveAmplitude = Mathf.Max(0f, amplitude);
            flightWeaveFrequency = Mathf.Max(0.05f, frequency);
        }

        /// <summary>当前飞行速度，供阶段加速与验证读取。</summary>
        public float FlightSpeed => flightSpeed;

        /// <summary>地面猎物的游走速度由地图覆写：夜猎要慢半拍，白天图保持原速。</summary>
        public void SetWanderSpeed(float value)
        {
            wanderSpeed = Mathf.Max(0.05f, value);
        }

        /// <summary>受惊逃跑持续时长：沼泽图缩短一点，惊群后能较快回来。</summary>
        public void SetFleeDuration(float value)
        {
            fleeDuration = Mathf.Max(0.5f, value);
        }

        void OnEnable()
        {
            PreyAlarm.Gunshot += OnGunshot;
        }

        void OnDisable()
        {
            PreyAlarm.Gunshot -= OnGunshot;
        }

        void OnDestroy()
        {
            if (bakedPoseMesh != null)
            {
                Destroy(bakedPoseMesh);
                bakedPoseMesh = null;
            }
        }

        public void Initialize(Transform threatTransform, Vector3 groundPoint, PreySpawner spawner)
        {
            threat = threatTransform;
            homePoint = groundPoint;
            owner = spawner;
            health = maxHealth;
            state = PreyState.Idle;
            stateTimer = UnityEngine.Random.Range(idleTimeMin, idleTimeMax);
            bobPhase = UnityEngine.Random.Range(0f, 10f);
            currentSpeed = 0f;
            initialized = true;
            visualRestPosition = visualRoot != null ? visualRoot.localPosition : Vector3.zero;
            deathStarted = false;

            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();

            nextCallTime = Time.time + UnityEngine.Random.Range(
                Mathf.Min(callIntervalRange.x, callIntervalRange.y),
                Mathf.Max(callIntervalRange.x, callIntervalRange.y));

            CacheLegRestPose();
            CacheAnimatorParameters();

            if (flyingPrey)
            {
                // 空中生成：保持出生高度，不要被地面吸附
                flightBaseY = transform.position.y;
                currentSpeed = flightSpeed;
                StartFlightAnimation();
            }
            else
            {
                SnapToGround();
                if (migratingPrey)
                {
                    currentSpeed = migrateSpeed * 0.5f;

                    // 同批出生的兽群都从第 0 帧起播会整齐得像克隆人。
                    // 给每个个体一点播放速率抖动，几秒内相位就自然错开
                    if (animator != null)
                        animator.speed = UnityEngine.Random.Range(0.93f, 1.07f);
                }
            }
        }

        /// <summary>
        /// 鸟类起播扇翅。两种模型两套机制：
        /// Owl_Flying 用 legacy Animation（预制体上的 playAutomatically 在嵌套实例里不生效，
        /// 状态权重一直是 0，必须显式 Play）；仓鸮用 Animator，状态机默认停在 Idle/Hover，
        /// 要显式切到 Flap，之后靠 UpDown 在扇翅与滑翔之间自动切换。
        /// </summary>
        void StartFlightAnimation()
        {
            if (HasAnimatorController)
            {
                if (hasFlyForward) animator.SetFloat("Forward", 0f);
                if (hasFlySoaring) animator.SetBool("IsSoaring", false);
                animator.Play("Flap", 0, UnityEngine.Random.value);
                return;
            }

            var flightAnimation = GetComponentInChildren<Animation>(true);
            if (flightAnimation == null || flightAnimation.clip == null)
                return;

            flightAnimation.Play();
            var state = flightAnimation[flightAnimation.clip.name];
            if (state != null)
            {
                state.wrapMode = WrapMode.Loop;
                state.speed = UnityEngine.Random.Range(0.88f, 1.12f);
            }
        }

        /// <summary>
        /// 放在 Update 之后：Animator 在动画阶段写骨骼，这里再把被剪辑搬走的视觉根搬回来。
        /// 否则整只鸟会被剪辑里的根位移拖到几十米外，连带包围盒一起被视锥剔除。
        /// </summary>
        void LateUpdate()
        {
            if (lockVisualToRoot && visualRoot != null)
                visualRoot.localPosition = visualRestPosition;
        }

        void CacheLegRestPose()
        {
            if (legFrontLeft == null && legFrontRight == null &&
                legBackLeft == null && legBackRight == null)
                return;

            restFrontLeft = legFrontLeft != null ? legFrontLeft.localRotation : Quaternion.identity;
            restFrontRight = legFrontRight != null ? legFrontRight.localRotation : Quaternion.identity;
            restBackLeft = legBackLeft != null ? legBackLeft.localRotation : Quaternion.identity;
            restBackRight = legBackRight != null ? legBackRight.localRotation : Quaternion.identity;
            legsCached = true;
            gaitPhase = bobPhase;

            // 不同资产的腿骨局部朝向五花八门（驯鹿是 (0,0,180) 的翻转帧），
            // 直接假设绕 X 摆会在某些模型上把腿甩到体侧，所以按世界横轴反推骨骼本地轴向。
            Transform sampleLeg = legFrontLeft != null ? legFrontLeft
                : legFrontRight != null ? legFrontRight
                : legBackLeft != null ? legBackLeft
                : legBackRight;
            if (sampleLeg != null && sampleLeg.parent != null)
            {
                Quaternion sampleRest = sampleLeg == legFrontLeft ? restFrontLeft
                    : sampleLeg == legFrontRight ? restFrontRight
                    : sampleLeg == legBackLeft ? restBackLeft
                    : restBackRight;
                Vector3 parentLocalRight = sampleLeg.parent.InverseTransformDirection(transform.right);
                if (parentLocalRight.sqrMagnitude > 0.0001f)
                    legFoldAxis = Quaternion.Inverse(sampleRest) * parentLocalRight.normalized;
            }
        }

        void CacheAnimatorParameters()
        {
            hasWalkGait = false;
            hasRunGait = false;
            hasFlyForward = false;
            hasFlyUpDown = false;
            hasFlySoaring = false;
            hasEat = false;

            if (!HasAnimatorController)
                return;

            foreach (var parameter in animator.parameters)
            {
                switch (parameter.name)
                {
                    case "WalkGait": hasWalkGait = true; break;
                    case "RunGait": hasRunGait = true; break;
                    case "Forward": hasFlyForward = true; break;
                    case "UpDown": hasFlyUpDown = true; break;
                    case "IsSoaring": hasFlySoaring = true; break;
                    // 只有鹿的控制器有吃草参数，驯鹿等没有；不缓存会每帧刷警告
                    case "Eat": hasEat = true; break;
                }
            }
        }

        void Update()
        {
            if (!initialized || state == PreyState.Dead)
                return;

            moveSpeed = 0f;
            TickAmbientCall();

            if (flyingPrey)
            {
                TickFlight();
                return;
            }

            if (migratingPrey)
            {
                TickMigrate();
                ApplyLocomotion();
                return;
            }

            switch (state)
            {
                case PreyState.Idle:
                    stateTimer -= Time.deltaTime;
                    currentSpeed = Mathf.MoveTowards(currentSpeed, 0f, 8f * Time.deltaTime);
                    if (stateTimer <= 0f)
                        PickWanderTarget();
                    break;

                case PreyState.Wander:
                    TickWander();
                    break;

                case PreyState.Flee:
                    TickFlee();
                    break;
            }

            ApplyLocomotion();
        }

        /// <summary>
        /// 迁徙：沿出生朝向直行穿过场地。中弹受惊后会加速（成群溃散），
        /// 但不改变航向，走出场地后回收，由生成器补上新的一批。
        /// </summary>
        void TickMigrate()
        {
            float target = state == PreyState.Flee ? fleeSpeed : migrateSpeed;
            currentSpeed = Mathf.MoveTowards(currentSpeed, target, 8f * Time.deltaTime);
            moveSpeed = currentSpeed;

            transform.position += transform.forward * (currentSpeed * Time.deltaTime);
            SnapToGround();

            if (Vector3.Distance(transform.position, homePoint) > migrateDistance)
                Despawn();
        }

        void PickWanderTarget()
        {
            if (HasAnimatorController && hasEat)
                animator.SetBool("Eat", false);

            Vector2 offset = UnityEngine.Random.insideUnitCircle * wanderRadius;
            Vector3 target = homePoint + new Vector3(offset.x, 0f, offset.y);

            // 不允许游走到玩家跟前：近距离仰视会让猎物看起来"漂在天上"
            if (threat != null)
            {
                Vector3 fromThreat = target - threat.position;
                fromThreat.y = 0f;

                if (fromThreat.sqrMagnitude < minStandoffFromThreat * minStandoffFromThreat)
                {
                    if (fromThreat.sqrMagnitude < 0.01f)
                        fromThreat = -threat.forward;

                    target = threat.position + fromThreat.normalized * minStandoffFromThreat;
                }
            }

            wanderTarget = ClampToSpawnCone(target);
            state = PreyState.Wander;
            stateTimer = 0f;
        }

        /// <summary>
        /// 把游走目标压回生成扇形内。扇形外的动物站在机台转速够不到的地方，
        /// 玩家看得见却打不着，体验上等同"打不出的目标"。
        /// </summary>
        Vector3 ClampToSpawnCone(Vector3 target)
        {
            if (owner == null || threat == null)
                return target;

            Vector3 forward = threat.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
                return target;
            forward.Normalize();

            Vector3 offset = target - threat.position;
            offset.y = 0f;
            float distance = offset.magnitude;
            if (distance < 0.01f)
                return target;

            float angle = Vector3.SignedAngle(forward, offset, Vector3.up);
            float limit = Mathf.Max(0f, owner.SpreadHalfAngle - 3f);

            float clampedAngle = Mathf.Clamp(angle, -limit, limit);
            float clampedDistance = Mathf.Clamp(distance, 1f, owner.MaxDistance);

            Vector3 direction = Quaternion.Euler(0f, clampedAngle, 0f) * forward;
            return threat.position + direction * clampedDistance;
        }

        void TickWander()
        {
            // 已经走到太近就立刻换一个远离玩家的目标
            if (threat != null)
            {
                Vector3 fromThreat = transform.position - threat.position;
                fromThreat.y = 0f;

                if (fromThreat.sqrMagnitude < minStandoffFromThreat * minStandoffFromThreat)
                {
                    PickWanderTarget();
                    return;
                }
            }

            Vector3 toTarget = wanderTarget - transform.position;
            toTarget.y = 0f;

            if (toTarget.sqrMagnitude <= arriveDistance * arriveDistance)
            {
                state = PreyState.Idle;
                stateTimer = UnityEngine.Random.Range(idleTimeMin, idleTimeMax);
                currentSpeed = 0f;

                // 站住后有概率低头吃草，避免所有猎物都像罚站
                if (HasAnimatorController && hasEat)
                    animator.SetBool("Eat", UnityEngine.Random.value > 0.6f);

                return;
            }

            MoveTowards(toTarget.normalized, wanderSpeed);
        }

        void TickFlee()
        {
            Vector3 away = transform.position - (threat != null ? threat.position : homePoint);
            away.y = 0f;
            if (away.sqrMagnitude < 0.001f)
                away = transform.forward;

            MoveTowards(away.normalized, fleeSpeed);

            if (threat == null)
                return;

            float distance = Vector3.Distance(transform.position, threat.position);
            if (distance > 90f)
            {
                Despawn();
                return;
            }

            fleeTime += Time.deltaTime;

            // 跑够了就恢复游走，否则一次枪响会把动物永久赶出场（所有地面动物都适用）
            if (fleeTime > fleeDuration && distance > 16f)
            {
                PickWanderTarget();
                return;
            }

            // 雪原的野兔：跑出一段距离后钻进雪堆消失，留一小片踩乱的脚印作提示
            if (!burrowWhenFleeing)
                return;

            if (fleeTime < 3.2f || distance < 14f)
                return;

            var system = FootprintSystem.Active;
            if (system != null)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 offset = UnityEngine.Random.insideUnitSphere * 0.25f;
                    offset.y = 0f;
                    system.Drop(transform.position + offset, transform.forward, 0.28f, 0.75f);
                }
            }

            Despawn();
        }

        /// <summary>
        /// 飞行航路：沿出生朝向直线飞行，高度做缓慢起伏。
        /// 不做转向和地面吸附，飞出场地后回收。
        /// </summary>
        void TickFlight()
        {
            currentSpeed = flightSpeed;

            Vector3 position = transform.position;
            position += transform.forward * (flightSpeed * Time.deltaTime);

            // 横向蛇形：只加一个侧向速度，机头朝向不变，
            // 玩家看到的是"斜着滑过去的鸟"，必须预判提前量而不是死盯当前坐标
            if (flightWeaveAmplitude > 0.001f)
            {
                float lateral = Mathf.Sin(Time.time * flightWeaveFrequency + bobPhase)
                    * flightWeaveAmplitude;
                position += transform.right * (lateral * Time.deltaTime);

                if (visualRoot != null)
                    visualRoot.localRotation = Quaternion.Euler(0f, 0f, -lateral * 3.5f);
            }

            float targetY = flightBaseY +
                Mathf.Sin(Time.time * 0.7f + bobPhase) * flightBobAmplitude;
            position.y = Mathf.Lerp(position.y, targetY, 2f * Time.deltaTime);

            transform.position = position;

            // 仓鸮那套控制器靠 UpDown 在扇翅与滑翔之间切换：
            // |UpDown|>0.1 扇翅、≈0 滑翔。用正弦过零只会闪现零点几秒的滑翔，
            // 所以按 3 秒一个周期硬切：前 60% 扇翅、后 40% 滑翔。
            // Forward / IsSoaring 保持 0，否则状态机会被拉到 Walk / Hover 上卡住
            if (hasFlyUpDown)
            {
                float cycle = Mathf.Repeat(Time.time * 0.32f + bobPhase, 1f);
                animator.SetFloat("UpDown", cycle < 0.6f ? 0.5f : 0f);
            }

            if (HasAnimatorController)
                animator.SetFloat("Speed", Mathf.Max(1f, currentSpeed));

            if (threat != null)
            {
                Vector3 toPrey = transform.position - threat.position;
                Vector3 flatForward = new Vector3(threat.forward.x, 0f, threat.forward.z);
                Vector3 flatToPrey = new Vector3(toPrey.x, 0f, toPrey.z);
                float bearing = Vector3.Angle(flatForward, flatToPrey);

                // 飞出可瞄范围或飞出场地就回收，别让玩家对着打不到的鸟干瞪眼
                if (toPrey.magnitude > flightDespawnDistance || bearing > 80f)
                {
                    Despawn();
                }
            }
        }

        void MoveTowards(Vector3 direction, float speed)
        {
            // 只在水平面内转：直接 3D 插值会让动物在坡地点头、甚至翻倒
            Vector3 flat = new Vector3(direction.x, 0f, direction.z);
            if (flat.sqrMagnitude < 0.0001f)
                flat = transform.forward;
            flat.Normalize();

            float angle = Vector3.Angle(transform.forward, flat);

            // 大角度转弯先减速再转（像真动物那样先迈半步再拐），
            // 边走边急转会看起来像在冰面上横滑。受惊逃跑时例外：不能慢吞吞地转身
            bool fleeing = state == PreyState.Flee;
            // 转弯时保留一点前进速度：腿还在迈，看起来才像"迈步转身"而不是原地摆角度
            float speedScale = angle > 60f
                ? (fleeing ? 0.4f : 0.3f)
                : Mathf.Clamp01(1f - (angle - 20f) / 45f * 0.45f);
            currentSpeed = Mathf.MoveTowards(currentSpeed, speed * speedScale, 10f * Time.deltaTime);

            Quaternion look = Quaternion.LookRotation(flat, Vector3.up);
            // 角度越大转得越快、接近目标时自然收力，避免匀速扫过去像机械臂
            float rate = turnSpeed * Mathf.Clamp01(0.35f + angle / 30f) * (fleeing ? 2f : 1f);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, rate * Time.deltaTime);

            // 身体随转向侧倾一点，四足动物拐弯时躯干会有个"甩尾"
            if (visualRoot != null)
            {
                float deltaYaw = Vector3.SignedAngle(transform.forward, flat, Vector3.up);
                float lean = Mathf.Clamp(-deltaYaw * 0.16f, -9f, 9f);
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, lean);
            }

            // 沿自身朝向前进：直接沿目标方向平移，会让刚转身的动物侧向滑行
            float alignment = Mathf.Clamp01(Vector3.Dot(transform.forward, flat));
            moveSpeed = currentSpeed * alignment;
            transform.position += transform.forward * (moveSpeed * Time.deltaTime);
            SnapToGround();
            DropFootprints(moveSpeed);
        }

        /// <summary>
        /// 雪地留痕：按累计位移落脚印，而不是按时间——走停都自然。
        /// 场景里没有 FootprintSystem 时（森林/迁徙）什么也不做。
        /// </summary>
        void DropFootprints(float speed)
        {
            var system = FootprintSystem.Active;
            if (system == null || speed < 0.25f)
                return;

            footprintDistance += speed * Time.deltaTime;
            if (footprintDistance < footprintStride)
                return;

            footprintDistance = 0f;
            float size = Mathf.Clamp(transform.lossyScale.x * 0.45f, 0.18f, 0.6f);
            system.Drop(transform.position, transform.forward, size, 0.55f);
        }

        void ApplyLocomotion()
        {
            if (HasAnimatorController)
            {
                animator.SetFloat("Speed", currentSpeed);
                SetGaitParameter("WalkGait", hasWalkGait, walkClipSpeed);
                SetGaitParameter("RunGait", hasRunGait, runClipSpeed);
                return;
            }

            DriveLegs();
            DriveBodyBob();
        }

        /// <summary>
        /// 动画播放速率按「实际地速 / 剪辑原生地速」缩放，脚才不会在跑动时打滑。
        /// 剪辑没有对应参数时静默跳过，兼容将来接入的其它模型。
        /// </summary>
        void SetGaitParameter(string parameter, bool exists, float clipSpeed)
        {
            if (!exists)
                return;

            float gait = moveSpeed / Mathf.Max(0.1f, clipSpeed);
            animator.SetFloat(parameter, Mathf.Clamp(gait, 0.3f, 3f));
        }

        /// <summary>
        /// 四足对角步态：左前腿与右后腿同相，右前腿与左后腿反相。
        /// 步频由实际前进速度除以步幅推导，避免"脚不动却平移"的滑步感。
        /// </summary>
        void DriveLegs()
        {
            if (!legsCached)
                return;

            if (moveSpeed < 0.05f)
            {
                float damp = 1f - Mathf.Exp(-legDamping * Time.deltaTime);
                RelaxLeg(legFrontLeft, restFrontLeft, damp);
                RelaxLeg(legFrontRight, restFrontRight, damp);
                RelaxLeg(legBackLeft, restBackLeft, damp);
                RelaxLeg(legBackRight, restBackRight, damp);
                return;
            }

            gaitPhase += moveSpeed / Mathf.Max(0.05f, strideLength) * Time.deltaTime;

            float speedRatio = Mathf.Clamp01(moveSpeed / Mathf.Max(0.1f, fleeSpeed));
            float amplitude = legSwingDegrees * Mathf.Lerp(0.45f, 1f, speedRatio);
            float swing = Mathf.Sin(gaitPhase * Mathf.PI * 2f) * amplitude;

            ApplyLeg(legFrontLeft, restFrontLeft, swing);
            ApplyLeg(legBackRight, restBackRight, swing);
            ApplyLeg(legFrontRight, restFrontRight, -swing);
            ApplyLeg(legBackLeft, restBackLeft, -swing);
        }

        void ApplyLeg(Transform leg, Quaternion rest, float degrees)
        {
            if (leg == null)
                return;

            leg.localRotation = legSwingAroundZ
                ? rest * Quaternion.Euler(0f, 0f, degrees)
                : rest * Quaternion.Euler(degrees, 0f, 0f);
        }

        void RelaxLeg(Transform leg, Quaternion rest, float t)
        {
            if (leg == null)
                return;

            leg.localRotation = Quaternion.Slerp(leg.localRotation, rest, t);
        }

        void DriveBodyBob()
        {
            Transform root = visualRoot != null ? visualRoot : transform;
            if (root == transform)
                return;

            float speedRatio = Mathf.Clamp01(moveSpeed / Mathf.Max(0.1f, fleeSpeed));
            float phase = gaitPhase * Mathf.PI * 4f;
            Vector3 local = root.localPosition;
            local.y = Mathf.Abs(Mathf.Sin(phase)) * 0.05f * speedRatio;
            root.localPosition = local;
        }

        void SnapToGround()
        {
            Vector3 origin = transform.position + Vector3.up * groundProbeHeight;
            int count = Physics.RaycastNonAlloc(
                origin, Vector3.down, groundHits,
                groundProbeHeight * 2f, groundMask, QueryTriggerInteraction.Ignore);

            float bestHeight = float.NegativeInfinity;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                Collider collider = groundHits[i].collider;
                if (collider == null || collider.transform.IsChildOf(transform))
                    continue;

                if (groundHits[i].point.y > bestHeight)
                {
                    bestHeight = groundHits[i].point.y;
                    found = true;
                }
            }

            if (!found)
                return;

            Vector3 position = transform.position;
            position.y = bestHeight;
            transform.position = position;
        }

        public PreyHitResult ApplyHit(float damage, HitZoneType zone, Vector3 point, Vector3 direction)
        {
            if (state == PreyState.Dead)
                return new PreyHitResult { Killed = true, RemainingHealth = 0f };

            health -= Mathf.Max(0f, damage);

            if (health <= 0f)
            {
                Die(direction);
                return new PreyHitResult { Killed = true, RemainingHealth = 0f };
            }

            PlayRandom(hitClips, 1.08f);
            Startle();
            return new PreyHitResult { Killed = false, RemainingHealth = health };
        }

        /// <summary>待机时按随机间隔发出叫声，避免场地死气沉沉。</summary>
        void TickAmbientCall()
        {
            if (callClips == null || callClips.Length == 0)
                return;

            if (Time.time < nextCallTime)
                return;

            nextCallTime = Time.time + UnityEngine.Random.Range(
                Mathf.Min(callIntervalRange.x, callIntervalRange.y),
                Mathf.Max(callIntervalRange.x, callIntervalRange.y));

            if (UnityEngine.Random.value < 0.65f)
                PlayRandom(callClips);
        }

        void PlayRandom(AudioClip[] clips, float pitchScale = 1f)
        {
            if (audioSource == null || clips == null || clips.Length == 0)
                return;

            var clip = clips[UnityEngine.Random.Range(0, clips.Length)];
            if (clip == null)
                return;

            // 同一段素材靠音高 + 微抖动区分物种，避免整张图只有一种叫声
            audioSource.pitch = vocalPitch * pitchScale * UnityEngine.Random.Range(0.94f, 1.06f);
            audioSource.PlayOneShot(clip);
        }

        void Startle()
        {
            if (state == PreyState.Dead)
                return;

            // 已经跑起来的不用再叫，避免连续开枪时一直叫
            if (state != PreyState.Flee)
                PlayRandom(callClips, 1.12f);

            state = PreyState.Flee;
            fleeTime = 0f;
            fleeDuration = UnityEngine.Random.Range(3.5f, 6f);
        }

        void Die(Vector3 direction)
        {
            if (deathStarted)
                return;

            deathStarted = true;
            state = PreyState.Dead;
            currentSpeed = 0f;

            // 侧躺后本体中心离地高度约等于身体半宽，直接按碰撞盒宽度估算，
            // 比逐帧读 SkinnedMeshRenderer.bounds 稳定（骨骼形变时包围盒不可靠）
            var bodyBox = GetComponent<BoxCollider>();
            corpseLieHeight = bodyBox != null
                ? Mathf.Max(0.12f, bodyBox.size.x * 0.5f * Mathf.Abs(transform.lossyScale.x) * 0.9f)
                : 0.4f;

            foreach (Collider collider in GetComponentsInChildren<Collider>())
                collider.enabled = false;

            Died?.Invoke(this);
            PlayRandom(deathClips, 0.88f);

            // 飞行猎物：失去动力带重力坠落
            if (flyingPrey)
            {
                StartCoroutine(FlightDeathRoutine());
                return;
            }

            // 有动画控制器就播真实死亡动画；没有才退回程序化侧倒
            if (HasAnimatorController && !useProceduralDeath)
            {
                // 演示型控制器没有 Die 触发参数，只能按状态名直接播
                if (!string.IsNullOrEmpty(deathStateName))
                    animator.Play(deathStateName, 0, 0f);
                else
                    animator.SetTrigger("Die");
                StartCoroutine(AnimatedDeathRoutine());
            }
            else
            {
                // 冻结当前姿势，由程序化侧倒接管：比剪辑把动物翻成仰面自然得多。
                // 只把 speed 设 0 不够——Animator 仍会每帧把剪辑姿势写回骨骼，
                // 手动收的腿下一帧就被抹平，必须整个禁用。
                if (animator != null)
                {
                    animator.speed = 0f;
                    animator.enabled = false;
                }
                StartCoroutine(DeathRoutine(direction));
            }
        }

        /// <summary>空中中弹：保留少量前冲速度，受重力下落并翻滚，落地后停留。</summary>
        IEnumerator FlightDeathRoutine()
        {
            float groundY = SampleGroundHeightForFall();
            Vector3 velocity = transform.forward * (flightSpeed * 0.22f);
            Quaternion startRotation = transform.rotation;
            Quaternion tumbleRotation = startRotation * Quaternion.Euler(75f, 0f, 25f);

            float elapsed = 0f;
            while (transform.position.y > groundY + 0.2f && elapsed < 8f)
            {
                elapsed += Time.deltaTime;
                velocity.y -= fallGravity * Time.deltaTime;
                transform.position += velocity * Time.deltaTime;

                transform.rotation = Quaternion.Slerp(
                    startRotation, tumbleRotation, Mathf.Clamp01(elapsed / 1.2f));

                yield return null;
            }

            Vector3 landed = transform.position;
            landed.y = groundY + 0.15f;
            transform.position = landed;
            transform.rotation = tumbleRotation;

            yield return new WaitForSeconds(corpseLinger);
            Despawn();
        }

        IEnumerator AnimatedDeathRoutine()
        {
            // 等死亡动画播完（约 1.3 秒）再开始计算尸体停留
            yield return new WaitForSeconds(1.5f);
            yield return new WaitForSeconds(corpseLinger);
            Despawn();
        }

        /// <summary>
        /// 死亡表现：受击后仰 → 绕侧向轴翻倒（不是原地扭转）→ 每帧把身体最低点贴回地面 → 尸体静止。
        /// 倒地轴取子弹方向的垂直轴，从哪一侧打中就从哪一侧倒。
        /// </summary>
        IEnumerator DeathRoutine(Vector3 direction)
        {
            Vector3 hitFlat = new Vector3(direction.x, 0f, direction.z);
            if (hitFlat.sqrMagnitude < 0.001f)
                hitFlat = -transform.forward;
            hitFlat.Normalize();

            float groundY = SampleGroundHeight();

            // 侧倒轴取动物自身的前后轴：绕它滚转才是"侧躺"，绕世界水平轴会翻成竖立
            Vector3 animalForward = transform.forward;
            animalForward.y = 0f;
            if (animalForward.sqrMagnitude < 0.001f)
                animalForward = Vector3.forward;
            animalForward.Normalize();

            Vector3 animalRight = Vector3.Cross(Vector3.up, animalForward);
            // 取反：让猎物倒向靠近射手的一侧，四条腿留在可见面。
            // 顺着子弹方向倒（背离玩家）物理上更"对"，但玩家只能看到一颗圆滚滚的身体，
            // 分不清是死的还是趴着；朝玩家倒一眼就能读出"倒毙"。
            float sideSign = -Mathf.Sign(Vector3.Dot(hitFlat, animalRight));
            if (Mathf.Approximately(sideSign, 0f))
                sideSign = 1f;

            // 第一段：中弹瞬间的后仰，短促轻微
            Quaternion standRot = transform.rotation;
            Quaternion recoilRot = standRot * Quaternion.Euler(-7f, 0f, 0f);

            float t = 0f;
            const float recoilDuration = 0.16f;
            while (t < recoilDuration)
            {
                t += Time.deltaTime;
                transform.rotation = Quaternion.Slerp(standRot, recoilRot, t / recoilDuration);
                yield return null;
            }

            // 第二段：向中弹一侧侧倒，越倒越快，同时腿软下去
            Quaternion fallenRot = Quaternion.AngleAxis(deathRollDegrees * sideSign, animalForward) * standRot;
            Quaternion fallStart = transform.rotation;

            t = 0f;
            float fallDuration = Mathf.Max(0.2f, deathFallDuration);
            while (t < fallDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / fallDuration);
                float ease = k * k;

                transform.rotation = Quaternion.Slerp(fallStart, fallenRot, ease);
                BendLegsForDeath(ease);
                yield return null;
            }

            transform.rotation = fallenRot;
            BendLegsForDeath(1f);

            // 按碰撞盒半宽先放个大概位置，再用真实网格最低点校正
            Vector3 landed = transform.position;
            landed.y = groundY + corpseLieHeight;
            transform.position = landed;
            SettleCorpseOnGround();

            yield return new WaitForSeconds(corpseLinger);
            Despawn();
        }

        /// <summary>
        /// 收腿之后身体的实际最低点比碰撞盒半宽更靠下，按估算摆放会陷进地面。
        /// 这里烘焙一次蒙皮网格取真实最低点，把整只尸体抬到刚好贴地。
        /// </summary>
        void SettleCorpseOnGround()
        {
            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(false);
            if (renderers.Length == 0)
                return;

            if (bakedPoseMesh == null)
                bakedPoseMesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };

            float lowest = float.MaxValue;
            foreach (var renderer in renderers)
            {
                if (renderer.sharedMesh == null)
                    continue;

                renderer.BakeMesh(bakedPoseMesh, true);
                foreach (Vector3 vertex in bakedPoseMesh.vertices)
                {
                    float worldY = renderer.transform.TransformPoint(vertex).y;
                    if (worldY < lowest)
                        lowest = worldY;
                }
            }

            if (lowest == float.MaxValue)
                return;

            // SampleGroundHeight 取的是脚下地形，尸体直接压上去会穿插 1~2cm
            float target = SampleGroundHeight() + 0.01f;
            if (Mathf.Abs(target - lowest) > 0.005f)
                transform.position += Vector3.up * (target - lowest);
        }

        /// <summary>
        /// 空中死亡专用：从当前位置一路向下找地形。找不到按 0 处理——
        /// 旧实现找不到地面时返回自身高度，飞禽会在半空"瞬间落地"然后消失。
        /// </summary>
        float SampleGroundHeightForFall()
        {
            Vector3 origin = transform.position + Vector3.up * 2f;
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 400f, groundMask, QueryTriggerInteraction.Ignore)
                && !hit.collider.transform.IsChildOf(transform))
            {
                return hit.point.y;
            }

            return 0f;
        }

        float SampleGroundHeight()
        {
            Vector3 origin = transform.position + Vector3.up * groundProbeHeight;
            int count = Physics.RaycastNonAlloc(origin, Vector3.down, groundHits,
                groundProbeHeight * 2f, groundMask, QueryTriggerInteraction.Ignore);

            float lowest = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                Collider collider = groundHits[i].collider;
                if (collider == null || collider.transform.IsChildOf(transform))
                    continue;

                if (groundHits[i].point.y < lowest)
                    lowest = groundHits[i].point.y;
            }

            return lowest == float.MaxValue ? transform.position.y : lowest;
        }

        /// <summary>
        /// 倒毙收腿：模型只有一段腿骨（没有膝关节），靠绕自身横轴大幅前后收拢，
        /// 前腿往后、后腿往前，四条腿贴住地面而不是像四根棍子往体侧支棱。
        /// </summary>
        void BendLegsForDeath(float k)
        {
            if (!legsCached)
                return;

            float front = Mathf.Lerp(0f, -deathFrontFoldDegrees, k);
            float back = Mathf.Lerp(0f, deathBackFoldDegrees, k);
            ApplyDeathFold(legFrontLeft, restFrontLeft, front);
            ApplyDeathFold(legFrontRight, restFrontRight, front);
            ApplyDeathFold(legBackLeft, restBackLeft, back);
            ApplyDeathFold(legBackRight, restBackRight, back);
        }

        void ApplyDeathFold(Transform leg, Quaternion rest, float degrees)
        {
            if (leg == null)
                return;

            leg.localRotation = rest * Quaternion.AngleAxis(degrees, legFoldAxis);
        }

        public void Despawn()
        {
            if (!gameObject.activeInHierarchy)
                return;

            Despawned?.Invoke(this);
            Destroy(gameObject);
        }

        void OnGunshot(Vector3 position, float radius)
        {
            if (!initialized || state == PreyState.Dead)
                return;

            float distance = Vector3.Distance(transform.position, position);
            if (distance > radius)
                return;

            // 近处一定受惊（玩家必须看到反应），远处才按概率
            float sure = radius * 0.7f;
            if (distance <= sure)
            {
                Startle();
                return;
            }

            float chance = Mathf.Clamp01(1f - (distance - sure) / Mathf.Max(1f, radius - sure)) * 0.6f;
            if (UnityEngine.Random.value < chance)
                Startle();
        }
    }
}
