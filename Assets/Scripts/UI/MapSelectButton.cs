using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shoot.UI
{
    /// <summary>
    /// 地图选择界面上单个地图卡片的引用集合。
    /// 单独成文件：Unity 只把与文件名同名的 MonoBehaviour 当脚本导入，
    /// 写在 MapSelectController.cs 里会导致存盘后组件丢失。
    /// 卡片由 MapSelectController 在运行时按 MapCatalog 克隆模板生成。
    /// </summary>
    public class MapSelectButton : MonoBehaviour
    {
        public string mapId;
        public Button button;
        public Image thumbnail;
        public TMP_Text nameText;
        public TMP_Text taglineText;
        public TMP_Text starsText;
        public TMP_Text detailText;
        public TMP_Text bestText;
        public Image background;
        public GameObject lockBadge;
        public TMP_Text lockText;
    }
}
