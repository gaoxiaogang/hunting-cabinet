using System;
using System.Collections.Generic;
using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>
    /// 在玩家正前方的扇形区域内按权重生成猎物，控制同时在场上限，
    /// 猎物死亡或逃跑后延迟补充。
    /// </summary>
    public class PreySpawner : MonoBehaviour
    {
        [Serializable]
        public class PreyEntry
        {
            public GameObject prefab;
            [Min(0f)] public float weight = 1f;
        }

        [Header("生成配置")]
        [SerializeField] PreyEntry[] entries;
        [Tooltip("玩家/机台位置，扇形以此为中心")]
        [SerializeField] Transform spawnOrigin;
        [SerializeField] float minDistance = 15f;
        [SerializeField] float maxDistance = 38f;
        [Tooltip("以正前方为中心的左右展开角度")]
        [SerializeField] float spreadHalfAngle = 65f;
        [SerializeField] int maxAlive = 5;
        [SerializeField] float respawnDelay = 2f;
        [SerializeField] LayerMask groundMask = ~0;
        [SerializeField] float groundProbeHeight = 30f;
        [SerializeField] bool spawnOnStart = true;

        [Header("出生可见性")]
        [Tooltip("用来判断出生点是否在玩家视野内，留空则取 Camera.main")]
        [SerializeField] Camera viewCamera;
        [Tooltip("未开镜时的参考视场角；判定取当前视场角与它的较大值，避免开镜瞬间放宽")]
        [SerializeField] float viewFovReference = 42f;
        [Tooltip("越过视野边界多少度才算安全，防止贴着屏幕边缘冒出来")]
        [SerializeField] float viewMarginDegrees = 8f;
        [Tooltip("超过这个距离后允许在视野内出生（远狙图的扇形完全在视野里），0 = 永远不允许")]
        [SerializeField] float allowInViewBeyond = 0f;
        [Tooltip("覆写猎物与玩家的最小距离（远狙图保持远距离），0 = 用预制体自带值")]
        [SerializeField] float minStandoffOverride = 0f;
        [Tooltip("覆写地面猎物的游走速度，0 = 用预制体自带值")]
        [SerializeField] float wanderSpeedOverride = 0f;
        [Tooltip("覆写受惊逃跑时长，0 = 用预制体自带值")]
        [SerializeField] float fleeDurationOverride = 0f;

        [Header("飞行调参（鹰击长空）")]
        [Tooltip("飞行航路的半径范围")]
        [SerializeField] float flyingRadiusMin = 42f;
        [SerializeField] float flyingRadiusMax = 58f;
        [Tooltip("飞行高度范围（相对机台）")]
        [SerializeField] float flyingHeightMin = 7f;
        [SerializeField] float flyingHeightMax = 12f;
        [Tooltip("覆写飞行速度，0 = 用预制体自带值")]
        [SerializeField] float flyingSpeedOverride;
        [Tooltip("横向蛇形机动的侧向速度（米/秒），0 = 直线飞行")]
        [SerializeField] float flyingWeaveAmplitude;
        [SerializeField] float flyingWeaveFrequency = 0.9f;

        [Header("迁徙兽群")]
        [Tooltip("开启后不走扇形随机生成，改为从场地一侧成排涌入、横穿视野")]
        [SerializeField] bool herdMode;
        [Tooltip("相对机台位置，兽群出生线的横向偏移（负值=画面左侧）")]
        [SerializeField] float herdSpawnX = -48f;
        [SerializeField] float herdDepthMin = 15f;
        [SerializeField] float herdDepthMax = 110f;
        [SerializeField] float herdSpreadX = 9f;
        [Tooltip("开局前几只从更近的出生线进场，避免一上来空场等十几秒")]
        [SerializeField] int herdWarmupCount = 4;
        [SerializeField] float herdWarmupInset = 30f;

        readonly List<Prey> alive = new List<Prey>();
        int herdSpawned;
        bool running;
        float nextSpawnTime;

        public int AliveCount => alive.Count;
        public Transform SpawnOrigin => spawnOrigin != null ? spawnOrigin : transform;
        public float SpreadHalfAngle => spreadHalfAngle;
        public float MaxDistance => maxDistance;

        void Start()
        {
            if (spawnOnStart)
            {
                running = true;
                Fill();
            }
        }

        void Update()
        {
            if (!running)
                return;

            if (alive.Count < maxAlive && Time.time >= nextSpawnTime)
                SpawnOne();
        }

        public void ResetAndFill()
        {
            ClearAll();
            running = true;
            nextSpawnTime = 0f;
            herdSpawned = 0;
            Fill();
        }

        /// <summary>
        /// 阶段切换时只补满名额，不清理场上已有的猎物。
        /// 整场动物凭空消失再刷一批，玩家看起来像"世界重置"，很出戏。
        /// </summary>
        public void TopUp()
        {
            if (!running)
                return;

            foreach (Prey prey in alive)
                if (prey != null && prey.IsFlying)
                    return; // 空中目标不参与补齐，避免同屏同时出现多只鸟

            Fill();
        }

        public void SetRunning(bool value)
        {
            running = value;
        }

        public void ClearAll()
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                Prey prey = alive[i];
                if (prey == null)
                    continue;

                prey.Died -= HandlePreyRemoved;
                prey.Despawned -= HandlePreyRemoved;
                Destroy(prey.gameObject);
            }

            alive.Clear();
        }

        void Fill()
        {
            for (int i = 0; i < maxAlive; i++)
                SpawnOne();
        }

        void SpawnOne()
        {
            if (alive.Count >= maxAlive)
                return;

            GameObject prefab = PickPrefab();
            if (prefab == null)
                return;

            var template = prefab.GetComponent<Prey>();
            if (template != null && template.IsFlying)
            {
                SpawnFlying(prefab);
                return;
            }

            if (herdMode)
            {
                SpawnHerd(prefab);
                return;
            }

            SpawnGround(prefab);
        }

        /// <summary>
        /// 迁徙兽群：入口固定在场地一侧的一条带上，整群朝向机台右侧横穿。
        /// 用较小的间距，才能堆出"兽群"的密度。
        /// </summary>
        void SpawnHerd(GameObject prefab)
        {
            Transform origin = SpawnOrigin;
            Camera cam = ResolveViewCamera();

            // 开局的前几只把出生线往场地里拉近，玩家一抬头就能看到兽群
            float spawnX = herdSpawnX;
            if (herdSpawned < herdWarmupCount)
                spawnX += herdWarmupInset * (1f - herdSpawned / (float)Mathf.Max(1, herdWarmupCount));

            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector3 guess = origin.position + new Vector3(
                    spawnX + UnityEngine.Random.Range(-herdSpreadX, herdSpreadX),
                    0f,
                    UnityEngine.Random.Range(herdDepthMin, herdDepthMax));

                Vector3 point = guess;
                Vector3 probe = guess + Vector3.up * groundProbeHeight;
                if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit,
                        groundProbeHeight * 2f, groundMask, QueryTriggerInteraction.Ignore))
                {
                    point = hit.point;
                }

                if (!IsFarEnoughFromOthers(point))
                    continue;

                if (!IsSpawnPointAcceptable(cam, point, origin.position))
                    continue;

                Vector3 heading = origin.right;
                heading.y = 0f;
                if (heading.sqrMagnitude < 0.001f)
                    heading = Vector3.right;
                heading.Normalize();

                GameObject instance = Instantiate(prefab, point,
                    Quaternion.LookRotation(heading, Vector3.up), transform);

                Prey prey = instance.GetComponent<Prey>();
                if (prey == null)
                {
                    Destroy(instance);
                    return;
                }

                prey.Initialize(origin, point, this);
                ApplyPreyOverrides(prey);
                prey.Died += HandlePreyRemoved;
                prey.Despawned += HandlePreyRemoved;
                alive.Add(prey);
                herdSpawned++;
                nextSpawnTime = 0f;
                return;
            }

            nextSpawnTime = Time.time + 0.2f;
        }

        /// <summary>
        /// 空中猎物：从场地远端生成，沿朝向飞过玩家所在区域。
        /// 高度在 Prey.flightBaseY 之上做起伏，不需要贴地。
        /// </summary>
        void SpawnFlying(GameObject prefab)
        {
            Transform origin = SpawnOrigin;
            Camera cam = ResolveViewCamera();

            // 用「方位角 + 半径」定义一段横穿的弦：起点和终点都限制在 ±70° 内，
            // 这样鸟全程都落在机台枪的转向范围里。
            // 早期版本把起点放在侧翼 80~110m 外，绝对方位会超过 ±85°，鸟飞到那边就打不着了。
            Vector3 start = Vector3.zero;
            Vector3 aimPoint = Vector3.zero;

            bool found = false;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                float bearingA = UnityEngine.Random.Range(-70f, 70f);
                float span = UnityEngine.Random.Range(35f, 70f) * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
                float bearingB = Mathf.Clamp(bearingA + span, -70f, 70f);

                // 横穿幅度太小就成了原地飞来飞去
                if (Mathf.Abs(bearingB - bearingA) < 25f)
                    continue;

                float radius = UnityEngine.Random.Range(
                    Mathf.Min(flyingRadiusMin, flyingRadiusMax),
                    Mathf.Max(flyingRadiusMin, flyingRadiusMax));
                float height = origin.position.y + UnityEngine.Random.Range(
                    Mathf.Min(flyingHeightMin, flyingHeightMax),
                    Mathf.Max(flyingHeightMin, flyingHeightMax));

                Vector3 dirA = Quaternion.Euler(0f, bearingA, 0f) * origin.forward;
                Vector3 dirB = Quaternion.Euler(0f, bearingB, 0f) * origin.forward;

                start = origin.position + dirA * radius;
                aimPoint = origin.position + dirB * radius;
                start.y = height;
                aimPoint.y = height;

                // 起点仍要避开玩家当前视野，别在眼前凭空出现
                if (IsOutsideView(cam, start))
                {
                    found = true;
                    break;
                }
            }

            if (!found)
                return;

            Vector3 heading = aimPoint - start;
            if (heading.sqrMagnitude < 0.001f)
                heading = Vector3.forward;

            GameObject instance = Instantiate(
                prefab, start,
                Quaternion.LookRotation(heading.normalized, Vector3.up), transform);

            Prey prey = instance.GetComponent<Prey>();
            if (prey == null)
            {
                Destroy(instance);
                return;
            }

            prey.Initialize(origin, start, this);
            ApplyPreyOverrides(prey);
            prey.Died += HandlePreyRemoved;
            prey.Despawned += HandlePreyRemoved;
            alive.Add(prey);
            nextSpawnTime = 0f;
        }

        /// <summary>从机位到大体位置的连线是否被树石挡住（忽略地形层）。</summary>
        bool IsBlockedFromPlayer(Transform origin, Vector3 point)
        {
            Vector3 from = origin.position + Vector3.up * 1.6f;
            Vector3 to = point + Vector3.up * 0.6f;
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 1f)
                return false;

            int obstacleMask = ~(1 << LayerMask.NameToLayer("Ground"));
            return Physics.Raycast(from, delta / distance, distance, obstacleMask, QueryTriggerInteraction.Ignore);
        }

        void SpawnGround(GameObject prefab)
        {
            Transform origin = SpawnOrigin;

            // 视野外 + 彼此间距双重筛选，命中率低时多一些重试次数
            for (int attempt = 0; attempt < 10; attempt++)
            {
                float distance = UnityEngine.Random.Range(minDistance, maxDistance);
                float angle = UnityEngine.Random.Range(-spreadHalfAngle, spreadHalfAngle);
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * origin.forward;
                Vector3 guess = origin.position + direction * distance;

                Vector3 point = guess;
                Vector3 probe = guess + Vector3.up * groundProbeHeight;
                if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit,
                        groundProbeHeight * 2f, groundMask, QueryTriggerInteraction.Ignore))
                {
                    point = hit.point;
                }

                if (!IsFarEnoughFromOthers(point))
                    continue;

                if (!IsSpawnPointAcceptable(ResolveViewCamera(), point, origin.position))
                    continue;

                // 别把动物刷在树后：玩家转过去只看到树，名额却被占着
                if (IsBlockedFromPlayer(origin, point))
                    continue;

                Vector3 faceDirection = point - origin.position;
                faceDirection.y = 0f;
                if (faceDirection.sqrMagnitude < 0.001f)
                    faceDirection = Vector3.forward;

                GameObject instance = Instantiate(
                    prefab, point, Quaternion.LookRotation(faceDirection.normalized, Vector3.up), transform);

                Prey prey = instance.GetComponent<Prey>();
                if (prey == null)
                {
                    Destroy(instance);
                    return;
                }

                prey.Initialize(origin, point, this);
                ApplyPreyOverrides(prey);
                prey.Died += HandlePreyRemoved;
                prey.Despawned += HandlePreyRemoved;
                alive.Add(prey);
                herdSpawned++;
                nextSpawnTime = 0f;
                return;
            }

            nextSpawnTime = Time.time + 0.5f;
        }

        /// <summary>
        /// 出生后按地图覆写个体参数。改预制体会波及所有地图，所以只能在这里逐个实例设置。
        /// </summary>
        void ApplyPreyOverrides(Prey prey)
        {
            if (prey == null)
                return;

            if (minStandoffOverride > 0f)
                prey.SetMinStandoffFromThreat(minStandoffOverride);

            if (!prey.IsFlying)
            {
                if (wanderSpeedOverride > 0f)
                    prey.SetWanderSpeed(wanderSpeedOverride);

                if (fleeDurationOverride > 0f)
                    prey.SetFleeDuration(fleeDurationOverride);
                return;
            }

            if (flyingSpeedOverride > 0f)
                prey.SetFlightSpeed(flyingSpeedOverride);

            if (flyingWeaveAmplitude > 0f)
                prey.SetFlightWeave(flyingWeaveAmplitude, flyingWeaveFrequency);
        }

        /// <summary>阶段推进时整体提速：新刷出的鸟与空中的鸟一起变快。</summary>
        public void SetFlyingSpeed(float speed)
        {
            if (speed <= 0f)
                return;

            flyingSpeedOverride = speed;
            foreach (Prey prey in alive)
            {
                if (prey != null && prey.IsFlying)
                    prey.SetFlightSpeed(speed);
            }
        }

        /// <summary>阶段推进时加大蛇形幅度，后期更难预判。</summary>
        public void SetFlyingWeave(float amplitude)
        {
            flyingWeaveAmplitude = Mathf.Max(0f, amplitude);
            foreach (Prey prey in alive)
            {
                if (prey != null && prey.IsFlying)
                    prey.SetFlightWeave(flyingWeaveAmplitude, flyingWeaveFrequency);
            }
        }

        bool IsFarEnoughFromOthers(Vector3 point)
        {
            // 兽群本来就该挤在一起，森林图才需要拉开距离避免重叠
            float minSeparation = herdMode ? 4.5f : 10f;
            float squared = minSeparation * minSeparation;

            for (int i = 0; i < alive.Count; i++)
            {
                Prey prey = alive[i];
                if (prey == null)
                    continue;

                if ((prey.transform.position - point).sqrMagnitude < squared)
                    return false;
            }

            return true;
        }

        Camera ResolveViewCamera()
        {
            if (viewCamera != null)
                return viewCamera;

            viewCamera = Camera.main;
            return viewCamera;
        }

        /// <summary>
        /// 远狙图的生成扇形完全落在视野里：只要出生点足够远，出现在画面里也不突兀，
        /// 否则生成器会一直判定"在视野内"而永远刷不出猎物。
        /// </summary>
        bool IsSpawnPointAcceptable(Camera cam, Vector3 point, Vector3 origin)
        {
            if (IsOutsideView(cam, point))
                return true;

            if (allowInViewBeyond <= 0f)
                return false;

            Vector3 delta = point - origin;
            delta.y = 0f;
            return delta.magnitude > allowInViewBeyond;
        }

        /// <summary>
        /// 出生点是否在玩家视野之外。只看水平方向：猎物贴地出现，
        /// 竖直方向的差异不足以让它"藏"起来。
        /// </summary>
        bool IsOutsideView(Camera cam, Vector3 point)
        {
            if (cam == null)
                return true;

            Vector3 toPoint = point - cam.transform.position;
            toPoint.y = 0f;

            Vector3 forward = cam.transform.forward;
            forward.y = 0f;

            if (toPoint.sqrMagnitude < 0.0001f || forward.sqrMagnitude < 0.0001f)
                return false;

            // 用未开镜时的视场角做基准：开镜后视野极窄，
            // 若按当前视场角判定，猎物会成批落在"退出瞄准镜后就在眼前"的位置
            float verticalFov = Mathf.Max(cam.fieldOfView, viewFovReference);
            float halfHorizontal = Mathf.Atan(
                Mathf.Tan(verticalFov * Mathf.Deg2Rad * 0.5f) * cam.aspect) * Mathf.Rad2Deg;

            return Vector3.Angle(forward, toPoint) > halfHorizontal + viewMarginDegrees;
        }

        GameObject PickPrefab()
        {
            if (entries == null || entries.Length == 0)
                return null;

            float total = 0f;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] != null && entries[i].prefab != null)
                    total += Mathf.Max(0f, entries[i].weight);
            }

            if (total <= 0f)
                return null;

            float roll = UnityEngine.Random.value * total;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i] == null || entries[i].prefab == null)
                    continue;

                roll -= Mathf.Max(0f, entries[i].weight);
                if (roll <= 0f)
                    return entries[i].prefab;
            }

            return entries[entries.Length - 1].prefab;
        }

        void HandlePreyRemoved(Prey prey)
        {
            if (prey != null)
            {
                prey.Died -= HandlePreyRemoved;
                prey.Despawned -= HandlePreyRemoved;
                alive.Remove(prey);
            }

            nextSpawnTime = Time.time + respawnDelay;
        }
    }
}
