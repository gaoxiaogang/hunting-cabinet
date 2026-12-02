using UnityEngine;

namespace Shoot.Controls
{
    /// <summary>
    /// 射击输入抽象层。鼠标输入与商场机台的真实玩具枪（HID / 串口 / 厂商 SDK）
    /// 共用这一套契约，接入硬件时只需新增一个实现并在场景中替换组件。
    /// </summary>
    public interface IShootInput
    {
        /// <summary>本帧瞄准增量（原始像素位移），灵敏度由枪械控制器处理。</summary>
        Vector2 AimDelta { get; }

        /// <summary>本帧扳机按下。</summary>
        bool TriggerDown { get; }

        /// <summary>扳机是否处于按住状态（连发预留）。</summary>
        bool TriggerHeld { get; }

        /// <summary>本帧请求装填。</summary>
        bool ReloadPressed { get; }

        /// <summary>本帧切换瞄准镜倍率。</summary>
        bool ZoomToggled { get; }

        /// <summary>硬件是否在线。鼠标实现恒为 true。</summary>
        bool IsConnected { get; }
    }
}
