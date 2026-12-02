using System;
using Shoot.Controls;
using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>单次射击的结果，未命中猎物时 HitPrey 为 false。</summary>
    public struct ShotResult
    {
        public bool HitPrey;
        public Prey Target;
        public HitZoneType Zone;
        public Vector3 Point;
        public Vector3 Normal;
        public bool Killed;
        /// <summary>命中后目标剩余血量；未命中猎物时为 0。</summary>
        public float RemainingHealth;
        /// <summary>命中点距相机的距离（米），远距离加分按它计算。</summary>
        public float Distance;
        /// <summary>一枪毙命（命中前是满血），夜猎图据此加"干净击杀"分。</summary>
        public bool CleanKill;
    }

    /// <summary>
    /// 机台式枪械控制：yaw 枢轴模拟枪管左右转动，pitch 枢轴模拟上下俯仰，
    /// 均限制在玩具枪固定在台面上的活动范围内，不使用自由 FPS 视角。
    /// </summary>
    public class GunTurretController : MonoBehaviour
    {
        [Header("装配")]
        [SerializeField] Camera aimCamera;
        [SerializeField] Transform yawPivot;
        [SerializeField] Transform pitchPivot;
        [Tooltip("默认自动查找子物体上的 IShootInput 实现")]
        [SerializeField] MonoBehaviour inputBehaviour;

        [Header("瞄准范围")]
        [Tooltip("左右转动上限（度）")]
        [SerializeField] float yawLimit = 62f;
        [SerializeField] float minPitch = -12f;
        [SerializeField] float maxPitch = 18f;
        [Tooltip("每单位鼠标增量对应的转动角度；GetAxisRaw 的原始增量约为像素量级，所以这个值很小")]
        [SerializeField] float sensitivity = 0.35f;
        [Tooltip("越大跟手越快，机台枪略带阻尼")]
        [SerializeField] float aimSmoothing = 14f;

        [Header("射击")]
        [Tooltip("单发基础伤害；命中头部的 3 倍倍率在 HitZone 上配置")]
        [SerializeField] float damage = 55f;
        [SerializeField] float range = 220f;
        [SerializeField] LayerMask hitMask = ~0;
        [SerializeField] float fireInterval = 0.5f;
        [SerializeField] int magazineSize = 5;
        [SerializeField] float reloadTime = 1.4f;
        [SerializeField] float recoilKick = 1.8f;
        [SerializeField] float recoilRecover = 7f;
        [Tooltip("枪声惊吓猎物的半径（米）")]
        [SerializeField] float gunshotNoiseRadius = 110f;
        [Tooltip("打空时的惊吓半径；0 = 与命中时相同（沼泽图用更大半径制造惊群）")]
        [SerializeField] float missAlarmRadius;
        [Tooltip("横风系统：留空表示这张图没有风偏")]
        [SerializeField] WindSystem wind;

        [Header("音效")]
        [SerializeField] AudioSource fireAudioSource;
        [SerializeField] AudioClip fireClip;
        [Tooltip("地面/土坡弹着声，其它表面没单独配置时也用它兜底")]
        [SerializeField] AudioClip impactClip;
        [SerializeField] AudioClip impactStoneClip;
        [SerializeField] AudioClip impactWoodClip;
        [SerializeField] AudioClip impactFleshClip;
        [SerializeField] AudioClip reloadClip;
        [Range(0f, 1f)]
        [SerializeField] float fireVolume = 0.9f;
        [Range(0f, 1f)]
        [SerializeField] float impactVolume = 0.55f;
        [Range(0f, 1f)]
        [SerializeField] float reloadVolume = 0.6f;

        [Header("瞄准镜")]
        [Tooltip("放大后的视场角，越小倍率越高")]
        [SerializeField] float zoomFov = 9f;
        [SerializeField] float zoomBlendSpeed = 14f;

        [Header("表现")]
        [Tooltip("枪口火焰/枪机等视觉节点，射击时做后坐位移")]
        [SerializeField] Transform gunVisual;
        [SerializeField] float visualKick = 0.06f;

        IShootInput shootInput;
        float targetYaw;
        float targetPitch;
        float currentYaw;
        float currentPitch;
        float recoilOffset;
        float nextFireTime;
        float reloadEndTime;
        int ammo;
        bool reloading;
        bool inputEnabled = true;
        bool zoomed;
        float baseFov = 42f;

        // 枪械校准（来自 GameSettings，可在靶场或选图界面调整）
        bool invertX;
        bool invertY;

        public event Action<ShotResult> ShotResolved;
        public event Action<int, int> AmmoChanged;
        public event Action<bool> ReloadingChanged;
        public event Action<bool> ZoomChanged;

        public Camera AimCamera => aimCamera != null ? aimCamera : Camera.main;
        public bool IsReloading => reloading;
        public bool IsZoomed => zoomed;
        public int Ammo => ammo;
        public int MagazineSize => magazineSize;
        public bool InputEnabled => inputEnabled;
        /// <summary>当前机台水平角度（度），供靶场的灵敏度评估读取。</summary>
        public float CurrentYaw => currentYaw;
        /// <summary>当前俯仰角度（度）。</summary>
        public float CurrentPitch => currentPitch;
        /// <summary>左右转动上限（度）。</summary>
        public float YawLimit => yawLimit;
        public float MinPitch => minPitch;
        public float MaxPitch => maxPitch;

        void Awake()
        {
            // 玩家在设置里校准过就以存档为准，否则用场景里的默认值
            sensitivity = Shoot.Game.GameSettings.Sensitivity;
            invertX = Shoot.Game.GameSettings.InvertX;
            invertY = Shoot.Game.GameSettings.InvertY;

            if (aimCamera == null)
                aimCamera = GetComponentInChildren<Camera>();

            if (inputBehaviour == null)
            {
                foreach (var behaviour in GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour is IShootInput candidate)
                    {
                        shootInput = candidate;
                        break;
                    }
                }
            }
            else
            {
                shootInput = inputBehaviour as IShootInput;
            }

            ammo = magazineSize;

            if (aimCamera != null)
                baseFov = aimCamera.fieldOfView;

            ReloadFinished();
        }

        void Start()
        {
            AmmoChanged?.Invoke(ammo, magazineSize);
        }

        void Update()
        {
            if (shootInput == null)
                return;

            TickZoom();

            if (inputEnabled && shootInput.IsConnected)
            {
                Vector2 delta = shootInput.AimDelta;

                // 放大后视场变窄，灵敏度按 FOV 比例同步降低，准星才不会"滑过头"
                float fovScale = aimCamera != null
                    ? Mathf.Clamp(aimCamera.fieldOfView / Mathf.Max(1f, baseFov), 0.12f, 1f)
                    : 1f;

                // pitch 为正 = 抬头（枢轴用 -pitch 旋转），所以鼠标上移要加而非减
                targetYaw += delta.x * sensitivity * fovScale * (invertX ? -1f : 1f);
                targetPitch += delta.y * sensitivity * fovScale * (invertY ? -1f : 1f);
            }

            targetYaw = Mathf.Clamp(targetYaw, -yawLimit, yawLimit);
            targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);

            float blend = 1f - Mathf.Exp(-aimSmoothing * Time.deltaTime);
            currentYaw = Mathf.Lerp(currentYaw, targetYaw, blend);
            currentPitch = Mathf.Lerp(currentPitch, targetPitch, blend);
            recoilOffset = Mathf.MoveTowards(recoilOffset, 0f, recoilRecover * Time.deltaTime);

            if (yawPivot != null)
                yawPivot.localRotation = Quaternion.Euler(0f, currentYaw, 0f);

            if (pitchPivot != null)
            {
                float pitch = Mathf.Clamp(currentPitch + recoilOffset, minPitch, maxPitch);
                pitchPivot.localRotation = Quaternion.Euler(-pitch, 0f, 0f);
            }

            TickWeapon();
        }

        void TickZoom()
        {
            if (inputEnabled && shootInput.ZoomToggled)
            {
                zoomed = !zoomed;
                ZoomChanged?.Invoke(zoomed);
            }

            var camera = AimCamera;
            if (camera == null)
                return;

            float target = zoomed ? zoomFov : baseFov;
            camera.fieldOfView = Mathf.Lerp(
                camera.fieldOfView, target,
                1f - Mathf.Exp(-zoomBlendSpeed * Time.deltaTime));
        }

        void TickWeapon()
        {
            if (!inputEnabled || !shootInput.IsConnected)
                return;

            if (reloading)
            {
                if (Time.time >= reloadEndTime)
                    ReloadFinished();
                return;
            }

            if (shootInput.ReloadPressed)
                BeginReload();

            if (shootInput.TriggerDown)
                TryFire();
        }

        void TryFire()
        {
            if (reloading)
                return;

            if (Time.time < nextFireTime)
                return;

            if (ammo <= 0)
            {
                BeginReload();
                return;
            }

            nextFireTime = Time.time + fireInterval;
            ammo--;
            recoilOffset += recoilKick;
            AmmoChanged?.Invoke(ammo, magazineSize);

            // 先结算命中再广播枪声：打空时可以用更大的惊吓半径，
            // 让"没打中"在沼泽图里付出惊群的代价
            ShotResult shot = CastShot();
            float alarmRadius = !shot.HitPrey && missAlarmRadius > 0f
                ? missAlarmRadius
                : gunshotNoiseRadius;
            PreyAlarm.Raise(AimCamera.transform.position, alarmRadius);

            PlayFireFeedback();
            ShotResolved?.Invoke(shot);

            if (ammo <= 0)
                BeginReload();
        }

        ShotResult CastShot()
        {
            var result = new ShotResult();
            var camera = AimCamera;
            if (camera == null)
                return result;

            // 风偏随飞行距离线性增大，所以先用准星方向探一次大致落点距离，
            // 再把同一距离对应的横向偏移换算成角度，作用到真正的射击射线上
            var probeRay = new Ray(camera.transform.position, camera.transform.forward);
            float aimDistance = range;
            if (Physics.Raycast(probeRay, out RaycastHit probe, range, hitMask, QueryTriggerInteraction.Ignore))
                aimDistance = probe.distance;

            Vector3 shotDirection = camera.transform.forward;
            if (wind != null && wind.DriftPer100m > 0.0001f)
            {
                float meters = wind.DriftMeters(aimDistance);
                float angle = Mathf.Atan2(meters, Mathf.Max(1f, aimDistance)) * Mathf.Rad2Deg;
                shotDirection = Quaternion.AngleAxis(angle, Vector3.up) * shotDirection;
            }

            var ray = new Ray(camera.transform.position, shotDirection);
            if (!Physics.Raycast(ray, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore))
                return result;

            result.Point = hit.point;
            result.Normal = hit.normal;
            result.Distance = hit.distance;

            // 命中反馈先于伤害结算：地面、石头、树、猎物各自有独立的
            // 弹着声与粒子，否则所有命中在画面上长得一模一样
            ImpactSurface surface = ShotImpactVfx.Classify(hit.collider);
            PlayImpactFeedback(hit.point, hit.normal, surface);

            var prey = hit.collider.GetComponentInParent<Prey>();
            if (prey == null || prey.IsDead)
                return result;

            var zone = hit.collider.GetComponent<HitZone>();
            float multiplier = zone != null ? zone.DamageMultiplier : 1f;
            HitZoneType zoneType = zone != null ? zone.Zone : HitZoneType.Body;

            // 一枪毙命要在一击之前判断血量，结算后血量一定是 0
            bool wasFullHealth = prey.Health >= prey.MaxHealth - 0.01f;
            PreyHitResult hitResult = prey.ApplyHit(damage * multiplier, zoneType, hit.point, ray.direction);

            result.HitPrey = true;
            result.Target = prey;
            result.Zone = zoneType;
            result.Killed = hitResult.Killed;
            result.CleanKill = hitResult.Killed && wasFullHealth;
            result.RemainingHealth = hitResult.RemainingHealth;
            return result;
        }

        void PlayImpactFeedback(Vector3 point, Vector3 normal, ImpactSurface surface)
        {
            AudioClip clip = ClipForSurface(surface);
            if (clip != null)
            {
                float volume = surface == ImpactSurface.Flesh ? impactVolume * 0.8f : impactVolume;
                AudioSource.PlayClipAtPoint(clip, point, volume);
            }

            // 猎物命中的血雾做得更大一号，配合叫声给足"打中了"的确定感
            ShotImpactVfx.Spawn(point, normal, surface, surface == ImpactSurface.Flesh);
        }

        AudioClip ClipForSurface(ImpactSurface surface)
        {
            switch (surface)
            {
                case ImpactSurface.Stone:
                    return impactStoneClip != null ? impactStoneClip : impactClip;
                case ImpactSurface.Wood:
                    return impactWoodClip != null ? impactWoodClip : impactClip;
                case ImpactSurface.Flesh:
                    return impactFleshClip != null ? impactFleshClip : impactClip;
                default:
                    return impactClip;
            }
        }

        void PlayFireFeedback()
        {
            AudioSource source = fireAudioSource;
            if (source == null)
                source = GetComponent<AudioSource>();

            if (source != null && fireClip != null)
                source.PlayOneShot(fireClip, fireVolume);

            if (gunVisual != null)
                StartCoroutine(KickVisual());
        }

        System.Collections.IEnumerator KickVisual()
        {
            Vector3 origin = gunVisual.localPosition;
            Vector3 kicked = origin + Vector3.back * visualKick;

            float elapsed = 0f;
            const float duration = 0.12f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                gunVisual.localPosition = Vector3.Lerp(kicked, origin, elapsed / duration);
                yield return null;
            }

            gunVisual.localPosition = origin;
        }

        public void BeginReload()
        {
            if (reloading || ammo >= magazineSize)
                return;

            reloading = true;
            reloadEndTime = Time.time + reloadTime;
            ReloadingChanged?.Invoke(true);

            if (fireAudioSource != null && reloadClip != null)
                fireAudioSource.PlayOneShot(reloadClip, reloadVolume);
        }

        void ReloadFinished()
        {
            bool wasReloading = reloading;
            reloading = false;
            reloadEndTime = 0f;
            ammo = magazineSize;
            AmmoChanged?.Invoke(ammo, magazineSize);

            if (wasReloading)
                ReloadingChanged?.Invoke(false);
        }

        public void SetInputEnabled(bool value)
        {
            inputEnabled = value;

            // 鼠标实现需要跟随开关解锁光标，硬件输入不关心这条
            if (shootInput is MouseShootInput mouseInput)
                mouseInput.SetCursorLocked(value);
        }

        /// <summary>退出瞄准镜（回合结束等场合调用），视场角会自动平滑回默认值。</summary>
        public void ExitZoom()
        {
            if (!zoomed)
                return;

            zoomed = false;
            ZoomChanged?.Invoke(false);
        }

        public void ResetWeapon()
        {
            nextFireTime = 0f;
            recoilOffset = 0f;
            targetYaw = 0f;
            targetPitch = 0f;
            currentYaw = 0f;
            currentPitch = 0f;

            if (zoomed)
            {
                zoomed = false;
                ZoomChanged?.Invoke(false);
            }

            if (AimCamera != null)
                AimCamera.fieldOfView = baseFov;

            ReloadFinished();
        }
    }
}
