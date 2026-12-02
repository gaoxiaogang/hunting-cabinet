using System;
using UnityEngine;

namespace Shoot.Gameplay
{
    /// <summary>
    /// 枪声广播。猎物订阅后按距离决定是否受惊逃跑，
    /// 避免枪械控制器与猎物之间产生直接引用。
    /// </summary>
    public static class PreyAlarm
    {
        public static event Action<Vector3, float> Gunshot;

        public static void Raise(Vector3 position, float radius)
        {
            if (radius <= 0f)
                return;

            Gunshot?.Invoke(position, radius);
        }
    }
}
