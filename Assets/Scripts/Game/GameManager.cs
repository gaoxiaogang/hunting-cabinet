using System;
using Shoot.Gameplay;
using Shoot.UI;
using UnityEngine;

namespace Shoot.Game
{
    public struct RoundStats
    {
        public int Score;
        public int Kills;
        public int ShotsFired;
        public int Hits;
        public int BestCombo;

        public float Accuracy => ShotsFired > 0 ? (float)Hits / ShotsFired : 0f;
    }

    /// <summary>
    /// 回合流程：限时、计分、连击、结算与重开。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("装配")]
        [SerializeField] GunTurretController gun;
        [SerializeField] PreySpawner spawner;
        [SerializeField] HudController hud;
        [Tooltip("对应 MapCatalog 里的地图 Id，结算时用来记录星级与最高分")]
        [SerializeField] string mapId;

        [Header("回合")]
        [SerializeField] float roundDuration = 90f;
        [SerializeField] bool autoStart = true;

        [Header("计分")]
        [SerializeField] int hitScore = 20;
        [SerializeField] int comboStep = 15;
        [SerializeField] int comboBonusCap = 150;
        [Tooltip("每 100 米距离额外加的分；0 表示不启用（峡谷图用它奖励远射）")]
        [SerializeField] int distanceBonusPer100m;
        [Tooltip("击倒空中目标的额外加分；0 表示不启用（鹰击长空用）")]
        [SerializeField] int airKillBonus;
        [Tooltip("一枪毙命的额外加分；0 表示不启用（夜猎用）")]
        [SerializeField] int cleanKillBonus;
        [Tooltip("脱靶提示文案，沼泽图用它提示惊群")]
        [SerializeField] string missMessage = "脱靶";

        int shotsFired;
        int hits;
        int combo;
        int bestCombo;

        // 阶段目标：数据来自 MapCatalog，超时即回合结束
        StageDef[] stages;
        int stageIndex;
        int stageKills;

        // 每回合随机一个附加挑战
        const int ChallengeHeadshot = 0;
        const int ChallengeCombo = 1;
        const int ChallengeNoMiss = 2;
        const int ChallengeDoubleKill = 3;

        /// <summary>本局允许出现的挑战类型；留空表示三种经典挑战随机会。</summary>
        [SerializeField] int[] challengeKinds;
        float lastKillTime = -99f;

        /// <summary>阶段切换事件：下标是新的阶段序号（0 起）。</summary>
        public event System.Action<int> StageChanged;

        bool challengeActive;
        bool challengeDone;
        int challengeKind;
        int challengeProgress;
        int challengeTarget;
        int challengeBonus;
        string challengeDesc;

        public bool IsPlaying { get; private set; }
        public float TimeLeft { get; private set; }
        public float RoundDuration => roundDuration;
        public int Score { get; private set; }
        public int Kills { get; private set; }
        public int Combo => combo;

        void Awake()
        {
            Instance = this;
        }

        void OnEnable()
        {
            if (gun != null)
            {
                gun.ShotResolved += HandleShotResolved;
                gun.AmmoChanged += HandleAmmoChanged;
                gun.ReloadingChanged += HandleReloadingChanged;
                gun.ZoomChanged += HandleZoomChanged;
            }

            if (hud != null)
            {
                hud.RestartRequested += BeginRound;
                hud.MapSelectRequested += HandleMapSelectRequested;
            }
        }

        void OnDisable()
        {
            if (gun != null)
            {
                gun.ShotResolved -= HandleShotResolved;
                gun.AmmoChanged -= HandleAmmoChanged;
                gun.ReloadingChanged -= HandleReloadingChanged;
                gun.ZoomChanged -= HandleZoomChanged;
            }

            if (hud != null)
            {
                hud.RestartRequested -= BeginRound;
                hud.MapSelectRequested -= HandleMapSelectRequested;
            }
        }

        void Start()
        {
            if (autoStart)
                BeginRound();
        }

        void Update()
        {
            if (!IsPlaying)
                return;

            TimeLeft -= Time.deltaTime;
            if (hud != null)
                hud.SetTime(TimeLeft);

            if (TimeLeft <= 0f)
                EndRound();
        }

        public void BeginRound()
        {
            Score = 0;
            Kills = 0;
            shotsFired = 0;
            hits = 0;
            combo = 0;
            bestCombo = 0;
            IsPlaying = true;

            // 阶段目标来自地图配置，每局从第一阶段开始
            var map = MapCatalog.Find(mapId);
            stages = map != null ? map.Stages : null;
            stageIndex = 0;
            stageKills = 0;
            TimeLeft = stages != null && stages.Length > 0 ? stages[0].Duration : roundDuration;

            StageChanged?.Invoke(0);
            PickChallenge();

            if (hud != null)
            {
                hud.HideRoundResult();
                hud.SetScore(0);
                hud.SetTime(TimeLeft);
                hud.ClearMessage();
            }

            if (gun != null)
            {
                gun.ResetWeapon();
                gun.SetInputEnabled(true);
            }

            if (hud != null && gun != null)
            {
                hud.SetAmmo(gun.Ammo, gun.MagazineSize);
                hud.SetReloading(false);
                hud.SetZoomed(false);
            }

            if (spawner != null)
                spawner.ResetAndFill();

            UpdateObjectiveHud();
        }

        /// <summary>达成当前阶段目标，进入下一阶段；全部完成即结束回合。</summary>
        void AdvanceStage()
        {
            stageIndex++;

            if (stages == null || stageIndex >= stages.Length)
            {
                EndRound();
                return;
            }

            stageKills = 0;
            TimeLeft = stages[stageIndex].Duration;

            if (spawner != null)
                spawner.TopUp();

            StageChanged?.Invoke(stageIndex);

            if (hud != null)
                hud.ShowMessage($"阶段 {stageIndex + 1}：{stages[stageIndex].Title}",
                    new Color(1f, 0.9f, 0.55f), 1.8f);

            UpdateObjectiveHud();
        }

        /// <summary>每局随机抽一个附加挑战，给重复游玩一点变数。</summary>
        void PickChallenge()
        {
            challengeActive = true;
            challengeDone = false;
            challengeProgress = 0;
            if (challengeKinds != null && challengeKinds.Length > 0)
                challengeKind = challengeKinds[UnityEngine.Random.Range(0, challengeKinds.Length)];
            else
                challengeKind = UnityEngine.Random.Range(0, 3);

            switch (challengeKind)
            {
                case ChallengeHeadshot:
                    challengeTarget = 3;
                    challengeBonus = 300;
                    challengeDesc = "爆头 3 次";
                    break;

                case ChallengeCombo:
                    challengeTarget = 5;
                    challengeBonus = 300;
                    challengeDesc = "达成 5 连击";
                    break;

                case ChallengeDoubleKill:
                    challengeTarget = 1;
                    challengeBonus = 400;
                    challengeDesc = "2.5 秒内连续击倒 2 头";
                    break;

                default:
                    challengeKind = ChallengeNoMiss;
                    challengeTarget = 4;
                    challengeBonus = 400;
                    challengeDesc = "不脱靶击倒 4 头";
                    break;
            }
        }

        void UpdateObjectiveHud()
        {
            if (hud == null)
                return;

            string text = string.Empty;

            // 阶段是主线（不达标就结束），挑战只是加分项，视觉上必须降级
            if (stages != null && stageIndex < stages.Length)
            {
                var stage = stages[stageIndex];
                text = $"<size=34>阶段 {stageIndex + 1}/{stages.Length}  {stage.Title}"
                     + $"    击倒 {stageKills}/{stage.Kills}</size>";
            }

            if (challengeActive)
            {
                text += $"      <size=24><color=#9FA79A>挑战 {challengeDesc}"
                      + $"  {challengeProgress}/{challengeTarget}</color></size>";
            }

            hud.SetObjective(text);
        }

        public void EndRound()
        {
            if (!IsPlaying)
                return;

            IsPlaying = false;
            TimeLeft = 0f;

            if (gun != null)
            {
                gun.SetInputEnabled(false);
                gun.ExitZoom();
            }

            if (spawner != null)
                spawner.SetRunning(false);

            if (hud != null)
            {
                RoundStats stats = BuildStats();
                int stars = ReportProgress(stats);
                hud.ShowRoundResult(stats, stars, GetBestStars());
            }
        }

        /// <summary>结算时记录星级与最高分，返回本局获得的星数。</summary>
        int ReportProgress(RoundStats stats)
        {
            var map = MapCatalog.Find(mapId);
            if (map == null)
                return 0;

            int stars = Progression.StarsForScore(map, stats.Score);
            Progression.Report(map.Id, stars, stats.Score);
            return stars;
        }

        int GetBestStars()
        {
            var map = MapCatalog.Find(mapId);
            return map == null ? 0 : Progression.GetStars(map.Id);
        }

        RoundStats BuildStats()
        {
            return new RoundStats
            {
                Score = Score,
                Kills = Kills,
                ShotsFired = shotsFired,
                Hits = hits,
                BestCombo = bestCombo
            };
        }

        /// <summary>结算面板的"返回地图选择"按钮。</summary>
        void HandleMapSelectRequested()
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(MapCatalog.MapSelectSceneName);
        }

        void HandleAmmoChanged(int current, int max)
        {
            if (hud != null)
                hud.SetAmmo(current, max);
        }

        void HandleReloadingChanged(bool value)
        {
            if (hud != null)
                hud.SetReloading(value);
        }

        void HandleZoomChanged(bool value)
        {
            if (hud != null)
                hud.SetZoomed(value);
        }

        void HandleShotResolved(ShotResult result)
        {
            if (!IsPlaying)
                return;

            shotsFired++;

            if (!result.HitPrey)
            {
                combo = 0;

                // "不脱靶"挑战：打空一次就清零重来
                if (challengeActive && !challengeDone && challengeKind == ChallengeNoMiss &&
                    challengeProgress > 0)
                {
                    challengeProgress = 0;
                    UpdateObjectiveHud();
                }

                if (hud != null)
                    hud.ShowMiss(missMessage);
                return;
            }

            hits++;
            combo++;
            bestCombo = Mathf.Max(bestCombo, combo);

            int gained = hitScore;

            // 远射奖励：命中的距离越远分越高，逼玩家去够远处的目标而不是挑近的打
            if (distanceBonusPer100m > 0 && result.Distance > 0f)
                gained += Mathf.RoundToInt(distanceBonusPer100m * result.Distance / 100f);

            if (result.Killed)
            {
                Kills++;
                int baseScore = result.Target != null ? result.Target.BaseScore : 100;
                gained += result.Zone == HitZoneType.Head ? baseScore * 2 : baseScore;

                // 空中目标奖励：飞鸟更难打，值更多分
                if (airKillBonus > 0 && result.Target != null && result.Target.IsFlying)
                    gained += airKillBonus;

                // 干净击杀奖励：夜猎图奖励"一发解决"而不是追着补枪
                if (cleanKillBonus > 0 && result.CleanKill)
                    gained += cleanKillBonus;
            }

            int comboBonus = Mathf.Min(comboStep * Mathf.Max(0, combo - 1), comboBonusCap);
            gained += comboBonus;
            Score += gained;

            if (hud != null)
            {
                hud.SetScore(Score);
                hud.ShowHitMarker(result.Killed || result.Zone == HitZoneType.Head);
                hud.ShowHitResult(result, gained, combo);
            }

            TrackChallenge(result);
            TrackStage(result);
        }

        void TrackChallenge(ShotResult result)
        {
            if (!challengeActive || challengeDone)
                return;

            switch (challengeKind)
            {
                case ChallengeHeadshot:
                    if (result.Zone == HitZoneType.Head)
                        challengeProgress++;
                    break;

                case ChallengeCombo:
                    challengeProgress = combo;
                    break;

                case ChallengeNoMiss:
                    if (result.Killed)
                        challengeProgress++;
                    break;

                case ChallengeDoubleKill:
                    if (!result.Killed)
                        break;
                    if (Time.time - lastKillTime <= 2.5f)
                        challengeProgress++;
                    lastKillTime = Time.time;
                    break;
            }

            if (challengeProgress >= challengeTarget)
            {
                challengeDone = true;
                Score += challengeBonus;
                if (hud != null)
                {
                    hud.SetScore(Score);
                    hud.ShowMessage("挑战完成  +" + challengeBonus,
                        new Color(1f, 0.9f, 0.5f), 1.8f);
                }
            }

            UpdateObjectiveHud();
        }

        void TrackStage(ShotResult result)
        {
            if (!result.Killed || stages == null || stageIndex >= stages.Length)
                return;

            stageKills++;

            if (stageKills >= stages[stageIndex].Kills)
                AdvanceStage();
            else
                UpdateObjectiveHud();
        }
    }
}
