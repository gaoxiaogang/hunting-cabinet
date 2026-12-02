using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>
    /// 夜猎图的灯光导演：给场上每只猎物补上眼睛反光。
    /// 只存在于夜猎场景，组件在运行时添加，所以同一批猎物预制体
    /// 在森林/雪原里不会莫名其妙多出两个亮点。
    /// </summary>
    public class NightDirector : MonoBehaviour
    {
        [SerializeField] Material eyeMaterial;
        [SerializeField] float eyeSize = 0.34f;
        [SerializeField] float scanInterval = 0.6f;

        float nextScan;

        void Update()
        {
            if (eyeMaterial == null)
                return;

            if (Time.time < nextScan)
                return;

            nextScan = Time.time + Mathf.Max(0.2f, scanInterval);
            Scan();
        }

        void Scan()
        {
            foreach (Prey prey in FindObjectsOfType<Prey>())
            {
                if (prey == null || prey.IsDead)
                    continue;

                if (prey.GetComponent<PreyEyeGlow>() != null)
                    continue;

                var glow = prey.gameObject.AddComponent<PreyEyeGlow>();
                glow.Configure(eyeMaterial, ColorFor(prey.DisplayName), eyeSize);
            }
        }

        /// <summary>物种用不同反光色：野猪偏红、野兔偏白，玩家能凭亮点分辨目标。</summary>
        static Color ColorFor(string displayName)
        {
            if (string.IsNullOrEmpty(displayName))
                return new Color(1f, 0.86f, 0.58f);

            if (displayName.Contains("猪") || displayName.Contains("boar"))
                return new Color(1f, 0.5f, 0.32f);

            if (displayName.Contains("兔") || displayName.Contains("rabbit"))
                return new Color(1f, 0.95f, 0.75f);

            return new Color(1f, 0.86f, 0.58f);
        }
    }
}
