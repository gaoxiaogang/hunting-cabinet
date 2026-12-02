using Shoot.Game;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Shoot.UI
{
    /// <summary>
    /// 枪械校准面板：灵敏度、左右/上下反向、准星中心微调。
    /// 现场换鼠标或换外接枪时，方向与手感都可能变，全部存进 PlayerPrefs，
    /// 由 GunTurretController 在 Awake 读取。
    /// 按钮按名字在子节点里查找，避免序列化引用丢失导致整页失效。
    /// </summary>
    public class GunCalibrationPanel : MonoBehaviour
    {
        const float SensitivityStep = 0.05f;

        TMP_Text sensitivityText;

        void Start()
        {
            sensitivityText = FindText("SensitivityLabel");

            Wire("SensitivitySlower", () => AddSensitivity(-SensitivityStep));
            Wire("SensitivityFaster", () => AddSensitivity(SensitivityStep));
            Wire("InvertXButton", ToggleInvertX);
            Wire("InvertYButton", ToggleInvertY);
            Wire("CalibrationReset", ResetAll);

            Refresh();
        }

        public void Slower() => AddSensitivity(-SensitivityStep);

        public void Faster() => AddSensitivity(SensitivityStep);

        void AddSensitivity(float delta)
        {
            GameSettings.Sensitivity += delta;
            Refresh();
        }

        public void ToggleInvertX()
        {
            GameSettings.InvertX = !GameSettings.InvertX;
            Refresh();
        }

        public void ToggleInvertY()
        {
            GameSettings.InvertY = !GameSettings.InvertY;
            Refresh();
        }


        void ResetAll()
        {
            GameSettings.ResetAll();
            Refresh();
        }

        public void RefreshLabels() => Refresh();

        void Refresh()
        {
            if (sensitivityText != null)
            {
                float value = GameSettings.Sensitivity;
                float t = Mathf.InverseLerp(GameSettings.MinSensitivity, GameSettings.MaxSensitivity, value);
                int level = Mathf.Clamp(Mathf.RoundToInt(t * 9f) + 1, 1, 10);
                sensitivityText.text = "灵敏度  " + level + " / 10";
            }

            SetButtonLabel("InvertXButton", GameSettings.InvertX ? "左右 反向" : "左右 正常");
            SetButtonLabel("InvertYButton", GameSettings.InvertY ? "上下 反向" : "上下 正常");

        }

        TMP_Text FindText(string name)
        {
            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
                if (text.name == name)
                    return text;

            return null;
        }

        void SetButtonLabel(string buttonName, string content)
        {
            foreach (var text in GetComponentsInChildren<TMP_Text>(true))
            {
                if (text.transform.parent != null && text.transform.parent.name == buttonName)
                {
                    text.text = content;
                    return;
                }
            }
        }

        void Wire(string name, UnityAction action)
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (button.name != name)
                    continue;

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(action);
                return;
            }
        }
    }
}
