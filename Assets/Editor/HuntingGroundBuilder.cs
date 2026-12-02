using System.IO;
using Shoot.Controls;
using Shoot.Game;
using Shoot.Gameplay;
using Shoot.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shoot.EditorTools
{
    /// <summary>
    /// 一键搭建打猎机台测试场景：机台相机枢轴、HUD、生成器与占位猎物。
    /// 美术资产就位后，把占位 Prefab 替换成正式模型即可。
    /// </summary>
    public static class HuntingGroundBuilder
    {
        const string ScenePath = "Assets/Scenes/HuntingGround.scene";
        const string PrefabFolder = "Assets/Prefabs";
        const string MaterialFolder = "Assets/Materials";
        const string FontAssetPath = "Assets/Codely/Fonts/NotoSansSC-Regular SDF.asset";
        const string DeerModelPath = "Assets/A3DLib/a0df2508ac1bef6b/DeerStag_anim_IP/DeerStag_anim_IP.prefab";
        const string BoarModelPath = "Assets/A3DLib/ad318b53834bd063/WildBoar_Euroasiatic_M_g2/Models/WildBoar_M.FBX";
        const string RifleModelPath = "Assets/A3DLib/ebc5aaeb800d6125/SM_HuntingRifle/SM_HuntingRifle.prefab";
        const string GunshotClipPath = "Assets/AudioLib/6fc1392d138d46b0/a1cbcbae6585f6cc/gun_rifle_sniper_shot_03.wav";
        const string DeerControllerPath = "Assets/Animators/DeerController.controller";
        const string FarmAnimalFolder = "Assets/Quaternius/FarmAnimals";
        const string ZebraControllerPath = "Assets/Animators/ZebraController.controller";
        const string CowControllerPath = "Assets/Animators/CowController.controller";
        const string OwlModelPath = "Assets/A3DLib/e261bc4ae9d1c227/Owl_Flying/Models/Owl_Flying.fbx";
        const string OwlAnimFolder = "Assets/A3DLib/e261bc4ae9d1c227/Owl_Flying/Animations";
        const string ImpactClipPath = "Assets/Free Pack/Bullet Impact 14.wav";
        const string ImpactStoneClipPath = "Assets/Free Pack/Bullet Impact 21.wav";
        const string ImpactWoodClipPath = "Assets/Free Pack/Heavy Object Impact 4.wav";
        const string ImpactFleshClipPath = "Assets/Free Pack/Bloody punch.wav";
        const string ReloadClipPath = "Assets/Free Pack/Metal impact 5.wav";
        const string AmbientClipPath = "Assets/Free Pack/Forest 6 - Ice Forest.wav";
        const string SfxFolder = "Assets/AudioLib/FreeSFX";
        const string BarnOwlModelPath = "Assets/A3DLib/f90c12be1eb36144/BarnOwl/BarnOwl.prefab";
        const string RabbitModelPath = "Assets/A3DLib/798243671af4da52/Jackrabbit/Models/Jackrabbit_Animations.fbx";
        const string RabbitControllerPath = "Assets/Animators/JackrabbitController.controller";
        const string HareModelPath = "Assets/A3DLib/354d9c1550d80c26/Hare_cub_LOD_RM/Models/Hare_cub_short_RM.fbx";
        const string HareMaterialPath = "Assets/A3DLib/354d9c1550d80c26/Hare_cub_LOD_RM/Materials/Hare_cub_color.mat";
        const string HareTextureFolder = "Assets/A3DLib/354d9c1550d80c26/Hare_cub_LOD_RM/Textures";
        const string HareControllerPath = "Assets/Animators/HareController.controller";
        const string ReindeerModelPath = "Assets/A3DLib/67deee1c4520f40c/Reindeer/Models/Reindeer_Animations.fbx";
        const string ReindeerControllerPath = "Assets/Animators/ReindeerController.controller";

        /// <summary>
        /// 一张地图的全部差异：天色、草地色调、植被密度、猎物阵容、生成节奏与回合时长。
        /// 新增地图只要再加一个 MapProfile，环境代码不用改。
        /// </summary>
        public class MapProfile
        {
            public string Id;
            public string ScenePath;
            public string DisplayName;
            public Color SkyTint;
            public Color SkyGround;
            public Color Fog;
            public Color LightColor;
            public Color AmbientSky;
            public Color AmbientEquator;
            public Color AmbientGround;
            public Color GrassBase;
            public Color GrassDark;
            public Color GrassLight;
            // 草地噪点里混的第二层色偏：草地是黄绿、雪原是冷蓝，不能写死
            public Color GrassTint = new Color(0.035f, 0.05f, 0.018f);
            // 草地/雪面噪点的起伏强度：草地要明显，雪面只留很淡的层次，否则近景全是波浪纹
            public float GrassNoiseStrength = 0.55f;
            // 地面贴图的平铺尺度（米）：数值越大，色块越大、重复感越弱
            public float GrassUvScale = 6f;
            // 陡峭的峡谷台地要用三平面投影，否则平面 UV 会被拉成条纹
            public bool UseTriplanarTerrain;
            public float FogStartDistance = 70f;
            public float FogEndDistance = 220f;
            // 天空：大气厚度越大越暖越黄，雪原要压低；曝光同理
            public float AtmosphereThickness = 0.85f;
            public float SkyExposure = 1.25f;
            // 树冠覆雪程度 0~1：把植被材质往白色混，比按树种挑更稳
            public float TreeFrost = 0f;
            // 植被整体色调偏移（黄昏压暗、荒漠去绿）；强度 0 = 不改
            public Color FoliageTint = Color.clear;
            public float FoliageTintStrength = 0f;
            // 可选：限定树种。雪原只留针叶（细高的那几棵），阔叶树在雪地里太突兀
            public string[] TreePrefabs;
            public int TreeCount, BushCount, RockCount, CoverCount;
            public float TreeMinDist, TreeMaxDist;
            public string AmbientClipPath;
            public string[] PreyNames;
            public float[] PreyWeights;
            public int MaxAlive;
            public float RespawnDelay;
            public bool HerdMode;
            public float RoundDuration;
            // 生成距离与扇形（不填用默认值）
            public float MinDistance = 15f;
            public float MaxDistance = 38f;
            public float SpreadHalfAngle = 65f;
            // 贴地探针的起算高度：峡谷有台地，30 米不够时会被探到半山腰
            public float GroundProbeHeight = 30f;
            // 超过这个距离后允许在视野内出生；峡谷的扇形全在视野里，必须打开
            public float AllowInViewBeyond;
            // 猎物与玩家的最小距离：远狙图要让目标始终待在远处
            public float PreyMinStandoff;
            // 枪械有效射程：远狙图必须大于最大生成距离，否则子弹打在空气里
            public float GunRange = 220f;
            // 每 100 米距离额外加的分，0 = 不启用
            public int DistanceBonusPer100m;
            // 地形尺寸/网格分辨率：峡谷要装下 180 米外的目标和尽头岩壁
            public float TerrainSize = 360f;
            public int TerrainResolution = 128;
            // 留空用默认的丘陵高度；峡谷换成河床+台地+远壁
            public System.Func<float, float, float> HeightFunction;
            // 岩石散布范围与大小：峡谷的岩石是大块砂岩，不是林间小石子
            public float RockMinDist = 14f;
            public float RockMaxDist = 70f;
            public float RockMinScale = 0.8f;
            public float RockMaxScale = 1.8f;
            // 光源朝向，峡谷要用更低的太阳角压出岩壁阴影
            public Vector3 LightRotation = new Vector3(48f, -35f, 0f);
            public float LightIntensity = 1.15f;
            // 横风强度（每 100 米漂移米数，按距离平方放大）；留空 = 无风
            public float[] StageCrosswind;
            // 空中击杀额外加分，0 = 不启用
            public int AirKillBonus;
            // 飞行猎物的航路、速度与机动（鹰击长空）
            public float FlyingRadiusMin = 42f;
            public float FlyingRadiusMax = 58f;
            public float FlyingHeightMin = 7f;
            public float FlyingHeightMax = 12f;
            public float FlyingSpeed;
            public float FlyingWeave;
            // 按阶段提速/加大机动；留空 = 全场恒定
            public float[] FlyingSpeedPerStage;
            public float[] FlyingWeavePerStage;
            // 枪械手感：飞鸟图可以更快的射速
            public int MagazineSize = 5;
            public float ReloadTime = 1.4f;
            public float FireInterval = 0.5f;
            // 一枪毙命的额外加分，0 = 不启用（夜猎用）
            public int CleanKillBonus;
            // 地面猎物的游走速度覆写，0 = 用预制体自带值
            public float PreyWanderSpeed;
            // 机台上挂一支随枪转动的光柱（夜猎）
            public bool GunSpotlight;
            // 猎物眼睛反光（夜猎）
            public bool EyeGlow;
            // 环境底噪音量：夜猎要压得很低
            public float AmbientVolume = 0.28f;
            // 枪声惊吓半径与打空时的半径（沼泽图打空会惊群）
            public float GunshotNoiseRadius = 62f;
            public float MissAlarmRadius;
            public string MissMessage = "脱靶";
            // 受惊逃跑时长覆写，0 = 用预制体自带值
            public float PreyFleeDuration;
            // 近景植被（芦苇）的尺寸
            public float CoverMinScale = 0.9f;
            public float CoverMaxScale = 1.8f;
            // 近景植被只用这些预制体（留空 = 草+花混搭）；沼泽只要草不要花
            public string[] CoverPrefabs;
            // 地面材质的光泽度：沼泽的湿泥要有一点反光
            public float TerrainGlossiness = 0.05f;
            // 浅水沼泽：平地里铺一层半透明水面
            public bool ShallowWater;
            public float WaterLevel = 0.05f;
            // 雪原专用：留脚印
            public bool LeaveFootprints;
            // 按阶段推进的风雪与环境音（留空表示不变化）
            public float[] StageFogStart;
            public float[] StageFogEnd;
            public float[] StageAmbientVolume;
            public float[] StageAmbientPitch;
            // 本图允许的挑战类型（留空 = 三种经典挑战随机）
            public int[] ChallengeKinds;
        }

        static MapProfile current;

        static MapProfile ForestProfile() => new MapProfile
        {
            Id = "forest",
            ScenePath = "Assets/Scenes/HuntingGround.scene",
            DisplayName = "森林猎场",
            SkyTint = new Color(0.52f, 0.62f, 0.78f),
            SkyGround = new Color(0.34f, 0.37f, 0.28f),
            Fog = new Color(0.66f, 0.72f, 0.76f),
            LightColor = new Color(1f, 0.96f, 0.88f),
            AmbientSky = new Color(0.42f, 0.47f, 0.56f),
            AmbientEquator = new Color(0.33f, 0.35f, 0.3f),
            AmbientGround = new Color(0.14f, 0.13f, 0.11f),
            GrassBase = new Color(0.24f, 0.31f, 0.16f),
            GrassDark = new Color(0.19f, 0.24f, 0.13f),
            GrassLight = new Color(0.4f, 0.46f, 0.21f),
            TreeCount = 95, BushCount = 34, RockCount = 22, CoverCount = 160,
            TreeMinDist = 58f, TreeMaxDist = 150f,
            AmbientClipPath = "Assets/Free Pack/Forest 6 - Ice Forest.wav",
            PreyNames = new[] { "Prey_Deer", "Prey_Boar", "Prey_Owl", "Prey_BarnOwl", "Prey_Rabbit" },
            PreyWeights = new[] { 1f, 0.8f, 0.5f, 0.35f, 0.7f },
            MaxAlive = 5,
            RespawnDelay = 2f,
            HerdMode = false,
            RoundDuration = 90f
        };

        static MapProfile MigrationProfile() => new MapProfile
        {
            Id = "migration",
            ScenePath = "Assets/Scenes/HuntingGround_Migration.scene",
            DisplayName = "动物大迁徙",
            SkyTint = new Color(0.56f, 0.63f, 0.72f),
            SkyGround = new Color(0.52f, 0.46f, 0.3f),
            Fog = new Color(0.74f, 0.7f, 0.58f),
            LightColor = new Color(1f, 0.93f, 0.8f),
            AmbientSky = new Color(0.5f, 0.52f, 0.56f),
            AmbientEquator = new Color(0.45f, 0.42f, 0.32f),
            AmbientGround = new Color(0.22f, 0.19f, 0.13f),
            GrassBase = new Color(0.42f, 0.39f, 0.2f),
            GrassDark = new Color(0.3f, 0.28f, 0.14f),
            GrassLight = new Color(0.62f, 0.57f, 0.3f),
            // 稀树草原：树只留在地平线，中景留给兽群
            TreeCount = 22, BushCount = 8, RockCount = 16, CoverCount = 90,
            TreeMinDist = 75f, TreeMaxDist = 165f,
            AmbientClipPath = "Assets/Free Pack/Forest 6 - Ice Forest.wav",
            PreyNames = new[] { "Prey_Zebra", "Prey_Cow" },
            PreyWeights = new[] { 1f, 0.6f },
            MaxAlive = 24,
            RespawnDelay = 0.25f,
            HerdMode = true,
            RoundDuration = 120f
        };

        /// <summary>
        /// 雪原：冷调天光 + 白色地面 + 更近的雾，植被只留针叶林与岩石，
        /// 猎物换成驯鹿，野兔和雪鸮点缀。玩法与森林一致，靠氛围区分。
        /// </summary>
        static MapProfile SnowProfile() => new MapProfile
        {
            Id = "snowfield",
            ScenePath = "Assets/Scenes/HuntingGround_Snow.scene",
            DisplayName = "雪原猎场",
            SkyTint = new Color(0.72f, 0.79f, 0.87f),
            SkyGround = new Color(0.86f, 0.89f, 0.92f),
            Fog = new Color(0.82f, 0.87f, 0.92f),
            LightColor = new Color(1f, 0.98f, 0.94f),
            // 雪面反光很强，环境光的地面分量要比森林亮得多，否则暗部发黑
            AmbientSky = new Color(0.56f, 0.62f, 0.72f),
            AmbientEquator = new Color(0.6f, 0.64f, 0.7f),
            AmbientGround = new Color(0.68f, 0.72f, 0.78f),
            GrassBase = new Color(0.82f, 0.85f, 0.9f),
            GrassDark = new Color(0.74f, 0.79f, 0.86f),
            GrassLight = new Color(0.9f, 0.93f, 0.96f),
            GrassTint = new Color(0.008f, 0.012f, 0.024f),
            GrassNoiseStrength = 0.16f,
            FogStartDistance = 45f,
            FogEndDistance = 175f,
            AtmosphereThickness = 0.55f,
            SkyExposure = 1.12f,
            TreeFrost = 0.5f,
            // 针叶林更稀，中景留给驯鹿；雪面上不长花草，近景靠岩石堆
            TreeCount = 62, BushCount = 0, RockCount = 42, CoverCount = 0,
            TreeMinDist = 55f, TreeMaxDist = 150f,
            AmbientClipPath = "Assets/Free Pack/Forest 6 - Ice Forest.wav",
            PreyNames = new[] { "Prey_Reindeer", "Prey_Deer", "Prey_Rabbit", "Prey_Owl" },
            PreyWeights = new[] { 1f, 0.7f, 0.5f, 0.3f },
            // 雪原的节奏刻意慢：目标少、距离远、靠脚印找
            MaxAlive = 3,
            RespawnDelay = 2.5f,
            HerdMode = false,
            RoundDuration = 90f,
            MinDistance = 26f,
            MaxDistance = 68f,
            SpreadHalfAngle = 55f,
            LeaveFootprints = true,
            // 第 2 阶段起风雪压视野、环境音变响变尖
            StageFogStart = new[] { 45f, 26f, 18f },
            StageFogEnd = new[] { 175f, 120f, 90f },
            StageAmbientVolume = new[] { 0.28f, 0.4f, 0.5f },
            StageAmbientPitch = new[] { 1f, 1.15f, 1.3f },
            ChallengeKinds = new[] { 0, 3 }
        };

        /// <summary>
        /// 峡谷远狙：目标在 85~175 米外，体型只占几度视角，必须开镜；
        /// 横风会把子弹吹偏，弹着点标记随距离移动，玩家要同时判断距离与风。
        /// 地形是下切河谷——中间平缓、两翼台地、尽头岩壁，把视线收成一条长走廊。
        /// </summary>
        static MapProfile CanyonProfile() => new MapProfile
        {
            Id = "canyon",
            ScenePath = "Assets/Scenes/HuntingGround_Canyon.scene",
            DisplayName = "峡谷远狙",
            SkyTint = new Color(0.5f, 0.6f, 0.72f),
            SkyGround = new Color(0.72f, 0.62f, 0.46f),
            Fog = new Color(0.84f, 0.75f, 0.6f),
            LightColor = new Color(1f, 0.93f, 0.8f),
            AmbientSky = new Color(0.46f, 0.5f, 0.58f),
            AmbientEquator = new Color(0.5f, 0.44f, 0.35f),
            AmbientGround = new Color(0.3f, 0.24f, 0.18f),
            GrassBase = new Color(0.58f, 0.48f, 0.33f),
            GrassDark = new Color(0.48f, 0.39f, 0.27f),
            GrassLight = new Color(0.7f, 0.6f, 0.43f),
            GrassTint = new Color(0.04f, 0.03f, 0.018f),
            GrassNoiseStrength = 0.5f,
            GrassUvScale = 13f,
            UseTriplanarTerrain = true,
            // 风把尘土压成一层暖雾：远端岩壁要有"看不透"的层次，但 175 米的目标仍要能看清
            FogStartDistance = 120f,
            FogEndDistance = 380f,
            AtmosphereThickness = 1.12f,
            SkyExposure = 1.3f,
            LightRotation = new Vector3(38f, -42f, 0f),
            // 峡谷里没有树，靠大块砂岩和台地撑起体量
            TreeCount = 0, BushCount = 0, RockCount = 220, CoverCount = 0,
            RockMinDist = 20f, RockMaxDist = 165f,
            RockMinScale = 1.1f, RockMaxScale = 3.6f,
            AmbientClipPath = "Assets/Free Pack/Cavern Atmosphere - Loop.wav",
            PreyNames = new[] { "Prey_Reindeer", "Prey_Deer" },
            PreyWeights = new[] { 1f, 0.9f },
            // 场上目标少，逼玩家珍惜每一次开火
            MaxAlive = 3,
            RespawnDelay = 3.2f,
            HerdMode = false,
            RoundDuration = 75f,
            MinDistance = 85f,
            MaxDistance = 175f,
            SpreadHalfAngle = 18f,
            GroundProbeHeight = 90f,
            AllowInViewBeyond = 95f,
            PreyMinStandoff = 65f,
            GunRange = 320f,
            DistanceBonusPer100m = 130,
            TerrainSize = 620f,
            TerrainResolution = 240,
            HeightFunction = CanyonHeightAt,
            // 每阶段风更大；数值是"100 米处的横向漂移"，越远按平方放大
            StageCrosswind = new[] { 1.6f, 2.2f, 2.8f },
            ChallengeKinds = new[] { 0, 2, 3 }
        };

        /// <summary>
        /// 下切河谷的高度：机位与河床平坦，两翼抬成台地，尽头一道岩壁封闭视线。
        /// 台地与岩壁都用平滑插值，网格分辨率下不会出现刀锋一样的折线。
        /// </summary>
        static float CanyonHeightAt(float x, float z)
        {
            float ax = Mathf.Abs(x);

            // 谷壁要"陡"才有峡谷感：40 米外开始抬升，95 米处就是几十米的台地
            float terrace = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(40f, 95f, ax));
            float ridge = Mathf.PerlinNoise((x + 640f) * 0.013f, (z + 640f) * 0.013f);
            float detail = Mathf.PerlinNoise((x + 640f) * 0.05f, (z + 640f) * 0.05f);
            // 二层台地：主壁之下再垫一层矮台阶，侧影不会是一条平滑的拱形
            float lowerBench = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34f, 62f, ax));
            float height = terrace * (28f + ridge * 30f + detail * 4f) + lowerBench * 5f;

            // 尽头峡谷壁：把视线收在 200 米外，远景不空
            float farWall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(195f, 265f, z));
            height += farWall * (52f + ridge * 26f);

            // 谷底必须足够平：猎物只有 1.5 米高，河床上一道 2 米的起伏
            // 就能在百米外整只挡住，远狙玩法会变成"等它走出土包"
            float floorMask = Mathf.InverseLerp(32f, 62f, ax);
            height += (detail - 0.5f) * Mathf.Lerp(1f, 3.4f, floorMask);

            float distance = Mathf.Sqrt(x * x + z * z);
            float flatten = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(14f, 48f, distance));
            return height * flatten;
        }

        /// <summary>
        /// 鹰击长空：全部目标都是飞鸟，航路高、速度快、还会横向蛇形。
        /// 玩家必须预判提前量；每推进一个阶段，全场鸟一起提速、机动更急。
        /// 黄昏逆光让鸟的轮廓更清楚，也是这张图的记忆点。
        /// </summary>
        static MapProfile SkyProfile() => new MapProfile
        {
            Id = "skyhunt",
            ScenePath = "Assets/Scenes/HuntingGround_Sky.scene",
            DisplayName = "鹰击长空",
            SkyTint = new Color(0.46f, 0.56f, 0.7f),
            SkyGround = new Color(0.55f, 0.42f, 0.32f),
            Fog = new Color(0.75f, 0.66f, 0.56f),
            LightColor = new Color(1f, 0.78f, 0.55f),
            LightIntensity = 1.6f,
            LightRotation = new Vector3(22f, -50f, 0f),
            AmbientSky = new Color(0.42f, 0.45f, 0.55f),
            AmbientEquator = new Color(0.48f, 0.42f, 0.34f),
            AmbientGround = new Color(0.28f, 0.24f, 0.2f),
            GrassBase = new Color(0.4f, 0.36f, 0.2f),
            GrassDark = new Color(0.3f, 0.26f, 0.15f),
            GrassLight = new Color(0.56f, 0.48f, 0.26f),
            GrassTint = new Color(0.05f, 0.035f, 0.015f),
            GrassNoiseStrength = 0.55f,
            FogStartDistance = 110f,
            FogEndDistance = 420f,
            AtmosphereThickness = 1.3f,
            SkyExposure = 1.25f,
            TreeCount = 42, BushCount = 18, RockCount = 26, CoverCount = 30,
            TreeMinDist = 55f, TreeMaxDist = 150f,
            // 黄昏的植被压成暗橄榄色，绿色的树会破坏逆光氛围
            FoliageTint = new Color(0.2f, 0.19f, 0.14f),
            FoliageTintStrength = 0.62f,
            AmbientClipPath = "Assets/Free Pack/Forest 6 - Ice Forest.wav",
            PreyNames = new[] { "Prey_Owl", "Prey_BarnOwl" },
            PreyWeights = new[] { 1f, 0.75f },
            // 天空要一直有鸟：上限高、补充几乎没有间隔
            MaxAlive = 6,
            RespawnDelay = 0.35f,
            HerdMode = false,
            RoundDuration = 50f,
            FlyingRadiusMin = 44f,
            FlyingRadiusMax = 68f,
            FlyingHeightMin = 9f,
            FlyingHeightMax = 19f,
            FlyingSpeed = 14f,
            FlyingWeave = 1.2f,
            FlyingSpeedPerStage = new[] { 14f, 17f, 20f },
            FlyingWeavePerStage = new[] { 1.2f, 2.2f, 3.2f },
            AirKillBonus = 80,
            // 飞鸟一枪就落，稍微加快射速，让"追着一个打空再补"不至于卡节奏
            FireInterval = 0.42f,
            ReloadTime = 1.2f,
            ChallengeKinds = new[] { 0, 1, 2, 3 }
        };

        /// <summary>
        /// 夜猎林场：几乎无环境光，猎物只剩轮廓与眼睛反光。
        /// 机台带一支随枪转动的窄光柱，扫到才看得清；节奏刻意慢，单只价值高。
        /// </summary>
        static MapProfile NightProfile() => new MapProfile
        {
            Id = "nighthunt",
            ScenePath = "Assets/Scenes/HuntingGround_Night.scene",
            DisplayName = "夜猎林场",
            SkyTint = new Color(0.1f, 0.14f, 0.26f),
            SkyGround = new Color(0.04f, 0.05f, 0.07f),
            Fog = new Color(0.05f, 0.07f, 0.11f),
            LightColor = new Color(0.55f, 0.66f, 0.92f),
            LightIntensity = 0.3f,
            LightRotation = new Vector3(42f, 150f, 0f),
            AmbientSky = new Color(0.05f, 0.07f, 0.12f),
            AmbientEquator = new Color(0.04f, 0.05f, 0.08f),
            AmbientGround = new Color(0.025f, 0.03f, 0.045f),
            GrassBase = new Color(0.09f, 0.12f, 0.11f),
            GrassDark = new Color(0.06f, 0.09f, 0.08f),
            GrassLight = new Color(0.14f, 0.18f, 0.15f),
            GrassTint = new Color(0.01f, 0.015f, 0.02f),
            GrassNoiseStrength = 0.45f,
            // 只能看清光柱里和近处的东西：雾压得比其它图近得多
            FogStartDistance = 26f,
            FogEndDistance = 150f,
            AtmosphereThickness = 0.55f,
            SkyExposure = 0.45f,
            TreeCount = 110, BushCount = 26, RockCount = 18, CoverCount = 30,
            TreeMinDist = 38f, TreeMaxDist = 140f,
            // 夜间植被整体压到近黑：光柱扫过时只留形体，不会出现荧光绿的花草
            FoliageTint = new Color(0.07f, 0.09f, 0.07f),
            FoliageTintStrength = 0.8f,
            AmbientClipPath = "Assets/Free Pack/Forest 6 - Ice Forest.wav",
            AmbientVolume = 0.12f,
            PreyNames = new[] { "Prey_Deer", "Prey_Boar", "Prey_Rabbit" },
            PreyWeights = new[] { 1f, 0.6f, 0.45f },
            // 目标少、补充慢：打空一枪要重新找
            MaxAlive = 3,
            RespawnDelay = 4f,
            HerdMode = false,
            RoundDuration = 90f,
            MinDistance = 26f,
            MaxDistance = 70f,
            // 夜里的扇形不能太窄：超宽屏的水平视野比 16:9 宽得多，
            // 扇形落在视野里就永远刷不出猎物；40m 外允许直接出现，反正雾里看不清
            AllowInViewBeyond = 40f,
            SpreadHalfAngle = 62f,
            PreyWanderSpeed = 0.85f,
            CleanKillBonus = 120,
            GunSpotlight = true,
            EyeGlow = true,
            ChallengeKinds = new[] { 0, 2, 3 }
        };

        /// <summary>
        /// 沼泽急猎：浓雾只给十几米视野，猎物在近处突然出现。
        /// 打空一枪的惊吓半径远大于命中，附近整群会立刻四散，等几秒才回来，
        /// 所以节奏是"等一个干净窗口，一枪解决"，而不是对着雾乱扫。
        /// </summary>
        static MapProfile SwampProfile() => new MapProfile
        {
            Id = "swamp",
            ScenePath = "Assets/Scenes/HuntingGround_Swamp.scene",
            DisplayName = "沼泽急猎",
            SkyTint = new Color(0.52f, 0.56f, 0.55f),
            SkyGround = new Color(0.3f, 0.32f, 0.28f),
            Fog = new Color(0.5f, 0.54f, 0.5f),
            LightColor = new Color(0.88f, 0.9f, 0.84f),
            LightIntensity = 0.85f,
            LightRotation = new Vector3(58f, -28f, 0f),
            AmbientSky = new Color(0.3f, 0.34f, 0.33f),
            AmbientEquator = new Color(0.28f, 0.3f, 0.27f),
            AmbientGround = new Color(0.12f, 0.13f, 0.12f),
            GrassBase = new Color(0.17f, 0.19f, 0.15f),
            GrassDark = new Color(0.11f, 0.13f, 0.1f),
            GrassLight = new Color(0.26f, 0.29f, 0.2f),
            GrassTint = new Color(0.015f, 0.025f, 0.015f),
            GrassNoiseStrength = 0.5f,
            // 湿泥要有一点反光，才不像干燥草地
            TerrainGlossiness = 0.3f,
            // 浓雾：十米刚好看清轮廓，五十米外只剩灰绿色
            FogStartDistance = 10f,
            FogEndDistance = 55f,
            AtmosphereThickness = 1.1f,
            SkyExposure = 0.9f,
            TreeCount = 18, BushCount = 8, RockCount = 12, CoverCount = 400,
            TreeMinDist = 45f, TreeMaxDist = 120f,
            // 近景只留草，拉高成芦苇；花在沼泽里太跳
            CoverPrefabs = new[] { "Grass_01", "Grass_02" },
            CoverMinScale = 1.4f, CoverMaxScale = 3f,
            FoliageTint = new Color(0.14f, 0.16f, 0.11f),
            FoliageTintStrength = 0.45f,
            AmbientClipPath = "Assets/Free Pack/Forest 6 - Ice Forest.wav",
            AmbientVolume = 0.18f,
            PreyNames = new[] { "Prey_Boar", "Prey_Deer", "Prey_Rabbit" },
            PreyWeights = new[] { 1f, 0.7f, 0.6f },
            MaxAlive = 4,
            RespawnDelay = 2.5f,
            HerdMode = false,
            RoundDuration = 70f,
            MinDistance = 12f,
            MaxDistance = 38f,
            SpreadHalfAngle = 70f,
            PreyMinStandoff = 8f,
            PreyWanderSpeed = 1.2f,
            PreyFleeDuration = 3.2f,
            // 命中只惊动近处，打空则整片滩涂炸锅
            GunshotNoiseRadius = 34f,
            MissAlarmRadius = 62f,
            MissMessage = "惊群了！",
            ShallowWater = true,
            WaterLevel = 0.12f,
            HeightFunction = SwampHeightAt,
            ChallengeKinds = new[] { 0, 1, 2, 3 }
        };

        /// <summary>沼泽地貌：主体接近水平，只留浅坑与泥包；远处抬成堤岸挡住水面边界。</summary>
        static float SwampHeightAt(float x, float z)
        {
            float ripple = Mathf.PerlinNoise((x + 520f) * 0.06f, (z + 520f) * 0.06f) - 0.5f;
            float broad = Mathf.PerlinNoise((x + 520f) * 0.014f, (z + 520f) * 0.014f) - 0.5f;
            float height = ripple * 0.3f + broad * 1.1f;

            float distance = Mathf.Sqrt(x * x + z * z);
            height += Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(90f, 150f, distance)) * 7f;
            return height;
        }

        [MenuItem("Tools/Shoot/搭建打猎场景（森林）", priority = 0)]
        public static void BuildForestMap() => Build(ForestProfile());

        [MenuItem("Tools/Shoot/搭建打猎场景（大迁徙）", priority = 1)]
        public static void BuildMigrationMap() => Build(MigrationProfile());

        [MenuItem("Tools/Shoot/搭建打猎场景（雪原）", priority = 2)]
        public static void BuildSnowMap() => Build(SnowProfile());

        [MenuItem("Tools/Shoot/搭建打猎场景（峡谷远狙）", priority = 3)]
        public static void BuildCanyonMap() => Build(CanyonProfile());

        [MenuItem("Tools/Shoot/搭建打猎场景（鹰击长空）", priority = 4)]
        public static void BuildSkyHuntMap() => Build(SkyProfile());

        [MenuItem("Tools/Shoot/搭建打猎场景（夜猎）", priority = 5)]
        public static void BuildNightMap() => Build(NightProfile());

        [MenuItem("Tools/Shoot/搭建打猎场景（沼泽急猎）", priority = 6)]
        public static void BuildSwampMap() => Build(SwampProfile());

        public static void Build(MapProfile profile)
        {
            current = profile;
            EnsureFolder(PrefabFolder);
            EnsureFolder(MaterialFolder);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 猎物整体放大，配合更近的生成距离，保证远距离也看得清、好命中
            const float preyScale = 1.35f;

            var deerPrefab = CreateRealPreyPrefab("Prey_Deer", "野鹿", 150, 100f, DeerModelPath,
                new Vector3(0f, 1.42f, 0.95f) * preyScale, 0.28f * preyScale,
                new Vector3(0f, 0.62f, -0.2f) * preyScale, new Vector3(0.62f, 1.24f, 1.4f) * preyScale,
                preyScale, false, DeerControllerPath);

            var boarPrefab = CreateRealPreyPrefab("Prey_Boar", "野猪", 120, 150f, BoarModelPath,
                new Vector3(0f, 0.62f, 0.62f) * preyScale, 0.24f * preyScale,
                new Vector3(0f, 0.35f, -0.25f) * preyScale, new Vector3(0.7f, 0.7f, 1.2f) * preyScale,
                preyScale, true);

            BuildFarmPrey();
            BuildOwlPrey();
            BuildBarnOwlPrey();
            BuildRabbitPrey();
            BuildReindeerPrey();

            BuildSky();
            BuildLighting();
            BuildTerrain();
            BuildForest();
            if (profile.ShallowWater)
                BuildShallowWater(profile.WaterLevel);
            BuildAmbientAudio();
            var gunRig = BuildGunRig(out var turret, out var spawnOrigin, out var aimCamera);
            SetFloat(turret, "range", profile.GunRange);
            SetInt(turret, "magazineSize", profile.MagazineSize);
            SetFloat(turret, "reloadTime", profile.ReloadTime);
            SetFloat(turret, "fireInterval", profile.FireInterval);
            SetFloat(turret, "gunshotNoiseRadius", profile.GunshotNoiseRadius);
            SetFloat(turret, "missAlarmRadius", profile.MissAlarmRadius);

            bool hasWind = profile.StageCrosswind != null && profile.StageCrosswind.Length > 0;
            var hud = BuildHud(aimCamera, hasWind);

            var preyPrefabs = new System.Collections.Generic.List<GameObject>();
            var preyWeights = new System.Collections.Generic.List<float>();
            for (int i = 0; i < profile.PreyNames.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    PrefabFolder + "/" + profile.PreyNames[i] + ".prefab");
                if (prefab == null)
                {
                    Debug.LogWarning("[HuntingGroundBuilder] 缺少猎物预制体: " + profile.PreyNames[i]);
                    continue;
                }
                preyPrefabs.Add(prefab);
                preyWeights.Add(profile.PreyWeights != null && i < profile.PreyWeights.Length
                    ? profile.PreyWeights[i] : 1f);
            }

            var spawner = BuildSpawner(spawnOrigin, aimCamera,
                preyPrefabs.ToArray(), preyWeights.ToArray(), profile);
            EnsureEventSystem();

            var gameObject = new GameObject("GameManager");
            var manager = gameObject.AddComponent<GameManager>();
            SetReference(manager, "gun", turret);
            SetReference(manager, "spawner", spawner);
            SetReference(manager, "hud", hud);
            SetFloat(manager, "roundDuration", profile.RoundDuration);
            // 结算记录星级/最高分要靠它找到对应地图
            SetString(manager, "mapId", profile.Id);
            SetInt(manager, "distanceBonusPer100m", profile.DistanceBonusPer100m);
            SetInt(manager, "airKillBonus", profile.AirKillBonus);
            SetInt(manager, "cleanKillBonus", profile.CleanKillBonus);
            SetString(manager, "missMessage", profile.MissMessage);

            if (hasWind)
                BuildWindSystem(manager, hud, turret, profile);

            if (profile.EyeGlow)
                BuildNightDirector();

            if (profile.FlyingSpeedPerStage != null && profile.FlyingSpeedPerStage.Length > 0)
                BuildFlightDirector(manager, spawner, profile);

            if (profile.ChallengeKinds != null && profile.ChallengeKinds.Length > 0)
            {
                var so = new SerializedObject(manager);
                var kinds = so.FindProperty("challengeKinds");
                kinds.arraySize = profile.ChallengeKinds.Length;
                for (int i = 0; i < profile.ChallengeKinds.Length; i++)
                    kinds.GetArrayElementAtIndex(i).intValue = profile.ChallengeKinds[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            if (profile.LeaveFootprints)
                BuildFootprintSystem();

            if (profile.StageFogStart != null && profile.StageFogStart.Length > 0)
                BuildStageWeather(manager, profile);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, profile.ScenePath);
            AddSceneToBuildSettings(profile.ScenePath, false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = gunRig;
            Debug.Log("[HuntingGroundBuilder] 场景已生成: " + profile.ScenePath
                + "（" + profile.DisplayName + "）");
        }

        /// <summary>雪原的脚印系统：池化成 220 个贴地 quad，材质用 Sprites/Default 便于按个体淡出。</summary>
        static void BuildFootprintSystem()
        {
            var existing = Object.FindObjectOfType<Shoot.Gameplay.FootprintSystem>();
            if (existing != null)
                return;

            string materialPath = $"{MaterialFolder}/M_Footprint.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                var texture = AssetDatabase.LoadAssetAtPath<Texture>("Assets/Textures/Footprint.png");
                material = new Material(Shader.Find("Sprites/Default"));
                material.mainTexture = texture;
                material.color = Color.white;
                AssetDatabase.CreateAsset(material, materialPath);
            }

            var go = new GameObject("Footprints");
            var system = go.AddComponent<Shoot.Gameplay.FootprintSystem>();
            SetReference(system, "footprintMaterial", material);
        }

        /// <summary>按阶段收紧雾、抬高环境音：给出"风雪逼近"的压迫感。</summary>
        static void BuildStageWeather(GameManager manager, MapProfile profile)
        {
            var ambient = GameObject.Find("AmbientAudio");
            var go = new GameObject("StageWeather");
            var weather = go.AddComponent<Shoot.Gameplay.StageWeather>();
            SetReference(weather, "manager", manager);
            if (ambient != null)
                SetReference(weather, "ambientSource", ambient.GetComponent<AudioSource>());

            var so = new SerializedObject(weather);
            void Fill(string property, float[] values)
            {
                if (values == null) return;
                var array = so.FindProperty(property);
                array.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    array.GetArrayElementAtIndex(i).floatValue = values[i];
            }

            Fill("fogStartPerStage", profile.StageFogStart);
            Fill("fogEndPerStage", profile.StageFogEnd);
            Fill("ambientVolumePerStage", profile.StageAmbientVolume);
            Fill("ambientPitchPerStage", profile.StageAmbientPitch);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 夜猎：给场上每只猎物补眼睛反光。材质单独生成资源，
        /// 保证 WebGL 构建时 shader 不会被剔除。
        /// </summary>
        static void BuildNightDirector()
        {
            var material = CreateEyeGlowMaterial();

            var go = new GameObject("NightDirector");
            var director = go.AddComponent<Shoot.Gameplay.NightDirector>();
            SetReference(director, "eyeMaterial", material);
            // 0.34 米在 60 米外只有一两个像素，放大到 0.46 才稳定可见
            SetFloat(director, "eyeSize", 0.46f);
        }

        /// <summary>眼睛反光用的柔边圆点材质：加色小面片，夜里就是两点稳定的亮光。</summary>
        static Material CreateEyeGlowMaterial()
        {
            string texturePath = $"{MaterialFolder}/T_EyeGlow.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

            if (texture == null)
            {
                const int size = 32;
                var generated = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        // 中心实、边缘软：远看是一个点，近看是一团光晕
                        float alpha = Mathf.Clamp01(1.15f - distance);
                        alpha *= alpha;
                        generated.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }

                generated.Apply();
                if (File.Exists(texturePath))
                    AssetDatabase.DeleteAsset(texturePath);

                File.WriteAllBytes(texturePath, generated.EncodeToPNG());
                Object.DestroyImmediate(generated);
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);

                var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                if (importer != null)
                {
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }

                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }

            string materialPath = $"{MaterialFolder}/M_EyeGlow.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(materialPath) != null)
                AssetDatabase.DeleteAsset(materialPath);

            var material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
            material.color = Color.white;
            AssetDatabase.CreateAsset(material, materialPath);
            return material;
        }

        /// <summary>
        /// 夜猎的机台光柱：挂在 pitch 枢轴下，随枪一起转。
        /// 只照近景，不投影（省性能），给玩家一个"扫过去看看"的操作。
        /// </summary>
        static void BuildGunSpotlight(Transform pitch)
        {
            var lamp = new GameObject("GunSpotlight");
            lamp.transform.SetParent(pitch, false);
            lamp.transform.localPosition = new Vector3(0.08f, -0.02f, 0.16f);

            var light = lamp.AddComponent<Light>();
            light.type = LightType.Spot;
            light.spotAngle = 46f;
            light.innerSpotAngle = 22f;
            light.range = 90f;
            light.intensity = 2.6f;
            light.color = new Color(1f, 0.94f, 0.82f);
            light.shadows = LightShadows.None;
        }

        /// <summary>
        /// 鹰击长空的阶段导演：把各阶段的飞行速度与蛇形幅度写进 FlightDirector。
        /// 空中已有鸟与新刷出的鸟会一起变快，阶段推进是"整片天变急"。
        /// </summary>
        static void BuildFlightDirector(GameManager manager, PreySpawner spawner, MapProfile profile)
        {
            var go = new GameObject("FlightDirector");
            var director = go.AddComponent<Shoot.Gameplay.FlightDirector>();
            SetReference(director, "manager", manager);
            SetReference(director, "spawner", spawner);

            var serialized = new SerializedObject(director);
            void Fill(string property, float[] values)
            {
                if (values == null)
                    return;

                var array = serialized.FindProperty(property);
                if (array == null)
                    return;

                array.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                    array.GetArrayElementAtIndex(i).floatValue = values[i];
            }

            Fill("speedPerStage", profile.FlyingSpeedPerStage);
            Fill("weavePerStage", profile.FlyingWeavePerStage);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// 峡谷的横风：把风偏数组写进 WindSystem，并生成一层横穿谷底的尘埃。
        /// 尘埃不只是装饰——风向变化时它的运动方向会变，玩家不看 HUD 也能感到风。
        /// </summary>
        static void BuildWindSystem(GameManager manager, HudController hud,
            GunTurretController turret, MapProfile profile)
        {
            var go = new GameObject("WindSystem");
            var wind = go.AddComponent<Shoot.Gameplay.WindSystem>();
            SetReference(wind, "gun", turret);
            SetReference(wind, "hud", hud);
            SetReference(wind, "manager", manager);
            SetReference(turret, "wind", wind);
            SetFloat(wind, "defaultAimDistance", (profile.MinDistance + profile.MaxDistance) * 0.5f);

            var serialized = new SerializedObject(wind);
            var drift = serialized.FindProperty("driftPer100mByStage");
            if (drift != null)
            {
                drift.arraySize = profile.StageCrosswind.Length;
                for (int i = 0; i < profile.StageCrosswind.Length; i++)
                    drift.GetArrayElementAtIndex(i).floatValue = profile.StageCrosswind[i];
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var dustObject = new GameObject("WindDust");
            dustObject.transform.SetParent(go.transform, false);
            // 盖住整条谷底，但不要贴着镜头：近景大颗粒会糊住画面
            dustObject.transform.position = new Vector3(0f, 12f, 95f);

            var particles = dustObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(2f, 5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.88f, 0.79f, 0.6f, 0.14f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 260;

            var emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 18f;

            var shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(330f, 10f, 230f);

            // 速度由 WindSystem 按阶段改写，这里先给一个初值
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(5f);

            var renderer = dustObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = CreateDustMaterial();

            SetReference(wind, "dust", particles);
            particles.Play();
        }

        /// <summary>尘埃用的柔边圆点：运行时程序化生成，跟命中粒子一样不依赖外部贴图。</summary>
        static Material CreateDustMaterial()
        {
            string texturePath = $"{MaterialFolder}/T_WindDust.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

            if (texture == null)
            {
                const int size = 32;
                var generated = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f;
                        float dy = (y + 0.5f) / size * 2f - 1f;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = Mathf.Clamp01(1f - distance);
                        alpha *= alpha;
                        generated.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }

                generated.Apply();
                if (File.Exists(texturePath))
                    AssetDatabase.DeleteAsset(texturePath);

                File.WriteAllBytes(texturePath, generated.EncodeToPNG());
                Object.DestroyImmediate(generated);
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);

                var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                if (importer != null)
                {
                    importer.alphaIsTransparency = true;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }

                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }

            string materialPath = $"{MaterialFolder}/M_WindDust.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(materialPath) != null)
                AssetDatabase.DeleteAsset(materialPath);

            var material = new Material(Shader.Find("Sprites/Default")) { mainTexture = texture };
            material.color = Color.white;
            AssetDatabase.CreateAsset(material, materialPath);
            return material;
        }

        /// <summary>
        /// 试枪靶场：一排靶子 + 弹着点标记 + 现场可调的灵敏度/方向。
        /// 鼠标瞄准下射线严格沿相机正前方，弹着点必然在准星上，
        /// 所以这里要验证的是"手感与方向"，不存在可调的枪口偏移。
        /// </summary>
        [MenuItem("Tools/Shoot/搭建试枪靶场", priority = 7)]
        public static void BuildPracticeRange()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildSky();
            BuildLighting();

            // 地面与挡弹墙
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "RangeGround";
            ground.transform.position = new Vector3(0f, -0.25f, 25f);
            ground.transform.localScale = new Vector3(60f, 0.5f, 70f);
            ApplyColor(ground, new Color(0.3f, 0.34f, 0.24f), "RangeGround");

            var backstop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backstop.name = "Backstop";
            backstop.transform.position = new Vector3(0f, 3.5f, 34f);
            backstop.transform.localScale = new Vector3(26f, 7f, 0.8f);
            ApplyColor(backstop, new Color(0.36f, 0.32f, 0.26f), "RangeBackstop");

            var gunRig = BuildGunRig(out var turret, out _, out var aimCamera);
            SetInt(turret, "magazineSize", 999);
            SetFloat(turret, "reloadTime", 0.05f);

            // 靶场用 Tab 切换设置模式，Esc 交给它处理，避免输入组件自己解锁光标后状态错乱
            var mouseInput = gunRig.GetComponentInChildren<MouseShootInput>();
            if (mouseInput != null)
                SetBool(mouseInput, "allowEscapeRelease", false);


            var markerRoot = new GameObject("ImpactMarkers");

            // 灵敏度评估用的随机出靶：红色小球，由控制器每次重定位
            var flickTarget = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flickTarget.name = "FlickTarget";
            flickTarget.transform.localScale = Vector3.one * 0.7f;
            // 保留碰撞体：射线必须被球挡住，才能判出"打中"还是"打空"
            ApplyColor(flickTarget, new Color(0.85f, 0.18f, 0.14f), "FlickTarget");
            flickTarget.SetActive(false);

            // 简易靶场 HUD
            var canvasObject = new GameObject("RangeHUD",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = aimCamera;
            canvas.planeDistance = 2f;
            canvas.sortingOrder = 10;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            BuildCrosshair(canvasObject.transform);

            var center = new Vector2(0.5f, 0.5f);

            var readoutText = CreateText(canvasObject.transform, "Readout", "瞄准靶心开枪",
                center, center, center, new Vector2(0f, 455f), new Vector2(1600f, 110f), 34f,
                TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.7f));

            var hintText = CreateText(canvasObject.transform, "Hint", "射击红色气球",
                center, center, center, new Vector2(0f, 350f), new Vector2(1600f, 96f), 34f,
                TextAlignmentOptions.Center, new Color(1f, 0.92f, 0.55f));

            // 设置行：校准期间整行隐藏，按 Tab 才出现（信息不干扰当前步骤）
            var controlRowObject = new GameObject("ControlRow", typeof(RectTransform));
            var controlRowRect = controlRowObject.GetComponent<RectTransform>();
            controlRowRect.SetParent(canvasObject.transform, false);
            controlRowRect.anchorMin = Vector2.zero;
            controlRowRect.anchorMax = Vector2.one;
            controlRowRect.offsetMin = Vector2.zero;
            controlRowRect.offsetMax = Vector2.zero;

            CreateText(controlRowRect, "SensitivityLabel", "灵敏度  5 / 10",
                center, center, center, new Vector2(-40f, 310f), new Vector2(520f, 52f), 28f,
                TextAlignmentOptions.Center, new Color(0.86f, 0.88f, 0.84f));

            var rangeButtonColor = new Color(0.28f, 0.34f, 0.4f, 0.95f);
            CreateSmallButton(controlRowRect, "SensitivitySlower", "－",
                new Vector2(-320f, 310f), new Vector2(80f, 52f), rangeButtonColor);
            CreateSmallButton(controlRowRect, "SensitivityFaster", "＋",
                new Vector2(240f, 310f), new Vector2(80f, 52f), rangeButtonColor);
            CreateSmallButton(controlRowRect, "InvertXButton", "左右 正常",
                new Vector2(-300f, 245f), new Vector2(190f, 52f), rangeButtonColor);
            CreateSmallButton(controlRowRect, "InvertYButton", "上下 正常",
                new Vector2(-80f, 245f), new Vector2(190f, 52f), rangeButtonColor);

            // 结果面板：默认隐藏，8 组测完由控制器弹出
            var panelObject = new GameObject("ResultPanel", typeof(RectTransform), typeof(Image));
            var panelRect = panelObject.GetComponent<RectTransform>();
            panelRect.SetParent(canvasObject.transform, false);
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            panelObject.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);

            CreateText(panelRect, "PanelTitle", "校准结果",
                center, center, center, new Vector2(0f, 210f), new Vector2(900f, 90f), 60f,
                TextAlignmentOptions.Center, new Color(1f, 0.88f, 0.6f));

            var resultStats = CreateText(panelRect, "ResultStats", string.Empty,
                center, center, center, new Vector2(0f, 90f), new Vector2(1500f, 70f), 36f,
                TextAlignmentOptions.Center, new Color(0.92f, 0.94f, 0.9f));

            var resultVerdict = CreateText(panelRect, "ResultVerdict", string.Empty,
                center, center, center, new Vector2(0f, -20f), new Vector2(1500f, 90f), 46f,
                TextAlignmentOptions.Center, new Color(0.75f, 1f, 0.75f));

            var tuneButton = CreateSmallButton(panelRect, "TuneButton", "调整参数",
                new Vector2(-560f, -200f), new Vector2(240f, 84f), rangeButtonColor);
            var panelApplyButton = CreateSmallButton(panelRect, "PanelApplyButton", "采用建议",
                new Vector2(-290f, -200f), new Vector2(240f, 84f), rangeButtonColor);
            var continueButton = CreateSmallButton(panelRect, "ContinueButton", "继续校准",
                new Vector2(-20f, -200f), new Vector2(240f, 84f), rangeButtonColor);
            // 主行动用橙色，与"推荐下一步"的配色约定一致
            var backToMapButton = CreateSmallButton(panelRect, "BackToMapButton", "返回地图",
                new Vector2(320f, -200f), new Vector2(320f, 88f),
                new Color(0.78f, 0.42f, 0.16f, 0.95f));
            panelObject.SetActive(false);

            var rangeController = canvasObject.AddComponent<PracticeRangeController>();
            SetReference(rangeController, "gun", turret);
            SetReference(rangeController, "markerRoot", markerRoot.transform);
            SetReference(rangeController, "flickTarget", flickTarget.transform);
            SetReference(rangeController, "readoutText", readoutText);
            SetReference(rangeController, "hintText", hintText);
            SetReference(rangeController, "resultPanel", panelObject);
            SetReference(rangeController, "resultStatsText", resultStats);
            SetReference(rangeController, "resultVerdictText", resultVerdict);
            SetReference(rangeController, "continueButton", continueButton);
            SetReference(rangeController, "backToMapButton", backToMapButton);
            SetReference(rangeController, "panelApplyButton", panelApplyButton);
            SetReference(rangeController, "controlRow", controlRowObject);
            SetReference(rangeController, "tuneButton", tuneButton);
            SetReference(rangeController, "hitClip",
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Free Pack/Laser Impact Light_6.wav"));
            SetReference(rangeController, "missClip",
                AssetDatabase.LoadAssetAtPath<AudioClip>(ImpactClipPath));

            // 灵敏度/反转按钮由面板按名字查找并挂事件
            canvasObject.AddComponent<GunCalibrationPanel>();

            EnsureEventSystem();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/PracticeRange.scene");
            AddSceneToBuildSettings("Assets/Scenes/PracticeRange.scene", false);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HuntingGroundBuilder] 试枪靶场已生成");
        }

        /// <summary>
        /// 地图选择界面：卡片在运行时按 MapCatalog 克隆模板生成，3 列 × 2 行分页。
        /// 加地图只需要改目录，界面自动多卡并自动翻页。
        /// </summary>
        [MenuItem("Tools/Shoot/搭建地图选择界面", priority = 8)]
        public static void BuildMapSelectScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 纯 UI 场景也要有相机，否则 Game 视图会盖一层 "No cameras rendering"
            var cameraObject = new GameObject("MenuCamera", typeof(Camera));
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.08f, 0.09f);
            camera.cullingMask = 0;
            camera.depth = -1;
            cameraObject.tag = "MainCamera";
            cameraObject.AddComponent<AudioListener>();

            var canvasObject = new GameObject("Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            var backRect = background.GetComponent<RectTransform>();
            backRect.SetParent(canvasObject.transform, false);
            backRect.anchorMin = Vector2.zero;
            backRect.anchorMax = Vector2.one;
            backRect.offsetMin = Vector2.zero;
            backRect.offsetMax = Vector2.zero;
            background.GetComponent<Image>().color = new Color(0.07f, 0.08f, 0.09f, 1f);

            var center = new Vector2(0.5f, 0.5f);

            CreateText(canvasObject.transform, "Title", "选择猎场",
                center, center, center, new Vector2(0f, 428f), new Vector2(1200f, 100f), 64f,
                TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.72f));

            var totalStars = CreateText(canvasObject.transform, "TotalStars", string.Empty,
                center, center, center, new Vector2(0f, 356f), new Vector2(1200f, 46f), 30f,
                TextAlignmentOptions.Center, new Color(1f, 0.84f, 0.3f));

            // 靶场是工具不是内容：挪到右上角，别和分页抢中间的位置
            CreateSmallButton(canvasObject.transform, "PracticeRangeButton", "靶场调试",
                new Vector2(760f, 470f), new Vector2(200f, 52f),
                new Color(0.2f, 0.23f, 0.26f, 0.9f));

            CreateText(canvasObject.transform, "Rules",
                "每局按阶段限时，击倒指定数量即可进入下一阶段；爆头一击必杀，打身体需要多枪",
                center, center, center, new Vector2(0f, -470f), new Vector2(1600f, 34f), 20f,
                TextAlignmentOptions.Center, new Color(0.6f, 0.64f, 0.6f));

            var gridObject = new GameObject("CardGrid", typeof(RectTransform));
            var gridRect = gridObject.GetComponent<RectTransform>();
            gridRect.SetParent(canvasObject.transform, false);
            gridRect.anchorMin = center;
            gridRect.anchorMax = center;
            gridRect.pivot = center;
            gridRect.anchoredPosition = new Vector2(0f, -22f);
            gridRect.sizeDelta = new Vector2(1760f, 660f);

            // 卡片在运行时按 MapCatalog 克隆，这里只留一份模板
            var cardTemplate = BuildCardTemplate(canvasObject.transform);

            CreateSmallButton(canvasObject.transform, "PrevPageButton", "◀",
                new Vector2(-886f, -22f), new Vector2(72f, 72f), new Color(0.17f, 0.2f, 0.17f, 0.95f));
            CreateSmallButton(canvasObject.transform, "NextPageButton", "▶",
                new Vector2(886f, -22f), new Vector2(72f, 72f), new Color(0.17f, 0.2f, 0.17f, 0.95f));

            var dotsObject = new GameObject("PageDots", typeof(RectTransform));
            var dotsRect = dotsObject.GetComponent<RectTransform>();
            dotsRect.SetParent(canvasObject.transform, false);
            dotsRect.anchorMin = center;
            dotsRect.anchorMax = center;
            dotsRect.pivot = center;
            dotsRect.anchoredPosition = new Vector2(0f, -370f);
            dotsRect.sizeDelta = new Vector2(400f, 20f);

            var pageLabel = CreateText(canvasObject.transform, "PageLabel", string.Empty,
                center, center, center, new Vector2(0f, -404f), new Vector2(900f, 30f), 20f,
                TextAlignmentOptions.Center, new Color(0.6f, 0.64f, 0.6f));

            var controller = canvasObject.AddComponent<MapSelectController>();
            var so = new SerializedObject(controller);
            so.FindProperty("cardContainer").objectReferenceValue = gridRect;
            so.FindProperty("cardTemplate").objectReferenceValue = cardTemplate;
            so.FindProperty("totalStarsText").objectReferenceValue = totalStars;
            so.FindProperty("pageLabel").objectReferenceValue = pageLabel;
            so.FindProperty("dotsRoot").objectReferenceValue = dotsRect;
            so.FindProperty("dotSprite").objectReferenceValue = EnsureCircleSprite();
            so.ApplyModifiedPropertiesWithoutUndo();

            canvasObject.AddComponent<PracticeRangeButton>();

            EnsureEventSystem();

            EnsureFolder("Assets/Scenes");
            const string path = "Assets/Scenes/MapSelect.scene";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            AddSceneToBuildSettings(path, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[HuntingGroundBuilder] 地图选择界面已生成: " + path);
        }

        static MapSelectButton BuildCardTemplate(Transform parent)
        {
            var cardObject = new GameObject("CardTemplate",
                typeof(RectTransform), typeof(Image), typeof(Button));

            var rect = cardObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(540f, 312f);

            var image = cardObject.GetComponent<Image>();
            image.sprite = EnsureRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = new Color(0.17f, 0.21f, 0.16f, 0.95f);

            var button = cardObject.GetComponent<Button>();
            button.targetGraphic = image;

            // 缩略图铺满卡片上部
            var thumbObject = new GameObject("Thumbnail", typeof(RectTransform), typeof(Image));
            var thumbRect = thumbObject.GetComponent<RectTransform>();
            thumbRect.SetParent(rect, false);
            thumbRect.anchorMin = new Vector2(0f, 1f);
            thumbRect.anchorMax = new Vector2(1f, 1f);
            thumbRect.pivot = new Vector2(0.5f, 1f);
            thumbRect.anchoredPosition = Vector2.zero;
            thumbRect.sizeDelta = new Vector2(0f, 168f);
            var thumbnail = thumbObject.GetComponent<Image>();
            thumbnail.raycastTarget = false;
            thumbnail.preserveAspect = false;

            var topLeft = new Vector2(0f, 1f);
            var topRight = new Vector2(1f, 1f);

            var nameText = CreateText(rect, "Name", "地图名",
                topLeft, topLeft, topLeft, new Vector2(20f, -182f), new Vector2(340f, 40f), 30f,
                TextAlignmentOptions.TopLeft, new Color(1f, 0.94f, 0.82f));

            var taglineText = CreateText(rect, "Tagline", string.Empty,
                topLeft, topLeft, topLeft, new Vector2(20f, -226f), new Vector2(500f, 26f), 19f,
                TextAlignmentOptions.TopLeft, new Color(0.7f, 0.72f, 0.68f));

            var starsText = CreateText(rect, "Stars", "☆☆☆",
                topLeft, topLeft, topLeft, new Vector2(20f, -268f), new Vector2(170f, 34f), 24f,
                TextAlignmentOptions.TopLeft, new Color(1f, 0.84f, 0.3f));

            var detailText = CreateText(rect, "Detail", string.Empty,
                topLeft, topLeft, topLeft, new Vector2(196f, -272f), new Vector2(240f, 28f), 19f,
                TextAlignmentOptions.TopLeft, new Color(0.6f, 0.66f, 0.6f));

            var bestText = CreateText(rect, "Best", string.Empty,
                topRight, topRight, topRight, new Vector2(-20f, -272f), new Vector2(240f, 28f), 18f,
                TextAlignmentOptions.TopRight, new Color(0.72f, 0.76f, 0.7f));

            // 未解锁时压在星级位置上的小药丸
            var badgeObject = new GameObject("LockBadge", typeof(RectTransform), typeof(Image));
            var badgeRect = badgeObject.GetComponent<RectTransform>();
            badgeRect.SetParent(rect, false);
            badgeRect.anchorMin = topLeft;
            badgeRect.anchorMax = topLeft;
            badgeRect.pivot = topLeft;
            badgeRect.anchoredPosition = new Vector2(20f, -266f);
            badgeRect.sizeDelta = new Vector2(190f, 34f);
            var badgeImage = badgeObject.GetComponent<Image>();
            badgeImage.sprite = EnsureRoundedSprite();
            badgeImage.type = Image.Type.Sliced;
            badgeImage.color = new Color(0.21f, 0.21f, 0.23f, 1f);
            badgeImage.raycastTarget = false;

            var lockText = CreateText(badgeRect, "LockText", "需要 3 星解锁",
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, 17f,
                TextAlignmentOptions.Center, new Color(0.72f, 0.73f, 0.76f));

            var card = cardObject.AddComponent<MapSelectButton>();
            card.button = button;
            card.thumbnail = thumbnail;
            card.nameText = nameText;
            card.taglineText = taglineText;
            card.starsText = starsText;
            card.detailText = detailText;
            card.bestText = bestText;
            card.background = image;
            card.lockBadge = badgeObject;
            card.lockText = lockText;
            return card;
        }

        /// <summary>生成/复用一张圆角白图，切九宫格后当卡片底与药丸底。</summary>
        static Sprite EnsureRoundedSprite()
        {
            const int size = 64;
            const int radius = 16;
            string path = EnsureUiTexture("RoundedPanel", size, (x, y) =>
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (size - 1 - radius)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (size - 1 - radius)));
                return dx * dx + dy * dy <= radius * radius + 1f;
            }, new Vector4(radius + 1, radius + 1, radius + 1, radius + 1));
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>分页点用的小圆点。</summary>
        static Sprite EnsureCircleSprite()
        {
            const int size = 32;
            string path = EnsureUiTexture("Dot", size, (x, y) =>
            {
                float dx = x - (size - 1) * 0.5f;
                float dy = y - (size - 1) * 0.5f;
                return dx * dx + dy * dy <= (size * 0.5f - 1f) * (size * 0.5f - 1f);
            }, Vector4.zero);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static string EnsureUiTexture(string name, int size, System.Func<int, int, bool> inside, Vector4 border)
        {
            EnsureFolder("Assets/UI");
            string path = $"Assets/UI/{name}.png";
            if (!File.Exists(path))
            {
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                        texture.SetPixel(x, y, inside(x, y) ? Color.white : new Color(1f, 1f, 1f, 0f));
                }
                texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            return path;
        }

        /// <summary>森林环境底噪，循环播放，给空旷场地一点生气。</summary>
        static void BuildAmbientAudio()
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(current.AmbientClipPath);
            if (clip == null)
            {
                Debug.LogWarning("[HuntingGroundBuilder] 缺少环境音: " + current.AmbientClipPath);
                return;
            }

            var ambient = new GameObject("AmbientAudio");
            var source = ambient.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = true;
            source.spatialBlend = 0f;
            source.volume = current.AmbientVolume;
        }

        /// <summary>
        /// UGUI 的按钮必须由 EventSystem 派发点击事件，缺少它结算面板的按钮只是张图片。
        /// 项目用的是旧 Input Manager，所以配 StandaloneInputModule。
        /// </summary>
        static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null)
                return;

            var eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<UnityEngine.EventSystems.EventSystem>();
            eventSystem.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>
        /// 斑马与角马：大迁徙地图的主力兽群。两者都是 Quaternius 低模，
        /// 自带 Walk/Run/Death，缩放按目标身高反推（斑马 8.02m→0.24，牛 6.69m→0.30）。
        /// </summary>
        public static void BuildFarmPrey()
        {
            var zebra = CreateRealPreyPrefab("Prey_Zebra", "斑马", 140, 120f,
                FarmAnimalFolder + "/Zebra.fbx",
                new Vector3(0f, 1.49f, 0.83f), 0.24f,
                new Vector3(0f, 1.0f, -0.15f), new Vector3(0.6f, 1.1f, 1.7f),
                0.24f, false, ZebraControllerPath, 1.20f, 4.36f, true, 4.2f);

            var cow = CreateRealPreyPrefab("Prey_Cow", "角马", 180, 165f,
                FarmAnimalFolder + "/Cow.fbx",
                new Vector3(0f, 1.39f, 1.12f), 0.28f,
                new Vector3(0f, 1.0f, -0.25f), new Vector3(0.8f, 1.2f, 2.0f),
                0.30f, false, CowControllerPath, 1.37f, 2.54f, true, 3.2f);

            Debug.Log("[HuntingGroundBuilder] 兽群预制体: "
                + (zebra != null ? zebra.name : "斑马失败") + " / "
                + (cow != null ? cow.name : "角马失败"));
        }

        /// <summary>
        /// 飞行猎物：猫头鹰。模型自带 5 段 legacy 剪辑（扇翅快/慢、滑翔、起飞、落地），
        /// 直接挂 Animation 组件循环扇翅，不需要 AnimatorController；
        /// 判定框按展翅包围盒推算，换鸟模型不用重新量尺寸。
        /// </summary>
        public static GameObject BuildOwlPrey()
        {
            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwlModelPath);
            if (modelPrefab == null)
            {
                Debug.LogWarning("[HuntingGroundBuilder] 猫头鹰模型不存在: " + OwlModelPath);
                return null;
            }

            // 模型原始包围盒只有约 0.95m，按 1.6 倍放大到接近真实雕鸮的 1.5m 翼展。
            // 早期按注释里的 4.29m 反推 0.4 倍，结果整只鸟只有 0.4m，
            // 在 40m 外几乎看不见，也打不中。
            const float modelScale = 1.6f;

            var root = new GameObject("Prey_Owl");
            var prey = root.AddComponent<Prey>();

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * modelScale;

            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
            // 蒙皮网格缓存的包围盒可能和实际姿态差出几十米，会被视锥直接剔除
            foreach (SkinnedMeshRenderer skinned in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skinned.updateWhenOffscreen = true;
            foreach (AudioSource source in visual.GetComponentsInChildren<AudioSource>(true))
                source.playOnAwake = false;
            // 有 Animator 会抢掉 legacy 动画的骨骼控制权
            foreach (Animator staleAnimator in visual.GetComponentsInChildren<Animator>(true))
                Object.DestroyImmediate(staleAnimator);

            var animation = visual.GetComponent<Animation>();
            if (animation == null) animation = visual.AddComponent<Animation>();
            foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { OwlAnimFolder }))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
                if (clip == null) continue;
                animation.AddClip(clip, clip.name);
                if (clip.name.Contains("Wing_Beat") || clip.name.Contains("Glide"))
                    animation[clip.name].wrapMode = WrapMode.Loop;
            }
            var beat = animation.GetClip("Owl_Flying_Wing_Beat_Slow");
            if (beat == null) beat = animation.GetClip("Owl_Flying_Wing_Beat_Fast_Wing");
            animation.playAutomatically = true;
            if (beat != null) animation.clip = beat;

            // root 在原点且 scale=1，渲染器包围盒可以直接当本地坐标用
            var bodyRenderer = visual.GetComponentInChildren<Renderer>();
            Bounds bounds = bodyRenderer != null ? bodyRenderer.bounds : new Bounds(Vector3.zero, Vector3.one);
            Vector3 center = bounds.center;
            Vector3 size = bounds.size;

            // 展翅姿态下包围盒中心被抬高的翅膀拉高，头部判定要跟着骨骼走才准
            Transform headBone = null;
            foreach (Transform bone in visual.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name.IndexOf("Head", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                    bone.name.IndexOf("Nub", System.StringComparison.OrdinalIgnoreCase) < 0)
                {
                    headBone = bone;
                    break;
                }
            }
            Vector3 headPosition = headBone != null
                ? headBone.position + (headBone.position - center).normalized * 0.02f
                : center + new Vector3(0f, size.y * 0.08f, size.z * 0.32f);

            var head = new GameObject("HeadZone");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = headPosition;
            var sphere = head.AddComponent<SphereCollider>();
            sphere.radius = Mathf.Max(0.1f, size.y * 0.11f);
            sphere.isTrigger = false;
            var headZone = head.AddComponent<HitZone>();
            SetEnum(headZone, "zone", (int)HitZoneType.Head);
            SetFloat(headZone, "damageMultiplier", 3f);

            // 身体框连内侧翅膀一起罩住：空中目标小又快，只罩躯干几乎打不中
            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = new Vector3(size.x * 0.72f, size.y, size.z * 0.8f);
            var bodyZone = root.AddComponent<HitZone>();
            SetEnum(bodyZone, "zone", (int)HitZoneType.Body);
            SetFloat(bodyZone, "damageMultiplier", 1f);

            SetString(prey, "displayName", "猫头鹰");
            SetInt(prey, "baseScore", 170);
            // 一枪打倒：空中目标难打，给足回报
            SetFloat(prey, "maxHealth", 35f);
            SetBool(prey, "flyingPrey", true);
            SetFloat(prey, "flightSpeed", 7.5f);
            SetFloat(prey, "flightBobAmplitude", 1.1f);
            SetReference(prey, "visualRoot", visual.transform);

            AddPreyAudioSource(prey, root);

            // 与鹿/猪同款平涂材质，避免整场只有鸟是写实羽毛贴图
            string flatMaterialPath = $"{MaterialFolder}/M_Prey_Owl_Body.mat";
            var flatMaterial = AssetDatabase.LoadAssetAtPath<Material>(flatMaterialPath);
            if (flatMaterial == null)
            {
                flatMaterial = new Material(Shader.Find("Standard"));
                flatMaterial.color = new Color(0.52f, 0.45f, 0.36f);
                flatMaterial.SetFloat("_Glossiness", 0.15f);
                AssetDatabase.CreateAsset(flatMaterial, flatMaterialPath);
            }
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = flatMaterial;
                renderer.sharedMaterials = materials;
            }

            // 坠地要落在地形上，不能落在树冠
            int groundLayerIndex = LayerMask.NameToLayer("Ground");
            if (groundLayerIndex >= 0)
                SetInt(prey, "groundMask", 1 << groundLayerIndex);

            AssignPreyAudio(prey, "Prey_Owl");

            string path = $"{PrefabFolder}/Prey_Owl.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log("[HuntingGroundBuilder] 飞行猎物预制体: " + (saved != null ? saved.name : "猫头鹰失败"));
            return saved;
        }

        /// <summary>
        /// 第二只飞禽：仓鸮。模型自带 BarnOwlAC 控制器，靠 Forward / UpDown / IsSoaring
        /// 在扇翅与滑翔间切换，Prey.TickFlight 会自动驱动这几个参数。
        /// 预制体上还挂着演示用的脚本，必须去掉，否则会和 Prey 抢控制权。
        /// </summary>
        public static GameObject BuildBarnOwlPrey()
        {
            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BarnOwlModelPath);
            if (modelPrefab == null)
            {
                Debug.LogWarning("[HuntingGroundBuilder] 仓鸮模型不存在: " + BarnOwlModelPath);
                return null;
            }

            // 仓鸮比雕鸮小，放大到约 1.2m 翼展：比猫头鹰难打，但不至于看不见
            const float modelScale = 2.9f;

            var root = new GameObject("Prey_BarnOwl");
            var prey = root.AddComponent<Prey>();

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * modelScale;

            foreach (MonoBehaviour behaviour in visual.GetComponentsInChildren<MonoBehaviour>(true))
                Object.DestroyImmediate(behaviour);
            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);
            // 蒙皮网格缓存的包围盒可能和实际姿态差出几十米，会被视锥直接剔除
            foreach (SkinnedMeshRenderer skinned in visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                skinned.updateWhenOffscreen = true;

            var animator = visual.GetComponentInChildren<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            var bodyRenderer = visual.GetComponentInChildren<Renderer>();
            Bounds bounds = bodyRenderer != null ? bodyRenderer.bounds : new Bounds(Vector3.zero, Vector3.one);
            Vector3 center = bounds.center;
            Vector3 size = bounds.size;

            var head = new GameObject("HeadZone");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = center + new Vector3(0f, size.y * 0.1f, size.z * 0.28f);
            var sphere = head.AddComponent<SphereCollider>();
            sphere.radius = Mathf.Max(0.12f, size.y * 0.12f);
            var headZone = head.AddComponent<HitZone>();
            SetEnum(headZone, "zone", (int)HitZoneType.Head);
            SetFloat(headZone, "damageMultiplier", 3f);

            var box = root.AddComponent<BoxCollider>();
            box.center = center;
            box.size = new Vector3(size.x * 0.72f, size.y, size.z * 0.78f);
            var bodyZone = root.AddComponent<HitZone>();
            SetEnum(bodyZone, "zone", (int)HitZoneType.Body);
            SetFloat(bodyZone, "damageMultiplier", 1f);

            SetString(prey, "displayName", "仓鸮");
            SetInt(prey, "baseScore", 200);
            SetFloat(prey, "maxHealth", 35f);
            SetBool(prey, "flyingPrey", true);
            SetFloat(prey, "flightSpeed", 8f);
            SetFloat(prey, "flightBobAmplitude", 1.3f);
            SetReference(prey, "visualRoot", visual.transform);
            SetReference(prey, "animator", animator);
            // 仓鸮的剪辑带根节点位移，不锁的话整只鸟会被拖到几十米外
            SetBool(prey, "lockVisualToRoot", true);

            AddPreyAudioSource(prey, root);

            string flatMaterialPath = $"{MaterialFolder}/M_Prey_BarnOwl_Body.mat";
            var flatMaterial = AssetDatabase.LoadAssetAtPath<Material>(flatMaterialPath);
            if (flatMaterial == null)
            {
                flatMaterial = new Material(Shader.Find("Standard"));
                flatMaterial.color = new Color(0.78f, 0.72f, 0.64f);
                flatMaterial.SetFloat("_Glossiness", 0.15f);
                AssetDatabase.CreateAsset(flatMaterial, flatMaterialPath);
            }
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                var materials = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = flatMaterial;
                renderer.sharedMaterials = materials;
            }

            int groundLayerIndex = LayerMask.NameToLayer("Ground");
            if (groundLayerIndex >= 0)
                SetInt(prey, "groundMask", 1 << groundLayerIndex);

            AssignPreyAudio(prey, "Prey_BarnOwl");

            string path = $"{PrefabFolder}/Prey_BarnOwl.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log("[HuntingGroundBuilder] 飞行猎物预制体: " + (saved != null ? saved.name : "仓鸮失败"));
            return saved;
        }

        /// <summary>
        /// 野兔：原来的占位胶囊换成低模 Jackrabbit。资产自带的演示控制器没有参数，
        /// 这里按鹿/斑马的约定生成一个 Speed + Die 的控制器，好复用 Prey 的步频逻辑。
        /// </summary>
        public static void EnsureRabbitController()
        {
            EnsureSpeedController(RabbitControllerPath, RabbitModelPath);
        }

        /// <summary>
        /// Quaternius 家族的通用控制器：Speed 驱 Idle/Walk/Run，Die 触发死亡。
        /// 野兔和驯鹿共用一套剪辑命名，只有模型路径不同。
        /// </summary>
        static void EnsureSpeedController(string controllerPath, string modelPath,
            string idleClip = "Idle_A", string walkClip = "Walk",
            string runClip = "Run", string deathClip = "Death")
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
                return;

            var clips = new System.Collections.Generic.Dictionary<string, AnimationClip>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(modelPath))
                if (asset is AnimationClip clip) clips[clip.name] = clip;

            EnsureFolder("Assets/Animators");
            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var machine = controller.layers[0].stateMachine;
            var idle = AddAnimatorState(machine, clips, idleClip, new Vector3(300f, 0f, 0f));
            var walk = AddAnimatorState(machine, clips, walkClip, new Vector3(300f, 80f, 0f));
            var run = AddAnimatorState(machine, clips, runClip, new Vector3(300f, 160f, 0f));
            var die = AddAnimatorState(machine, clips, deathClip, new Vector3(560f, 80f, 0f));
            if (idle != null) machine.defaultState = idle;

            AddAnimatorTransition(idle, walk, "Speed", AnimatorConditionMode.Greater, 0.1f);
            AddAnimatorTransition(walk, idle, "Speed", AnimatorConditionMode.Less, 0.1f);
            AddAnimatorTransition(walk, run, "Speed", AnimatorConditionMode.Greater, 2f);
            AddAnimatorTransition(run, walk, "Speed", AnimatorConditionMode.Less, 2f);

            var anyToDie = machine.AddAnyStateTransition(die);
            anyToDie.hasExitTime = false;
            anyToDie.duration = 0.1f;
            anyToDie.canTransitionToSelf = false;
            anyToDie.AddCondition(AnimatorConditionMode.If, 0f, "Die");

            AssetDatabase.SaveAssets();
        }

        static AnimatorState AddAnimatorState(
            AnimatorStateMachine machine, System.Collections.Generic.Dictionary<string, AnimationClip> clips,
            string clipName, Vector3 position)
        {
            if (!clips.TryGetValue(clipName, out var clip))
            {
                Debug.LogWarning("[HuntingGroundBuilder] 缺少动画剪辑: " + clipName);
                return null;
            }

            var state = machine.AddState(clipName, position);
            state.motion = clip;
            state.speed = 1f;
            return state;
        }

        static void AddAnimatorTransition(
            AnimatorState from, AnimatorState to, string parameter,
            AnimatorConditionMode mode, float threshold)
        {
            if (from == null || to == null) return;
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.duration = 0.1f;
            transition.AddCondition(mode, threshold, parameter);
        }

        public static GameObject BuildRabbitPrey()
        {
            // 低模野兔的圆耳朵和方身子太像玩具，换成写实的野兔幼崽
            EnsureHareMaterial();
            EnsureLoopingClips(HareModelPath, "Idle_1", "Idle_2", "Walk_forward_RM", "Run_forward_RM", "Trot_forward_RM");
            EnsureSpeedController(HareControllerPath, HareModelPath,
                "Arm_Hare|Idle_1", "Arm_Hare|Walk_forward_RM",
                "Arm_Hare|Run_forward_RM", "Arm_Hare|Death_1");

            var rabbit = CreateRealPreyPrefab("Prey_Rabbit", "野兔", 90, 35f, HareModelPath,
                new Vector3(0f, 0.42f, 0.2f), 0.1f,
                new Vector3(0f, 0.2f, 0f), new Vector3(0.22f, 0.3f, 0.5f),
                2.2f, false, HareControllerPath, 1.6f, 5f);
            if (rabbit != null)
            {
                var prey = rabbit.GetComponent<Prey>();
                SetBool(prey, "burrowWhenFleeing", true);
                PrefabUtility.SavePrefabAsset(rabbit);
            }
            Debug.Log("[HuntingGroundBuilder] 地面猎物预制体: " + (rabbit != null ? rabbit.name : "野兔失败"));
            return rabbit;
        }

        /// <summary>
        /// 野兔资产自带 color/normal/metall 三张贴图，但导出的材质一个槽都没连，
        /// 不补上的话模型是纯白塑料。这里把贴图接回 Standard。
        /// </summary>
        /// <summary>
        /// 循环剪辑：模型自带的 Walk/Run 默认只播一次，播完停在最后一帧，
        /// 位置还在前进就变成了"腿不动地滑行"。Idle/Walk/Run 必须勾 loopTime。
        /// </summary>
        static void EnsureLoopingClips(string modelPath, params string[] clipNames)
        {
            // FBX 内嵌剪辑的循环标志存在 ModelImporter 的设置里，
            // 直接改 AnimationClip 的 settings 会被下次导入覆盖掉
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null)
                return;

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;

            bool changed = false;
            foreach (var clip in clips)
            {
                bool wanted = false;
                foreach (var name in clipNames)
                    if (clip.name == name || clip.name.EndsWith("|" + name))
                        wanted = true;

                if (wanted && !clip.loopTime)
                {
                    clip.loopTime = true;
                    changed = true;
                }
            }

            if (!changed)
                return;

            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        static void EnsureHareMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(HareMaterialPath);
            if (material == null)
            {
                Debug.LogWarning("[HuntingGroundBuilder] 缺少野兔材质: " + HareMaterialPath);
                return;
            }

            var color = AssetDatabase.LoadAssetAtPath<Texture>(HareTextureFolder + "/Hare_cub_color.tif");
            var normal = AssetDatabase.LoadAssetAtPath<Texture>(HareTextureFolder + "/Hare_cub_Normal.tif");
            if (color != null)
                material.SetTexture("_MainTex", color);
            if (normal != null)
                material.SetTexture("_BumpMap", normal);
            material.SetFloat("_Glossiness", 0.18f);
            material.SetFloat("_Metallic", 0f);
            if (normal != null)
            {
                material.EnableKeyword("_NORMALMAP");
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(normal)) as TextureImporter;
                if (importer != null && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    importer.SaveAndReimport();
                }
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 驯鹿：雪原的主力猎物。低模 + 平涂，剪辑命名与野兔同族（Idle_A/Walk/Run/Death）。
        /// </summary>
        public static GameObject BuildReindeerPrey()
        {
            EnsureSpeedController(ReindeerControllerPath, ReindeerModelPath);

            // 深棕在雪地上对比最清楚；太浅会糊进白色地面
            string flatMaterialPath = $"{MaterialFolder}/M_Prey_Reindeer_Body.mat";
            var flatMaterial = AssetDatabase.LoadAssetAtPath<Material>(flatMaterialPath);
            if (flatMaterial == null)
            {
                flatMaterial = new Material(Shader.Find("Standard"));
                flatMaterial.color = new Color(0.33f, 0.27f, 0.22f);
                flatMaterial.SetFloat("_Glossiness", 0.15f);
                AssetDatabase.CreateAsset(flatMaterial, flatMaterialPath);
            }

            var reindeer = CreateRealPreyPrefab("Prey_Reindeer", "驯鹿", 180, 130f, ReindeerModelPath,
                new Vector3(0f, 1.05f, 0.45f), 0.2f,
                new Vector3(0f, 0.62f, 0f), new Vector3(0.42f, 0.8f, 1.1f),
                0.95f, false, ReindeerControllerPath, 1.1f, 4.4f);
            if (reindeer != null)
            {
                // 这套模型的 Death 剪辑会把骨架翻成四脚朝天，改成冻结姿势 + 侧倒
                var prey = reindeer.GetComponent<Prey>();
                SetBool(prey, "useProceduralDeath", true);
                // 单段腿骨没有膝关节，只能靠大幅收拢避免四条腿像棍子支棱出去
                SetFloat(prey, "deathFrontFoldDegrees", 56f);
                SetFloat(prey, "deathBackFoldDegrees", 44f);
                SetFloat(prey, "deathRollDegrees", 96f);
                PrefabUtility.SavePrefabAsset(reindeer);
            }
            Debug.Log("[HuntingGroundBuilder] 地面猎物预制体: " + (reindeer != null ? reindeer.name : "驯鹿失败"));
            return reindeer;
        }

        static GameObject CreateRealPreyPrefab(
            string assetName, string displayName, int baseScore, float maxHealth, string modelPath,
            Vector3 headCenter, float headRadius, Vector3 bodyCenter, Vector3 bodySize,
            float modelScale, bool boarStyleLegs, string animatorControllerPath = null,
            float walkClipSpeed = 1.42f, float runClipSpeed = 8.08f,
            bool migrating = false, float migrateSpeed = 3.2f)
        {
            var modelPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (modelPrefab == null)
            {
                Debug.LogWarning($"[HuntingGroundBuilder] 模型不存在，跳过: {modelPath}");
                return null;
            }

            var root = new GameObject(assetName);
            var prey = root.AddComponent<Prey>();

            var visual = (GameObject)PrefabUtility.InstantiatePrefab(modelPrefab, root.transform);
            visual.name = "Visual";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * modelScale;

            // 模型自带的碰撞体不参与命中判定，避免与身体/头部判定冲突
            foreach (Collider collider in visual.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(collider);

            var head = new GameObject("HeadZone");
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = headCenter;
            var sphere = head.AddComponent<SphereCollider>();
            sphere.radius = headRadius;
            sphere.isTrigger = false;
            var headZone = head.AddComponent<HitZone>();
            SetEnum(headZone, "zone", (int)HitZoneType.Head);
            SetFloat(headZone, "damageMultiplier", 3f);

            var box = root.AddComponent<BoxCollider>();
            box.center = bodyCenter;
            box.size = bodySize;
            var bodyZone = root.AddComponent<HitZone>();
            SetEnum(bodyZone, "zone", (int)HitZoneType.Body);
            SetFloat(bodyZone, "damageMultiplier", 1f);

            SetString(prey, "displayName", displayName);
            SetInt(prey, "baseScore", baseScore);
            SetFloat(prey, "maxHealth", maxHealth);
            // 动画步频的地速基准：每个物种要按自己的剪辑实测，不能照抄
            SetFloat(prey, "walkClipSpeed", walkClipSpeed);
            SetFloat(prey, "runClipSpeed", runClipSpeed);
            // 迁徙兽群：沿出生朝向直行穿越场地，不走游走逻辑
            SetBool(prey, "migratingPrey", migrating);
            SetFloat(prey, "migrateSpeed", migrateSpeed);
            SetReference(prey, "visualRoot", visual.transform);
            // 220°/s 的转身像原地瞬移，放慢到接近真实动物的转向
            SetFloat(prey, "turnSpeed", 110f);
            var animator = visual.GetComponentInChildren<Animator>();
            // 直接从 FBX 建的视觉节点不一定自带 Animator，需要控制器时就补一个
            if (animator == null && !string.IsNullOrEmpty(animatorControllerPath))
                animator = visual.AddComponent<Animator>();
            SetReference(prey, "animator", animator);

            if (animator != null && !string.IsNullOrEmpty(animatorControllerPath))
            {
                var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(animatorControllerPath);
                if (controller != null)
                {
                    animator.runtimeAnimatorController = controller;
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                }
            }

            AssignLegBones(prey, visual.transform, boarStyleLegs);
            AddPreyAudioSource(prey, root);

            // 低模统一风格：用同名的平涂纯色材质覆盖模型自带的写实贴图
            string flatMaterialPath = $"{MaterialFolder}/M_{assetName}_Body.mat";
            var flatMaterial = AssetDatabase.LoadAssetAtPath<Material>(flatMaterialPath);
            if (flatMaterial != null)
            {
                foreach (var renderer in visual.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                        materials[i] = flatMaterial;

                    renderer.sharedMaterials = materials;
                }
            }

            // 贴地探针只认地形层：树石现在有碰撞体，用 ~0 会把猎物吸到树冠上
            int groundLayerIndex = LayerMask.NameToLayer("Ground");
            if (groundLayerIndex >= 0)
                SetInt(prey, "groundMask", 1 << groundLayerIndex);

            AssignPreyAudio(prey, assetName);

            string path = $"{PrefabFolder}/{assetName}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        /// <summary>
        /// 按物种挂上受击/死亡/待机叫声。素材只有 8 段野猪哼叫 + 1 段鹿鸣，
        /// 小体型靠音高调高、大型调低来复用，避免整张图只有一种声音。
        /// </summary>
        /// <summary>给序列化的对象数组字段赋值（SetReference 只能设单个引用）。</summary>
        static void SetObjectArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var property = so.FindProperty(field);
            if (property == null)
                return;

            property.arraySize = values != null ? values.Length : 0;
            for (int i = 0; i < property.arraySize; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void AssignPreyAudio(Prey prey, string assetName)
        {
            AudioClip Load(string name)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{name}.wav");
                if (clip == null)
                    return null;
                return clip;
            }

            AudioClip[] Pick(params string[] names)
            {
                var list = new System.Collections.Generic.List<AudioClip>();
                foreach (var n in names)
                {
                    var clip = Load(n);
                    if (clip != null) list.Add(clip);
                }
                return list.ToArray();
            }

            switch (assetName)
            {
                case "Prey_Deer":
                    // 受击用短促的警告吠，死亡用长鸣，同一物种也听得出区别
                    SetObjectArray(prey, "hitClips", Pick("deer_bark"));
                    SetObjectArray(prey, "deathClips", Pick("deer_cry"));
                    SetObjectArray(prey, "callClips", Pick("deer_bark", "deer_cry"));
                    SetFloat(prey, "vocalPitch", 1f);
                    break;
                case "Prey_Reindeer":
                    SetObjectArray(prey, "hitClips", Pick("reindeer_grunt"));
                    SetObjectArray(prey, "deathClips", Pick("reindeer_grunt"));
                    SetObjectArray(prey, "callClips", Pick("reindeer_grunt"));
                    SetFloat(prey, "vocalPitch", 1f);
                    break;
                case "Prey_Boar":
                    SetObjectArray(prey, "hitClips", Pick("boar_grunt_01", "boar_grunt_02", "boar_grunt_03"));
                    SetObjectArray(prey, "deathClips", Pick("boar_grunt_04", "boar_grunt_05", "boar_grunt_06"));
                    SetObjectArray(prey, "callClips", Pick("boar_grunt_07", "boar_grunt_08"));
                    SetFloat(prey, "vocalPitch", 1f);
                    break;
                case "Prey_Rabbit":
                    SetObjectArray(prey, "hitClips", Pick("rabbit_squeal"));
                    SetObjectArray(prey, "deathClips", Pick("rabbit_squeal"));
                    SetObjectArray(prey, "callClips", Pick("rabbit_squeal"));
                    SetFloat(prey, "vocalPitch", 1.05f);
                    break;
                case "Prey_Owl":
                    SetObjectArray(prey, "hitClips", Pick("owl_hoot"));
                    SetObjectArray(prey, "deathClips", Pick("owl_hoot"));
                    SetObjectArray(prey, "callClips", Pick("owl_hoot"));
                    SetFloat(prey, "vocalPitch", 1.1f);
                    break;
                case "Prey_BarnOwl":
                    SetObjectArray(prey, "hitClips", Pick("owl_screech"));
                    SetObjectArray(prey, "deathClips", Pick("owl_screech"));
                    SetObjectArray(prey, "callClips", Pick("owl_screech"));
                    SetFloat(prey, "vocalPitch", 1f);
                    break;
            }
        }

        /// <summary>猎物身上的 3D 音源：受击、死亡、环境叫声都从这里播。</summary>
        static void AddPreyAudioSource(Prey prey, GameObject root)
        {
            var audioSource = root.AddComponent<AudioSource>();
            audioSource.spatialBlend = 1f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.minDistance = 6f;
            audioSource.maxDistance = 130f;
            audioSource.playOnAwake = false;
            audioSource.dopplerLevel = 0f;
            SetReference(prey, "audioSource", audioSource);
        }

        /// <summary>
        /// 绑定四足行走用的腿骨。两种资产的骨骼命名不同：
        /// 鹿 thigh_f.L / thigh_b.R（绕 X 摆），野猪 RigLFLeg1 / RigRBLeg1（绕 Z 摆）。
        /// </summary>
        static void AssignLegBones(Prey prey, Transform visual, bool boarStyle)
        {
            var bones = visual.GetComponentsInChildren<Transform>(true);

            Transform Find(string name)
            {
                foreach (var bone in bones)
                    if (bone.name == name)
                        return bone;
                return null;
            }

            if (boarStyle)
            {
                SetReference(prey, "legFrontLeft", Find("RigLFLeg1"));
                SetReference(prey, "legFrontRight", Find("RigRFLeg1"));
                SetReference(prey, "legBackLeft", Find("RigLBLeg1"));
                SetReference(prey, "legBackRight", Find("RigRBLeg1"));
                SetBool(prey, "legSwingAroundZ", true);
                SetFloat(prey, "strideLength", 0.45f);
                SetFloat(prey, "legSwingDegrees", 30f);
            }
            else
            {
                // 三套命名：鹿 thigh_*、兔/驯鹿 Though_*、驯鹿模型本体是 leg.F.L 这种名字
                Transform Pick(string preferred, string alternative, string fallback)
                {
                    var bone = Find(preferred);
                    if (bone == null)
                        bone = Find(alternative);
                    return bone != null ? bone : Find(fallback);
                }

                SetReference(prey, "legFrontLeft", Pick("thigh_f.L", "Though_f.L", "leg.F.L"));
                SetReference(prey, "legFrontRight", Pick("thigh_f.R", "Though_f.R", "leg.F.R"));
                SetReference(prey, "legBackLeft", Pick("thigh_b.L", "Though_b.L", "leg.B.L"));
                SetReference(prey, "legBackRight", Pick("thigh_b.R", "Though_b.R", "leg.B.R"));
                SetBool(prey, "legSwingAroundZ", false);
                SetFloat(prey, "strideLength", 0.7f);
                SetFloat(prey, "legSwingDegrees", 36f);
            }
        }

        static void SetBool(Object target, string field, bool value)
        {
            var property = FindProperty(target, field);
            if (property != null)
                property.boolValue = value;

            property?.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        static GameObject CreatePlaceholderPreyPrefab(
            string assetName, string displayName, int baseScore,
            Vector3 bodyScale, Color bodyColor, float headRadius, Vector3 headLocalPosition)
        {
            var root = new GameObject(assetName);
            var prey = root.AddComponent<Prey>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(visual.transform, false);
            body.transform.localScale = bodyScale;
            body.transform.localPosition = new Vector3(0f, bodyScale.y, 0f);
            Object.DestroyImmediate(body.GetComponent<CapsuleCollider>());
            ApplyColor(body, bodyColor, assetName + "_Body");

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Head";
            head.transform.SetParent(root.transform, false);
            head.transform.localScale = Vector3.one * (headRadius * 2f);
            head.transform.localPosition = headLocalPosition;
            ApplyColor(head, bodyColor * 0.9f, assetName + "_Head");
            var headZone = head.AddComponent<HitZone>();
            SetEnum(headZone, "zone", (int)HitZoneType.Head);
            SetFloat(headZone, "damageMultiplier", 3f);

            var bodyCollider = root.AddComponent<BoxCollider>();
            float bodyTop = Mathf.Max(0.2f, headLocalPosition.y - headRadius * 0.9f);
            bodyCollider.center = new Vector3(0f, bodyTop * 0.5f, 0f);
            bodyCollider.size = new Vector3(bodyScale.x * 1.1f, bodyTop, bodyScale.z * 1.1f);

            var bodyZone = root.AddComponent<HitZone>();
            SetEnum(bodyZone, "zone", (int)HitZoneType.Body);
            SetFloat(bodyZone, "damageMultiplier", 1f);

            SetString(prey, "displayName", displayName);
            SetInt(prey, "baseScore", baseScore);
            SetFloat(prey, "maxHealth", 100f);
            SetReference(prey, "visualRoot", visual.transform);
            AddPreyAudioSource(prey, root);

            string path = $"{PrefabFolder}/{assetName}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        static void BuildSky()
        {
            var skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader == null)
                return;

            var sky = new Material(skyShader);
            sky.SetFloat("_SunDisk", 2f);
            sky.SetFloat("_SunSize", 0.045f);
            sky.SetFloat("_SunSizeConvergence", 6f);
            sky.SetFloat("_AtmosphereThickness", current.AtmosphereThickness);
            sky.SetColor("_SkyTint", current.SkyTint);
            sky.SetColor("_GroundColor", current.SkyGround);
            sky.SetFloat("_Exposure", current.SkyExposure);

            string path = $"{MaterialFolder}/M_ProceduralSky.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);

            AssetDatabase.CreateAsset(sky, path);
            RenderSettings.skybox = sky;
            RenderSettings.fogColor = current.Fog;
        }

        /// <summary>程序化地形高度：玩家周围保持平整，向外过渡成丘陵。</summary>
        static float TerrainHeightAt(float x, float z)
        {
            // 峡谷这类需要定制地貌的图直接接管高度计算
            if (current != null && current.HeightFunction != null)
                return current.HeightFunction(x, z);

            float broad = Mathf.PerlinNoise((x + 512f) * 0.0075f, (z + 512f) * 0.0075f);
            float detail = Mathf.PerlinNoise((x + 512f) * 0.028f, (z + 512f) * 0.028f);
            float height = (broad - 0.5f) * 16f + (detail - 0.5f) * 2.4f;

            float distance = Mathf.Sqrt(x * x + z * z);
            float flatten = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(9f, 48f, distance));
            return height * flatten;
        }

        static void BuildTerrain()
        {
            int resolution = Mathf.Max(32, current.TerrainResolution);
            float size = Mathf.Max(120f, current.TerrainSize);
            float half = size * 0.5f;

            var vertices = new Vector3[(resolution + 1) * (resolution + 1)];
            var uvs = new Vector2[vertices.Length];
            var triangles = new int[resolution * resolution * 6];

            for (int z = 0; z <= resolution; z++)
            {
                for (int x = 0; x <= resolution; x++)
                {
                    int index = z * (resolution + 1) + x;
                    float worldX = -half + size * x / resolution;
                    float worldZ = -half + size * z / resolution;
                    vertices[index] = new Vector3(worldX, TerrainHeightAt(worldX, worldZ), worldZ);
                    uvs[index] = new Vector2(worldX / Mathf.Max(1f, current.GrassUvScale),
                        worldZ / Mathf.Max(1f, current.GrassUvScale));
                }
            }

            int tri = 0;
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    int baseIndex = z * (resolution + 1) + x;
                    triangles[tri++] = baseIndex;
                    triangles[tri++] = baseIndex + resolution + 1;
                    triangles[tri++] = baseIndex + 1;
                    triangles[tri++] = baseIndex + 1;
                    triangles[tri++] = baseIndex + resolution + 1;
                    triangles[tri++] = baseIndex + resolution + 2;
                }
            }

            var mesh = new Mesh { name = "HuntingTerrain_" + current.Id };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            const string meshPath = "Assets/Generated";
            if (!AssetDatabase.IsValidFolder(meshPath))
                AssetDatabase.CreateFolder("Assets", "Generated");

            // 网格必须按地图分文件：所有场景共用同一个资产时，
            // 重建雪原会把森林场景引用的地形一起换掉
            string meshAssetPath = meshPath + "/HuntingTerrain_" + current.Id + ".asset";
            if (AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath) != null)
                AssetDatabase.DeleteAsset(meshAssetPath);

            AssetDatabase.CreateAsset(mesh, meshAssetPath);

            var ground = new GameObject("Terrain");
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterial = CreateGrassMaterial();
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;

            // 地形单独放 Ground 层：树石现在有碰撞体，如果贴地探针用 ~0，
            // 猎物会被树冠的碰撞体"吸"到空中
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer < 0)
                groundLayer = 0;
            ground.layer = groundLayer;
        }

        /// <summary>
        /// 沼泽的浅水面：一张大面积半透明平面，压在低洼处。
        /// 不放碰撞体——子弹要能穿过水面打到后面的猎物，视线遮挡交给雾和芦苇。
        /// </summary>
        static void BuildShallowWater(float level)
        {
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "SwampWater";
            Object.DestroyImmediate(plane.GetComponent<Collider>());
            plane.transform.position = new Vector3(0f, level, 0f);
            plane.transform.localScale = new Vector3(24f, 1f, 24f);

            string path = $"{MaterialFolder}/M_SwampWater_{current.Id}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var material = new Material(Shader.Find("Standard"))
            {
                color = new Color(0.13f, 0.19f, 0.18f, 0.82f)
            };
            material.SetFloat("_Glossiness", 0.9f);
            material.SetFloat("_Metallic", 0.1f);
            // Standard 的透明模式要手动改渲染状态，否则水面会被当成不透明黑板
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.renderQueue = 3000;
            AssetDatabase.CreateAsset(material, path);

            plane.GetComponent<Renderer>().sharedMaterial = material;
        }

        static Material CreateGrassMaterial()
        {
            // 按地图区分贴图与材质：否则第二张图会直接复用第一张的草地颜色
            string mapId = string.IsNullOrEmpty(current.Id) ? "map" : current.Id;
            string texturePath = $"{MaterialFolder}/T_Grass_{mapId}.png";
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);

            if (texture == null)
            {
                const int size = 256;
                var generated = new Texture2D(size, size, TextureFormat.RGB24, false);
                var baseColor = current.GrassBase;

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float coarse = Mathf.PerlinNoise(x * 0.055f, y * 0.055f);
                        float fine = Mathf.PerlinNoise(x * 0.42f + 13f, y * 0.42f + 7f);
                        Color color = baseColor * (1f - current.GrassNoiseStrength * 0.5f
                            + coarse * current.GrassNoiseStrength);
                        color += current.GrassTint * fine;

                        if (fine > 0.74f)
                            color = Color.Lerp(color, current.GrassLight, 0.55f);
                        if (coarse < 0.28f)
                            color = Color.Lerp(color, current.GrassDark, 0.5f);

                        color.a = 1f;
                        generated.SetPixel(x, y, color);
                    }
                }

                generated.Apply(true, false);

                if (File.Exists(texturePath))
                    AssetDatabase.DeleteAsset(texturePath);

                File.WriteAllBytes(texturePath, generated.EncodeToPNG());
                Object.DestroyImmediate(generated);
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);

                var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                if (importer != null)
                {
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.anisoLevel = 8;
                    importer.filterMode = FilterMode.Trilinear;
                    importer.mipmapEnabled = true;
                    importer.SaveAndReimport();
                }

                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }

            var shader = current.UseTriplanarTerrain ? Shader.Find("Shoot/TerrainTriplanar") : null;
            if (shader == null)
                shader = Shader.Find("Standard");

            var material = new Material(shader)
            {
                color = Color.white,
                mainTexture = texture
            };
            material.SetFloat("_Glossiness", current.TerrainGlossiness);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Scale", current.GrassUvScale);

            string path = $"{MaterialFolder}/M_GrassTerrain_{mapId}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        const string NaturePackFolder = "Assets/SimpleNaturePack/Prefabs";

        static GameObject[] LoadNaturePrefabs(params string[] names)
        {
            var list = new System.Collections.Generic.List<GameObject>();
            foreach (var name in names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{NaturePackFolder}/{name}.prefab");
                if (prefab != null)
                    list.Add(prefab);
            }

            return list.ToArray();
        }

        /// <summary>
        /// 用 SimpleNaturePack 的真实低模替换早期的程序化球冠树。
        /// 所有装饰物都移除碰撞体，避免挡住射击射线。
        /// </summary>
        static void BuildForest()
        {
            var trees = current.TreePrefabs != null && current.TreePrefabs.Length > 0
                ? LoadNaturePrefabs(current.TreePrefabs)
                : LoadNaturePrefabs("Tree_01", "Tree_02", "Tree_03", "Tree_04", "Tree_05");
            var bushes = LoadNaturePrefabs("Bush_01", "Bush_02", "Bush_03");
            var rocks = LoadNaturePrefabs("Rock_01", "Rock_02", "Rock_03", "Rock_04", "Rock_05");
            var groundCover = current.CoverPrefabs != null && current.CoverPrefabs.Length > 0
                ? LoadNaturePrefabs(current.CoverPrefabs)
                : LoadNaturePrefabs("Grass_01", "Grass_02", "Flowers_01", "Flowers_02");

            var forest = new GameObject("Forest");
            var random = new System.Random(20261130);

            var frostMaterials = new System.Collections.Generic.Dictionary<Material, Material>();

            void Scatter(GameObject[] prefabs, int count, float minDist, float maxDist,
                float minScale, float maxScale, string label, bool solid = false, float frost = 0f)
            {
                if (prefabs == null || prefabs.Length == 0)
                    return;

                for (int i = 0; i < count; i++)
                {
                    float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                    float distance = Mathf.Lerp(minDist, maxDist, (float)random.NextDouble());
                    float x = Mathf.Cos(angle) * distance;
                    float z = Mathf.Sin(angle) * distance;
                    float y = TerrainHeightAt(x, z);

                    var prefab = prefabs[random.Next(prefabs.Length)];
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, forest.transform);
                    instance.name = label + "_" + i;
                    instance.transform.position = new Vector3(x, y, z);
                    instance.transform.rotation = Quaternion.Euler(
                        0f, (float)random.NextDouble() * 360f, 0f);
                    instance.transform.localScale =
                        Vector3.one * Mathf.Lerp(minScale, maxScale, (float)random.NextDouble());

                    if (frost > 0f || current.FoliageTintStrength > 0f)
                    {
                        foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                        {
                            var materials = renderer.sharedMaterials;
                            for (int m = 0; m < materials.Length; m++)
                            {
                                if (materials[m] == null) continue;
                                if (!frostMaterials.TryGetValue(materials[m], out var tinted))
                                {
                                    tinted = new Material(materials[m])
                                    {
                                        name = materials[m].name + "_Tint_" + current.Id
                                    };

                                    if (frost > 0f)
                                        tinted.color = Color.Lerp(tinted.color, Color.white, frost);

                                    if (current.FoliageTintStrength > 0f)
                                    {
                                        tinted.color = Color.Lerp(tinted.color,
                                            current.FoliageTint,
                                            Mathf.Clamp01(current.FoliageTintStrength));
                                    }

                                    frostMaterials[materials[m]] = tinted;
                                }
                                materials[m] = tinted;
                            }
                            renderer.sharedMaterials = materials;
                        }
                    }

                    // 树和岩石要留住碰撞体：子弹打上去才有弹着反馈。
                    // 灌木与花草仍然去掉，子弹穿过它们落在地面上更自然，也省碰撞体
                    if (!solid)
                    {
                        foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
                            Object.DestroyImmediate(collider);
                    }
                }
            }

            // 外圈树林（实心，可被击中）
            Scatter(trees, current.TreeCount, current.TreeMinDist, current.TreeMaxDist,
                0.8f, 1.45f, "Tree", true, current.TreeFrost);
            // 中近景灌木（子弹穿过）
            Scatter(bushes, current.BushCount, 22f, 55f, 0.9f, 1.7f, "Bush");
            // 岩石（实心，可被击中）：峡谷用大块砂岩，尺寸与范围按地图配置
            Scatter(rocks, current.RockCount, current.RockMinDist, current.RockMaxDist,
                current.RockMinScale, current.RockMaxScale, "Rock", true);
            // 近景花草，玩家周围也要有细节；沼泽图把它们拉高成芦苇
            Scatter(groundCover, current.CoverCount, 7f, 48f,
                current.CoverMinScale, current.CoverMaxScale, "Cover");
        }

        static void CreateTree(Transform parent, Material trunkMaterial, Material leafMaterial,
            Vector3 position, float scale, System.Random random)
        {
            var tree = new GameObject("Tree");
            tree.transform.SetParent(parent, false);
            tree.transform.position = position;
            tree.transform.rotation = Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f);
            tree.transform.localScale = Vector3.one * scale;

            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(trunk.GetComponent<Collider>());
            trunk.name = "Trunk";
            trunk.transform.SetParent(tree.transform, false);
            trunk.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            trunk.transform.localScale = new Vector3(0.24f, 1.6f, 0.24f);
            trunk.GetComponent<Renderer>().sharedMaterial = trunkMaterial;

            float crownBase = 3.1f;
            var crownSizes = new[]
            {
                new Vector4(0f, crownBase, 0f, 1.6f),
                new Vector4(0.45f, crownBase + 1.0f, 0.35f, 1.15f),
                new Vector4(-0.4f, crownBase + 1.5f, -0.3f, 1.0f)
            };

            foreach (var crown in crownSizes)
            {
                var leaves = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(leaves.GetComponent<Collider>());
                leaves.name = "Crown";
                leaves.transform.SetParent(tree.transform, false);
                leaves.transform.localPosition = new Vector3(crown.x, crown.y, crown.z);
                leaves.transform.localScale = Vector3.one * crown.w;
                leaves.GetComponent<Renderer>().sharedMaterial = leafMaterial;
            }
        }

        static Material CreateSolidMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/M_{name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);

            var material = new Material(Shader.Find("Standard"))
            {
                color = color,
                enableInstancing = true
            };
            material.SetFloat("_Glossiness", 0.08f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static void BuildLighting()
        {
            var lightObject = new GameObject("Directional Light");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = current.LightIntensity;
            light.color = current.LightColor;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(current.LightRotation);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = current.AmbientSky;
            RenderSettings.ambientEquatorColor = current.AmbientEquator;
            RenderSettings.ambientGroundColor = current.AmbientGround;
            RenderSettings.fog = true;
            RenderSettings.fogColor = current.Fog;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = current.FogStartDistance;
            RenderSettings.fogEndDistance = current.FogEndDistance;
        }

        static GameObject BuildGunRig(out GunTurretController turret, out Transform spawnOrigin, out Camera aimCamera)
        {
            var rig = new GameObject("GunRig");
            rig.transform.position = new Vector3(0f, 1.55f, 0f);

            var yaw = new GameObject("YawPivot");
            yaw.transform.SetParent(rig.transform, false);

            var pitch = new GameObject("PitchPivot");
            pitch.transform.SetParent(yaw.transform, false);

            var cameraObject = new GameObject("AimCamera");
            cameraObject.transform.SetParent(pitch.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.Skybox;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.tag = "MainCamera";

            var gunVisualObject = new GameObject("GunVisual_Placeholder");
            GameObject gunVisual = gunVisualObject;

            var riflePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RifleModelPath);
            if (riflePrefab != null)
            {
                gunVisual = (GameObject)PrefabUtility.InstantiatePrefab(riflePrefab, pitch.transform);
                gunVisual.name = "GunVisual";
                foreach (Collider collider in gunVisual.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(collider);

                Object.DestroyImmediate(gunVisualObject);
            }
            else
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(box.GetComponent<BoxCollider>());
                box.transform.SetParent(pitch.transform, false);
                box.name = "GunVisual_Placeholder";
                box.transform.localScale = new Vector3(0.06f, 0.07f, 0.72f);
                ApplyColor(box, new Color(0.12f, 0.12f, 0.13f), "GunPlaceholder");
                gunVisual = box;
            }

            // 枪身推到近裁剪面附近，枪托被相机"吃掉"，只留枪管与机匣在画面里。
            // 这是台面上的固定机台枪，不是手持武器，所以居中放置：
            // 枪管轴线与屏幕准星、开镜遮罩的中心同心，看起来才像"枪对着准星"。
            // 完全居中会只剩一根"管子"，看不出是枪；向右下略偏并带一点偏角，
            // 露出枪身侧面的轮廓，同时不影响准星（准星由相机决定，与枪模无关）
            gunVisual.transform.localPosition = new Vector3(0.085f, -0.1f, 0.22f);
            gunVisual.transform.localRotation = Quaternion.Euler(2f, -4f, 0f);
            gunVisual.transform.localScale = Vector3.one * 0.45f;

            if (current.GunSpotlight)
                BuildGunSpotlight(pitch.transform);

            var audioSource = rig.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 1f;

            var gunshotClip = AssetDatabase.LoadAssetAtPath<AudioClip>(GunshotClipPath);

            rig.AddComponent<MouseShootInput>();
            turret = rig.AddComponent<GunTurretController>();
            SetReference(turret, "aimCamera", camera);
            SetReference(turret, "yawPivot", yaw.transform);
            SetReference(turret, "pitchPivot", pitch.transform);
            SetReference(turret, "gunVisual", gunVisual.transform);
            SetReference(turret, "fireAudioSource", audioSource);
            SetReference(turret, "fireClip", gunshotClip);
            SetReference(turret, "impactClip", AssetDatabase.LoadAssetAtPath<AudioClip>(ImpactClipPath));
            SetReference(turret, "impactStoneClip", AssetDatabase.LoadAssetAtPath<AudioClip>(ImpactStoneClipPath));
            SetReference(turret, "impactWoodClip", AssetDatabase.LoadAssetAtPath<AudioClip>(ImpactWoodClipPath));
            SetReference(turret, "impactFleshClip", AssetDatabase.LoadAssetAtPath<AudioClip>(ImpactFleshClipPath));
            SetReference(turret, "reloadClip", AssetDatabase.LoadAssetAtPath<AudioClip>(ReloadClipPath));
            SetFloat(turret, "gunshotNoiseRadius", 62f);
            // 转向范围要盖住生成扇形（±65°），否则扇形边缘的猎物看得见、打不着
            SetFloat(turret, "yawLimit", 85f);
            // 抬枪要够到飞禽：横穿航路在 35~55m 外、8~14m 高，仰角约 15~20°，留出余量到 32°
            SetFloat(turret, "maxPitch", 32f);

            spawnOrigin = rig.transform;
            aimCamera = camera;
            return rig;
        }

        static PreySpawner BuildSpawner(Transform origin, Camera viewCamera,
            GameObject[] prefabs, float[] weights, MapProfile profile)
        {
            var spawnerObject = new GameObject("PreySpawner");
            var spawner = spawnerObject.AddComponent<PreySpawner>();
            SetReference(spawner, "spawnOrigin", origin);
            // 出生点要避开玩家视野，否则猎物在眼前凭空出现
            SetReference(spawner, "viewCamera", viewCamera);
            SetInt(spawner, "maxAlive", profile.MaxAlive);
            SetFloat(spawner, "respawnDelay", profile.RespawnDelay);
            SetFloat(spawner, "minDistance", profile.MinDistance);
            SetFloat(spawner, "maxDistance", profile.MaxDistance);
            SetFloat(spawner, "spreadHalfAngle", profile.SpreadHalfAngle);
            SetFloat(spawner, "groundProbeHeight", profile.GroundProbeHeight);
            SetFloat(spawner, "allowInViewBeyond", profile.AllowInViewBeyond);
            SetFloat(spawner, "minStandoffOverride", profile.PreyMinStandoff);
            SetFloat(spawner, "wanderSpeedOverride", profile.PreyWanderSpeed);
            SetFloat(spawner, "fleeDurationOverride", profile.PreyFleeDuration);
            SetBool(spawner, "herdMode", profile.HerdMode);
            SetFloat(spawner, "flyingRadiusMin", profile.FlyingRadiusMin);
            SetFloat(spawner, "flyingRadiusMax", profile.FlyingRadiusMax);
            SetFloat(spawner, "flyingHeightMin", profile.FlyingHeightMin);
            SetFloat(spawner, "flyingHeightMax", profile.FlyingHeightMax);
            SetFloat(spawner, "flyingSpeedOverride", profile.FlyingSpeed);
            SetFloat(spawner, "flyingWeaveAmplitude", profile.FlyingWeave);

            var entries = new SerializedObject(spawner).FindProperty("entries");
            entries.arraySize = prefabs.Length;
            for (int i = 0; i < prefabs.Length; i++)
            {
                var element = entries.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("prefab").objectReferenceValue = prefabs[i];
                element.FindPropertyRelative("weight").floatValue =
                    weights != null && i < weights.Length ? weights[i] : 1f;
            }

            // 地面探针只看 Ground 层，避免把猎物生成到树冠上
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0)
                entries.serializedObject.FindProperty("groundMask").intValue = 1 << groundLayer;

            entries.serializedObject.ApplyModifiedPropertiesWithoutUndo();
            return spawner;
        }

        static HudController BuildHud(Camera worldCamera, bool withWind = false)
        {
            var canvasObject = new GameObject("HUD",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = worldCamera;
            canvas.planeDistance = 2f;
            canvas.sortingOrder = 10;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var hud = canvasObject.AddComponent<HudController>();

            // 镜筒遮罩先创建，HUD 文本叠在上面，放大时读数依然可见
            var scopeOverlay = BuildScopeOverlay(canvasObject.transform);

            var crosshair = BuildCrosshair(canvasObject.transform);

            var timeText = CreateText(canvasObject.transform, "TimeText", "90",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -30f), new Vector2(220f, 90f), 64f,
                TextAlignmentOptions.TopLeft, new Color(1f, 0.95f, 0.85f));

            var scoreText = CreateText(canvasObject.transform, "ScoreText", "0",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-40f, -30f), new Vector2(320f, 90f), 64f,
                TextAlignmentOptions.TopRight, new Color(1f, 0.87f, 0.4f));

            var ammoText = CreateText(canvasObject.transform, "AmmoText", "5 / 5",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(40f, 34f), new Vector2(280f, 80f), 56f,
                TextAlignmentOptions.BottomLeft, Color.white);

            // 常驻显示当前阶段目标与随机挑战
            var objectiveText = CreateText(canvasObject.transform, "ObjectiveText", string.Empty,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f), new Vector2(1400f, 60f), 34f,
                TextAlignmentOptions.Center, new Color(0.92f, 0.94f, 0.86f));

            var messageText = CreateText(canvasObject.transform, "MessageText", string.Empty,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 250f), new Vector2(1100f, 90f), 46f,
                TextAlignmentOptions.Center, Color.white);

            var roundPanel = BuildRoundPanel(canvasObject.transform,
                out var roundTitle, out var roundStats, out var restartButton, out var mapSelectButton);

            // 风偏读数与弹着点标记只给有风的图（峡谷），其它图不占屏幕
            TMP_Text windText = null;
            RectTransform windMark = null;
            if (withWind)
            {
                windText = CreateText(canvasObject.transform, "WindText", string.Empty,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-40f, -128f), new Vector2(460f, 60f), 32f,
                    TextAlignmentOptions.TopRight, new Color(0.86f, 0.92f, 1f));

                windMark = BuildWindMark(canvasObject.transform);
            }

            SetReference(hud, "timeText", timeText);
            SetReference(hud, "scoreText", scoreText);
            SetReference(hud, "ammoText", ammoText);
            SetReference(hud, "messageText", messageText);
            SetReference(hud, "objectiveText", objectiveText);
            SetReference(hud, "roundPanel", roundPanel);
            SetReference(hud, "roundTitleText", roundTitle);
            SetReference(hud, "roundStatsText", roundStats);
            SetReference(hud, "restartButton", restartButton);
            SetReference(hud, "mapSelectButton", mapSelectButton);
            SetReference(hud, "crosshair", crosshair);
            SetReference(hud, "scopeOverlay", scopeOverlay);
            if (withWind)
            {
                SetReference(hud, "windText", windText);
                SetReference(hud, "windMark", windMark);
            }

            return hud;
        }

        /// <summary>
        /// 弹着点标记：一个琥珀色菱形，指示子弹在当前风偏下会落在准星右侧还是左侧。
        /// 位置由风偏角度换算，距离越远偏得越多。
        /// </summary>
        static RectTransform BuildWindMark(Transform parent)
        {
            var root = new GameObject("WindMark", typeof(RectTransform), typeof(Image));
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(20f, 20f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);

            // 深色底衬：亮沙背景上纯琥珀色会糊掉
            var image = root.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0.55f);
            image.raycastTarget = false;

            var core = new GameObject("Core", typeof(RectTransform), typeof(Image));
            var coreRect = core.GetComponent<RectTransform>();
            coreRect.SetParent(rect, false);
            coreRect.anchorMin = Vector2.zero;
            coreRect.anchorMax = Vector2.one;
            coreRect.offsetMin = new Vector2(3f, 3f);
            coreRect.offsetMax = new Vector2(-3f, -3f);

            var coreImage = core.GetComponent<Image>();
            coreImage.color = new Color(1f, 0.68f, 0.28f, 0.95f);
            coreImage.raycastTarget = false;

            return rect;
        }

        /// <summary>生成圆形镜筒遮罩：中心透明、四周纯黑，16:9 贴图保证圆形不被拉扁。</summary>
        static GameObject BuildScopeOverlay(Transform parent)
        {
            var sprite = CreateScopeMaskSprite();

            var overlay = new GameObject("ScopeOverlay", typeof(RectTransform), typeof(Image));
            var rect = overlay.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var image = overlay.GetComponent<Image>();
            if (sprite != null)
                image.sprite = sprite;

            image.color = Color.white;
            image.raycastTarget = false;

            overlay.SetActive(false);
            return overlay;
        }

        static Sprite CreateScopeMaskSprite()
        {
            string path = $"{MaterialFolder}/T_ScopeMask.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
                return existing;

            const int width = 1024;
            const int height = 576;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            float centerX = width * 0.5f;
            float centerY = height * 0.5f;
            float innerRadius = height * 0.355f;
            float outerRadius = height * 0.385f;

            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = x + 0.5f - centerX;
                    float dy = y + 0.5f - centerY;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);

                    byte alpha;
                    if (distance <= innerRadius)
                        alpha = 0;
                    else if (distance >= outerRadius)
                        alpha = 255;
                    else
                        alpha = (byte)Mathf.RoundToInt(
                            (distance - innerRadius) / (outerRadius - innerRadius) * 255f);

                    pixels[y * width + x] = new Color32(0, 0, 0, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            if (File.Exists(path))
                AssetDatabase.DeleteAsset(path);

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static CanvasGroup BuildCrosshair(Transform parent)
        {
            var root = new GameObject("Crosshair", typeof(RectTransform), typeof(CanvasGroup));
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(64f, 64f);

            // 先画一层深色描边：纯白准星在雪地/亮天空下几乎看不见
            var shadow = new Color(0f, 0f, 0f, 0.55f);
            CreateCrosshairBar(root.transform, "UpShadow", new Vector2(6f, 19f), new Vector2(0f, 18f), shadow);
            CreateCrosshairBar(root.transform, "DownShadow", new Vector2(6f, 19f), new Vector2(0f, -18f), shadow);
            CreateCrosshairBar(root.transform, "LeftShadow", new Vector2(19f, 6f), new Vector2(-18f, 0f), shadow);
            CreateCrosshairBar(root.transform, "RightShadow", new Vector2(19f, 6f), new Vector2(18f, 0f), shadow);

            var dotShadow = new GameObject("DotShadow", typeof(RectTransform), typeof(Image));
            var dotShadowRect = dotShadow.GetComponent<RectTransform>();
            dotShadowRect.SetParent(root.transform, false);
            dotShadowRect.sizeDelta = new Vector2(8f, 8f);
            dotShadowRect.anchoredPosition = Vector2.zero;
            dotShadow.GetComponent<Image>().color = shadow;

            // 主体：十字比原来略粗略长，纯白不透明
            var color = new Color(1f, 1f, 1f, 1f);
            CreateCrosshairBar(root.transform, "Up", new Vector2(3f, 16f), new Vector2(0f, 18f), color);
            CreateCrosshairBar(root.transform, "Down", new Vector2(3f, 16f), new Vector2(0f, -18f), color);
            CreateCrosshairBar(root.transform, "Left", new Vector2(16f, 3f), new Vector2(-18f, 0f), color);
            CreateCrosshairBar(root.transform, "Right", new Vector2(16f, 3f), new Vector2(18f, 0f), color);

            var dot = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            var dotRect = dot.GetComponent<RectTransform>();
            dotRect.SetParent(root.transform, false);
            dotRect.sizeDelta = new Vector2(5f, 5f);
            dotRect.anchoredPosition = Vector2.zero;
            // 中心点用暖色：纯白十字在雪地和亮天空里容易糊掉，需要一个固定的锚点
            dot.GetComponent<Image>().color = new Color(1f, 0.42f, 0.25f, 1f);

            return root.GetComponent<CanvasGroup>();
        }

        static void CreateCrosshairBar(Transform parent, string name, Vector2 size, Vector2 position, Color color)
        {
            var bar = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rect = bar.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            bar.GetComponent<Image>().color = color;
        }

        static GameObject BuildRoundPanel(Transform parent, out TMP_Text title, out TMP_Text stats,
            out Button restartButton, out Button mapSelectButton)
        {
            var panel = new GameObject("RoundPanel", typeof(RectTransform), typeof(Image));
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.SetParent(parent, false);
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.72f);

            title = CreateText(panel.transform, "Title", "回合结束",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 240f), new Vector2(900f, 110f), 76f,
                TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.35f));

            stats = CreateText(panel.transform, "Stats", string.Empty,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(760f, 380f), 44f,
                TextAlignmentOptions.Center, Color.white);
            stats.lineSpacing = 18f;

            restartButton = CreatePanelButton(panel.transform, "RestartButton", "再来一局",
                new Vector2(-190f, -250f), new Color(0.78f, 0.42f, 0.16f, 0.95f));

            mapSelectButton = CreatePanelButton(panel.transform, "MapSelectButton", "选择地图",
                new Vector2(190f, -250f), new Color(0.28f, 0.34f, 0.4f, 0.95f));

            panel.SetActive(false);
            return panel;
        }

        static Button CreateSmallButton(Transform parent, string name, string label,
            Vector2 anchoredPosition, Vector2 size, Color? color = null)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = buttonObject.GetComponent<Image>();
            image.color = color ?? new Color(0.28f, 0.34f, 0.4f, 0.95f);

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            var text = CreateText(buttonObject.transform, "Label", label,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, size, 40f, TextAlignmentOptions.Center, Color.white);

            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            return button;
        }

        static Button CreatePanelButton(Transform parent, string name, string label,
            Vector2 anchoredPosition, Color color)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = new Vector2(340f, 92f);

            var image = buttonObject.GetComponent<Image>();
            image.color = color;

            var button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;

            var text = CreateText(buttonObject.transform, "Label", label,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(320f, 80f), 44f,
                TextAlignmentOptions.Center, Color.white);

            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            return button;
        }

        static TMP_Text CreateText(
            Transform parent, string name, string content,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 anchoredPosition, Vector2 size, float fontSize,
            TextAlignmentOptions alignment, Color color)
        {
            var gameObject = new GameObject(name, typeof(RectTransform));
            var rect = gameObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var text = gameObject.AddComponent<TextMeshProUGUI>();
            text.text = content;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;

            var chineseFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            if (chineseFont != null)
            {
                text.font = chineseFont;
            }
            else
            {
                if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
                    text.font = TMP_Settings.defaultFontAsset;
            }

            return text;
        }

        static void ApplyColor(GameObject target, Color color, string materialName = null)
        {
            var renderer = target.GetComponent<Renderer>();
            if (renderer == null)
                return;

            string key = string.IsNullOrEmpty(materialName) ? target.name : materialName;
            var material = new Material(Shader.Find("Standard")) { color = color };
            string path = $"{MaterialFolder}/M_{key}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
                AssetDatabase.DeleteAsset(path);

            AssetDatabase.CreateAsset(material, path);
            renderer.sharedMaterial = material;
        }

        static void AddSceneToBuildSettings(string scenePath, bool first = true)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == scenePath))
                return;

            var entry = new EditorBuildSettingsScene(scenePath, true);
            if (first)
                scenes.Insert(0, entry);
            else
                scenes.Add(entry);

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static SerializedProperty FindProperty(Object target, string name)
        {
            return new SerializedObject(target).FindProperty(name);
        }

        static void SetReference(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            var property = serialized.FindProperty(field);
            if (property == null)
            {
                Debug.LogWarning($"[HuntingGroundBuilder] 字段不存在: {target.GetType().Name}.{field}");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetString(Object target, string field, string value)
        {
            var property = FindProperty(target, field);
            if (property != null)
                property.stringValue = value;

            property?.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetInt(Object target, string field, int value)
        {
            var property = FindProperty(target, field);
            if (property != null)
                property.intValue = value;

            property?.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetFloat(Object target, string field, float value)
        {
            var property = FindProperty(target, field);
            if (property != null)
                property.floatValue = value;

            property?.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetEnum(Object target, string field, int value)
        {
            var property = FindProperty(target, field);
            if (property != null)
                property.enumValueIndex = value;

            property?.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
