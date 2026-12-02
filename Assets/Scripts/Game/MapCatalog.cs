using UnityEngine;

namespace Shoot.Game
{
    /// <summary>一个阶段的目标：在限时内击倒指定数量的猎物。</summary>
    public class StageDef
    {
        public string Title;
        public int Kills;
        public float Duration;
    }

    /// <summary>一张可选地图的元数据。场景名必须与 Assets/Scenes 下的文件名一致。</summary>
    public class MapEntry
    {
        public string Id;
        public string DisplayName;
        public string SceneName;
        public string Tagline;
        /// <summary>解锁所需的总星数。</summary>
        public int RequiredStars;
        /// <summary>1/2/3 星分别对应的分数门槛。</summary>
        public int[] StarThresholds;
        /// <summary>阶段目标：逐个完成，超时则回合结束。</summary>
        public StageDef[] Stages;
        /// <summary>选图卡片缩略图（Resources 下的路径，不含扩展名）。</summary>
        public string Thumbnail;
    }

    /// <summary>
    /// 地图清单与本地进度存档。地图选择界面、结算、构建器都读这一份，
    /// 避免场景名或解锁条件散落在多处。
    /// </summary>
    public static class MapCatalog
    {
        public static readonly MapEntry[] Maps =
        {
            new MapEntry
            {
                Id = "forest",
                DisplayName = "森林猎场",
                SceneName = "HuntingGround",
                Tagline = "鹿与野猪，安静的林间猎场",
                Thumbnail = "MapThumbs/forest",
                RequiredStars = 0,
                StarThresholds = new[] { 1000, 2200, 3600 },
                Stages = new[]
                {
                    new StageDef { Title = "热枪", Kills = 3, Duration = 60f },
                    new StageDef { Title = "深入林地", Kills = 4, Duration = 55f },
                    new StageDef { Title = "满载而归", Kills = 5, Duration = 55f }
                }
            },
            new MapEntry
            {
                Id = "migration",
                DisplayName = "动物大迁徙",
                SceneName = "HuntingGround_Migration",
                Tagline = "兽群横穿草原，连续射击",
                Thumbnail = "MapThumbs/migration",
                RequiredStars = 2,
                StarThresholds = new[] { 3000, 5500, 8500 },
                Stages = new[]
                {
                    new StageDef { Title = "兽群逼近", Kills = 8, Duration = 60f },
                    new StageDef { Title = "穿越洪流", Kills = 10, Duration = 60f },
                    new StageDef { Title = "最后冲刺", Kills = 12, Duration = 60f }
                }
            },
            new MapEntry
            {
                Id = "snowfield",
                DisplayName = "雪原猎场",
                SceneName = "HuntingGround_Snow",
                Tagline = "雪线以上的驯鹿群，视野更短、目标更沉",
                Thumbnail = "MapThumbs/snowfield",
                RequiredStars = 3,
                StarThresholds = new[] { 1200, 2600, 4200 },
                Stages = new[]
                {
                    new StageDef { Title = "初踏雪线", Kills = 3, Duration = 60f },
                    new StageDef { Title = "针叶林间", Kills = 4, Duration = 55f },
                    new StageDef { Title = "风雪归来", Kills = 5, Duration = 55f }
                }
            },
            new MapEntry
            {
                Id = "canyon",
                DisplayName = "峡谷远狙",
                SceneName = "HuntingGround_Canyon",
                Tagline = "八十五到一百七十五米，横风会把子弹吹偏",
                Thumbnail = "MapThumbs/canyon",
                RequiredStars = 3,
                StarThresholds = new[] { 2600, 4000, 5600 },
                Stages = new[]
                {
                    new StageDef { Title = "测风", Kills = 3, Duration = 75f },
                    new StageDef { Title = "长谷", Kills = 4, Duration = 75f },
                    new StageDef { Title = "逆风", Kills = 5, Duration = 75f }
                }
            },
            new MapEntry
            {
                Id = "skyhunt",
                DisplayName = "鹰击长空",
                SceneName = "HuntingGround_Sky",
                Tagline = "满天飞鸟，只有提前量能打中",
                Thumbnail = "MapThumbs/skyhunt",
                RequiredStars = 5,
                StarThresholds = new[] { 3200, 5200, 7200 },
                Stages = new[]
                {
                    new StageDef { Title = "起飞", Kills = 5, Duration = 50f },
                    new StageDef { Title = "急掠", Kills = 6, Duration = 50f },
                    new StageDef { Title = "乱流", Kills = 7, Duration = 50f }
                }
            },
            new MapEntry
            {
                Id = "nighthunt",
                DisplayName = "夜猎林场",
                SceneName = "HuntingGround_Night",
                Tagline = "月光下的两点反光，是唯一的线索",
                Thumbnail = "MapThumbs/nighthunt",
                RequiredStars = 5,
                StarThresholds = new[] { 2000, 3200, 4400 },
                Stages = new[]
                {
                    new StageDef { Title = "潜行", Kills = 3, Duration = 75f },
                    new StageDef { Title = "循光", Kills = 4, Duration = 75f },
                    new StageDef { Title = "月落", Kills = 5, Duration = 75f }
                }
            },
            new MapEntry
            {
                Id = "swamp",
                DisplayName = "沼泽急猎",
                SceneName = "HuntingGround_Swamp",
                Tagline = "浓雾近身，一枪打空就惊群",
                Thumbnail = "MapThumbs/swamp",
                RequiredStars = 5,
                StarThresholds = new[] { 2200, 3400, 4600 },
                Stages = new[]
                {
                    new StageDef { Title = "涉水", Kills = 4, Duration = 55f },
                    new StageDef { Title = "惊群", Kills = 5, Duration = 55f },
                    new StageDef { Title = "泥沼", Kills = 6, Duration = 55f }
                }
            }
        };

        public const string MapSelectSceneName = "MapSelect";

        public static MapEntry Find(string id)
        {
            for (int i = 0; i < Maps.Length; i++)
                if (Maps[i].Id == id)
                    return Maps[i];

            return null;
        }
    }

    /// <summary>
    /// 玩家可调设置（枪械校准）。机台现场换一支鼠标或换一把外接枪，
    /// 手感和上报方向都会变，所以这些都必须在游戏里改，而不是写死进场景。
    /// </summary>
    public static class GameSettings
    {
        const string SensitivityKey = "shoot.sensitivity";
        const string InvertXKey = "shoot.invertX";
        const string InvertYKey = "shoot.invertY";

        /// <summary>每单位鼠标增量对应的转动角度系数，默认 0.35。</summary>
        public const float DefaultSensitivity = 0.35f;
        public const float MinSensitivity = 0.10f;
        public const float MaxSensitivity = 0.6f;


        public static float Sensitivity
        {
            get => PlayerPrefs.GetFloat(SensitivityKey, DefaultSensitivity);
            set
            {
                PlayerPrefs.SetFloat(SensitivityKey, Mathf.Clamp(value, MinSensitivity, MaxSensitivity));
                PlayerPrefs.Save();
            }
        }

        /// <summary>左右反向：部分外接枪的横向增量与鼠标相反。</summary>
        public static bool InvertX
        {
            get => PlayerPrefs.GetInt(InvertXKey, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(InvertXKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool InvertY
        {
            get => PlayerPrefs.GetInt(InvertYKey, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(InvertYKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }


        /// <summary>灵敏度换算成 1~10 档，界面与评估共用同一套映射。</summary>
        public static int LevelForSensitivity(float value)
        {
            float t = Mathf.InverseLerp(MinSensitivity, MaxSensitivity, value);
            return Mathf.Clamp(Mathf.RoundToInt(t * 9f) + 1, 1, 10);
        }

        public static float SensitivityForLevel(int level)
        {
            float t = (Mathf.Clamp(level, 1, 10) - 1) / 9f;
            return Mathf.Lerp(MinSensitivity, MaxSensitivity, t);
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(SensitivityKey);
            PlayerPrefs.DeleteKey(InvertXKey);
            PlayerPrefs.DeleteKey(InvertYKey);
            PlayerPrefs.Save();
        }
    }

    /// <summary>本地进度：每张地图的最好成绩与星数只增不减。</summary>
    public static class Progression
    {
        const string StarsKeyPrefix = "shoot.stars.";
        const string BestKeyPrefix = "shoot.best.";

        public static int GetStars(string mapId)
        {
            return PlayerPrefs.GetInt(StarsKeyPrefix + mapId, 0);
        }

        public static int GetBestScore(string mapId)
        {
            return PlayerPrefs.GetInt(BestKeyPrefix + mapId, 0);
        }

        /// <summary>记录一次结算，只保留更好的成绩。</summary>
        public static void Report(string mapId, int stars, int score)
        {
            if (string.IsNullOrEmpty(mapId))
                return;

            if (stars > GetStars(mapId))
                PlayerPrefs.SetInt(StarsKeyPrefix + mapId, Mathf.Clamp(stars, 0, 3));

            if (score > GetBestScore(mapId))
                PlayerPrefs.SetInt(BestKeyPrefix + mapId, score);

            PlayerPrefs.Save();
        }

        public static int TotalStars
        {
            get
            {
                int total = 0;
                foreach (var map in MapCatalog.Maps)
                    total += GetStars(map.Id);
                return total;
            }
        }

        public static bool IsUnlocked(MapEntry map)
        {
            return TotalStars >= map.RequiredStars;
        }

        public static int StarsForScore(MapEntry map, int score)
        {
            if (map == null || map.StarThresholds == null)
                return 0;

            int stars = 0;
            for (int i = 0; i < map.StarThresholds.Length && i < 3; i++)
                if (score >= map.StarThresholds[i])
                    stars = i + 1;

            return stars;
        }

        public static string StarText(int stars)
        {
            string text = string.Empty;
            for (int i = 0; i < 3; i++)
                text += i < stars ? "★" : "☆";

            return text;
        }

        /// <summary>调试用：清空全部进度。</summary>
        public static void ResetAll()
        {
            foreach (var map in MapCatalog.Maps)
            {
                PlayerPrefs.DeleteKey(StarsKeyPrefix + map.Id);
                PlayerPrefs.DeleteKey(BestKeyPrefix + map.Id);
            }

            PlayerPrefs.Save();
        }
    }
}
