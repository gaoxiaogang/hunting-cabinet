using Shoot.Game;
using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>
    /// 鹰击长空专属：按阶段给全场鸟群提速、加大蛇形机动幅度。
    /// 新刷出的鸟与空中的鸟一起变快，阶段推进是"整片天空变急"而不是换一批鸟。
    /// 只挂在需要的场景上，数组留空则什么也不做。
    /// </summary>
    public class FlightDirector : MonoBehaviour
    {
        [SerializeField] GameManager manager;
        [SerializeField] PreySpawner spawner;

        [Header("每个阶段的飞行速度（米/秒），下标对应阶段")]
        [SerializeField] float[] speedPerStage = { 14f, 17f, 20f };

        [Header("每个阶段的蛇形侧向速度（米/秒）")]
        [SerializeField] float[] weavePerStage = { 1.2f, 2.2f, 3.2f };

        void Start()
        {
            if (manager != null)
                manager.StageChanged += ApplyStage;

            // 阶段 0 的事件在 GameManager.Start 里就发过了，这里补一次
            ApplyStage(0);
        }

        void OnDestroy()
        {
            if (manager != null)
                manager.StageChanged -= ApplyStage;
        }

        void ApplyStage(int index)
        {
            if (spawner == null)
                return;

            if (speedPerStage != null && speedPerStage.Length > 0)
            {
                int i = Mathf.Clamp(index, 0, speedPerStage.Length - 1);
                spawner.SetFlyingSpeed(speedPerStage[i]);
            }

            if (weavePerStage != null && weavePerStage.Length > 0)
            {
                int i = Mathf.Clamp(index, 0, weavePerStage.Length - 1);
                spawner.SetFlyingWeave(weavePerStage[i]);
            }
        }
    }
}
