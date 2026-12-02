using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shoot.UI
{
    /// <summary>选图界面上的"靶场调试"入口。按钮按名字查找，避免序列化引用丢失。</summary>
    public class PracticeRangeButton : MonoBehaviour
    {
        const string ButtonName = "PracticeRangeButton";
        const string SceneName = "PracticeRange";

        void Start()
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (button.name != ButtonName)
                    continue;

                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => SceneManager.LoadScene(SceneName));
                return;
            }
        }
    }
}
