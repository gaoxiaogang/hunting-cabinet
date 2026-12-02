using Shoot.Game;
using Shoot.UI;
using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>
    /// 峡谷图独有的横风：按阶段给出风偏强度（每 100 米横移多少米），
    /// 并在镜头里画一个"弹着点"标记——把目标压在标记上再开火即可命中。
    /// 风偏随距离线性增长，所以标记会跟着准星下的目标距离前后移动，
    /// 玩家必须自己判断距离，而不是记住一个固定偏移。
    /// 没有挂这个组件的场景完全不受影响。
    /// </summary>
    public class WindSystem : MonoBehaviour
    {
        [Header("装配")]
        [SerializeField] GunTurretController gun;
        [SerializeField] HudController hud;
        [SerializeField] GameManager manager;

        [Header("风")]
        [Tooltip("各阶段的横风强度：每 100 米横向漂移的米数，下标对应阶段")]
        [SerializeField] float[] driftPer100mByStage = { 3.2f, 4.4f, 5.6f };
        [Tooltip("每回合随机一次风向（弹着点偏左/偏右），重复游玩需要重新读风")]
        [SerializeField] bool randomizeDirection = true;
        [Tooltip("准星没有打中任何东西时，按这个距离估算风偏")]
        [SerializeField] float defaultAimDistance = 150f;

        [Header("表现")]
        [Tooltip("横穿峡谷的尘埃，用速度表现风向")]
        [SerializeField] ParticleSystem dust;
        [SerializeField] float dustBaseSpeed = 7f;
        [SerializeField] float dustSpeedPerStage = 2.5f;

        int stage;
        // +1 = 弹着点偏右，-1 = 偏左
        float direction = 1f;
        float driftPer100m;
        bool ready;

        /// <summary>当前阶段每 100 米的横向漂移（米，不含方向）。</summary>
        public float DriftPer100m => driftPer100m;

        /// <summary>给定距离时的横向漂移（米，带符号）。按距离平方增长：越远的风偏越大。</summary>
        public float DriftMeters(float distance)
        {
            float unit = Mathf.Max(0f, distance) / 100f;
            return driftPer100m * unit * unit * direction;
        }

        void OnEnable()
        {
            if (manager != null)
                manager.StageChanged += HandleStageChanged;
        }

        void OnDisable()
        {
            if (manager != null)
                manager.StageChanged -= HandleStageChanged;
        }

        void Start()
        {
            // 阶段 0 的 StageChanged 在 GameManager.Start 里就发过了，
            // 这里补一次初始化，避免依赖脚本执行顺序
            HandleStageChanged(0);
            ready = true;
        }

        void HandleStageChanged(int index)
        {
            stage = Mathf.Max(0, index);

            if (stage == 0 && randomizeDirection)
                direction = Random.value < 0.5f ? -1f : 1f;

            if (driftPer100mByStage != null && driftPer100mByStage.Length > 0)
            {
                int clamped = Mathf.Clamp(stage, 0, driftPer100mByStage.Length - 1);
                driftPer100m = Mathf.Max(0f, driftPer100mByStage[clamped]);
            }
            else
            {
                driftPer100m = 0f;
            }

            UpdateDustSpeed();
        }

        void UpdateDustSpeed()
        {
            if (dust == null)
                return;

            var velocity = dust.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;

            float speed = (dustBaseSpeed + dustSpeedPerStage * stage) * direction;

            // x/y/z 必须是同一种曲线模式，否则 Unity 每帧刷 "Velocity curves must all be in the same mode"
            velocity.x = new ParticleSystem.MinMaxCurve(speed * 0.85f, speed * 1.15f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        }

        void Update()
        {
            if (!ready || hud == null || driftPer100m <= 0.0001f)
                return;

            var controller = gun != null ? gun : FindObjectOfType<GunTurretController>();
            Camera camera = controller != null ? controller.AimCamera : Camera.main;
            if (camera == null)
                return;

            float distance = SampleAimDistance(camera);
            float meters = DriftMeters(distance);
            float angle = Mathf.Atan2(meters, Mathf.Max(1f, distance)) * Mathf.Rad2Deg;

            // 换算成"屏幕半高 = 1"的归一化偏移，HUD 再按自身分辨率落位
            float halfFovTan = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
            float normalized = Mathf.Tan(angle * Mathf.Deg2Rad) / Mathf.Max(0.0001f, halfFovTan);

            hud.SetWind(direction, Mathf.Abs(angle), distance, normalized);
        }

        float SampleAimDistance(Camera camera)
        {
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 400f, ~0, QueryTriggerInteraction.Ignore))
                return hit.distance;

            return defaultAimDistance;
        }
    }
}
