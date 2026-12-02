using UnityEngine;

namespace Shoot.Gameplay
{
    public enum HitZoneType
    {
        Body,
        Limb,
        Head
    }

    /// <summary>
    /// 挂在猎物的碰撞体上，声明命中部位与伤害倍率。
    /// </summary>
    public class HitZone : MonoBehaviour
    {
        [SerializeField] HitZoneType zone = HitZoneType.Body;
        [Min(0f)]
        [SerializeField] float damageMultiplier = 1f;

        public HitZoneType Zone => zone;
        public float DamageMultiplier => Mathf.Max(0f, damageMultiplier);

        void Reset()
        {
            damageMultiplier = zone == HitZoneType.Head ? 3f : 1f;
        }
    }
}
