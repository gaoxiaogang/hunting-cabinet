using UnityEngine;

namespace Shoot.Controls
{
    /// <summary>
    /// 鼠标键盘实现：移动鼠标瞄准，左键射击，R 装填。
    /// 商场玩具枪大多以 HID 鼠标形式上报，后续可直接替换为硬件实现。
    /// </summary>
    public class MouseShootInput : MonoBehaviour, IShootInput
    {
        [Tooltip("锁定并隐藏光标，机台全屏运行时开启")]
        [SerializeField] bool lockCursor = true;

        [Tooltip("允许 Esc 解锁光标，方便调试时切出窗口")]
        [SerializeField] bool allowEscapeRelease = true;

        [Tooltip("启动后忽略输入的时间，避免进入场景瞬间的残留点击误开火")]
        [SerializeField] float armDelay = 0.2f;

        float armTime;

        [Tooltip("瞄准镜放大切换键")]
        [SerializeField] KeyCode zoomKey = KeyCode.F;

        public Vector2 AimDelta { get; private set; }
        public bool TriggerDown { get; private set; }
        public bool TriggerHeld { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool ZoomToggled { get; private set; }
        public bool IsConnected => true;

        bool interactionEnabled = true;

        /// <summary>回合结束等场合调用：解锁并显示光标，同时停止读取射击输入。</summary>
        public void SetCursorLocked(bool locked)
        {
            interactionEnabled = locked;
            ApplyCursorLock(locked);
        }

        void OnEnable()
        {
            armTime = Time.unscaledTime + Mathf.Max(0f, armDelay);
            ApplyCursorLock(lockCursor);
        }

        void OnDisable()
        {
            ApplyCursorLock(false);
        }

        void Update()
        {
            // 回合结束时彻底停用输入，否则点"再来一局"会被这里重新锁回去
            if (!interactionEnabled)
            {
                AimDelta = Vector2.zero;
                TriggerDown = false;
                TriggerHeld = false;
                ReloadPressed = false;
                ZoomToggled = false;
                return;
            }

            if (allowEscapeRelease && Input.GetKeyDown(KeyCode.Escape))
                ApplyCursorLock(false);

            if (!CursorLocked && Input.GetMouseButtonDown(0) && lockCursor)
                ApplyCursorLock(true);

            bool armed = Time.unscaledTime >= armTime;

            AimDelta = armed
                ? new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"))
                : Vector2.zero;
            TriggerDown = armed && Input.GetMouseButtonDown(0);
            TriggerHeld = armed && Input.GetMouseButton(0);
            ReloadPressed = armed && Input.GetKeyDown(KeyCode.R);
            ZoomToggled = armed && Input.GetKeyDown(zoomKey);
        }

        static bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        void ApplyCursorLock(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
