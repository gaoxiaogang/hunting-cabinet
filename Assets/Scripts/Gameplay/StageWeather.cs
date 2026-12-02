using Shoot.Game;
using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>
    /// 按阶段推进天气：雾距收紧、环境音变响变尖。
    /// 数值是渐变的（约 2.5 秒过渡），避免切换阶段时画面"跳变"。
    /// 只挂在需要的场景上，数组留空则什么也不做。
    /// </summary>
    public class StageWeather : MonoBehaviour
    {
        [SerializeField] GameManager manager;
        [SerializeField] AudioSource ambientSource;

        [Header("每个阶段的雾距（米），下标对应阶段")]
        [SerializeField] float[] fogStartPerStage;
        [SerializeField] float[] fogEndPerStage;

        [Header("每个阶段的环境音")]
        [SerializeField] float[] ambientVolumePerStage;
        [SerializeField] float[] ambientPitchPerStage;

        [SerializeField] float blendSpeed = 0.8f;

        float targetFogStart;
        float targetFogEnd;
        float targetVolume = 0.28f;
        float targetPitch = 1f;
        bool initialized;

        void Start()
        {
            if (manager != null)
                manager.StageChanged += OnStageChanged;

            targetFogStart = RenderSettings.fogStartDistance;
            targetFogEnd = RenderSettings.fogEndDistance;
            if (ambientSource != null)
            {
                targetVolume = ambientSource.volume;
                targetPitch = ambientSource.pitch;
            }

            initialized = true;
        }

        void OnDestroy()
        {
            if (manager != null)
                manager.StageChanged -= OnStageChanged;
        }

        void OnStageChanged(int stage)
        {
            if (fogStartPerStage != null && stage < fogStartPerStage.Length)
                targetFogStart = fogStartPerStage[stage];
            if (fogEndPerStage != null && stage < fogEndPerStage.Length)
                targetFogEnd = fogEndPerStage[stage];
            if (ambientVolumePerStage != null && stage < ambientVolumePerStage.Length)
                targetVolume = ambientVolumePerStage[stage];
            if (ambientPitchPerStage != null && stage < ambientPitchPerStage.Length)
                targetPitch = ambientPitchPerStage[stage];
        }

        void Update()
        {
            if (!initialized)
                return;

            float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
            RenderSettings.fogStartDistance = Mathf.Lerp(RenderSettings.fogStartDistance, targetFogStart, k);
            RenderSettings.fogEndDistance = Mathf.Lerp(RenderSettings.fogEndDistance, targetFogEnd, k);

            if (ambientSource != null)
            {
                ambientSource.volume = Mathf.Lerp(ambientSource.volume, targetVolume, k);
                ambientSource.pitch = Mathf.Lerp(ambientSource.pitch, targetPitch, k);
            }
        }
    }
}
