using System;
using Shoot.Game;
using Shoot.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shoot.UI
{
    /// <summary>
    /// 机台 HUD：时间、分数、弹药、命中反馈与回合结算面板。
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [Header("常驻信息")]
        [SerializeField] TMP_Text timeText;
        [SerializeField] TMP_Text scoreText;
        [SerializeField] TMP_Text ammoText;
        [SerializeField] TMP_Text messageText;
        [SerializeField] TMP_Text objectiveText;
        [SerializeField] float messageDuration = 1.1f;

        [Header("结算面板")]
        [SerializeField] GameObject roundPanel;
        [SerializeField] TMP_Text roundTitleText;
        [SerializeField] TMP_Text roundStatsText;
        [SerializeField] Button restartButton;
        [SerializeField] Button mapSelectButton;

        [Header("准星")]
        [SerializeField] CanvasGroup crosshair;

        [Header("瞄准镜")]
        [Tooltip("放大时显示的圆形镜筒遮罩")]
        [SerializeField] GameObject scopeOverlay;

        [Header("风偏（峡谷图）")]
        [Tooltip("风向与当前距离下的风偏角度")]
        [SerializeField] TMP_Text windText;
        [Tooltip("弹着点标记：把目标压在这个点上开火才会命中")]
        [SerializeField] RectTransform windMark;

        public event Action RestartRequested;
        public event Action MapSelectRequested;

        float messageHideTime = -1f;
        Coroutine hitFlash;
        int ammoCurrent;
        int ammoMax;
        bool reloading;
        int windDistance = -1;
        float windDegrees = -1f;
        float windDirection = 0f;

        void Awake()
        {
            if (restartButton != null)
                restartButton.onClick.AddListener(HandleRestartClicked);

            if (mapSelectButton != null)
                mapSelectButton.onClick.AddListener(HandleMapSelectClicked);

            if (messageText != null)
                messageText.text = string.Empty;

            if (roundPanel != null)
                roundPanel.SetActive(false);
        }

        void OnDestroy()
        {
            if (restartButton != null)
                restartButton.onClick.RemoveListener(HandleRestartClicked);

            if (mapSelectButton != null)
                mapSelectButton.onClick.RemoveListener(HandleMapSelectClicked);
        }

        void Update()
        {
            if (messageText != null && messageHideTime > 0f && Time.unscaledTime >= messageHideTime)
                ClearMessage();
        }

        void HandleRestartClicked()
        {
            RestartRequested?.Invoke();
        }

        void HandleMapSelectClicked()
        {
            MapSelectRequested?.Invoke();
        }

        public void SetTime(float seconds)
        {
            if (timeText == null)
                return;

            int value = Mathf.CeilToInt(Mathf.Max(0f, seconds));
            timeText.text = value.ToString();
            timeText.color = value <= 10
                ? new Color(1f, 0.35f, 0.3f)
                : Color.white;
        }

        public void SetScore(int score)
        {
            if (scoreText != null)
                scoreText.text = score.ToString();
        }

        /// <summary>常驻显示当前阶段目标与随机挑战进度。</summary>
        public void SetObjective(string text)
        {
            if (objectiveText != null)
                objectiveText.text = text;
        }

        public void SetAmmo(int current, int max)
        {
            ammoCurrent = current;
            ammoMax = max;
            RefreshAmmoText();
        }

        public void SetReloading(bool value)
        {
            reloading = value;
            RefreshAmmoText();
        }

        void RefreshAmmoText()
        {
            if (ammoText == null)
                return;

            if (reloading)
            {
                ammoText.text = "装填中…";
                ammoText.color = new Color(1f, 0.72f, 0.3f);
                return;
            }

            ammoText.text = $"{ammoCurrent} / {ammoMax}";
            ammoText.color = ammoCurrent <= 1
                ? new Color(1f, 0.45f, 0.35f)
                : Color.white;
        }

        /// <summary>命中瞬间放大准星，爆头/击杀放大更多，让玩家不依赖文字也能确认打中。</summary>
        public void ShowHitMarker(bool critical)
        {
            if (crosshair == null)
                return;

            if (hitFlash != null)
                StopCoroutine(hitFlash);

            hitFlash = StartCoroutine(FlashCrosshair(critical));
        }

        System.Collections.IEnumerator FlashCrosshair(bool critical)
        {
            Transform cross = crosshair.transform;
            float peak = critical ? 1.55f : 1.3f;
            const float duration = 0.18f;

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                cross.localScale = Vector3.one * Mathf.Lerp(peak, 1f, elapsed / duration);
                yield return null;
            }

            cross.localScale = Vector3.one;
            hitFlash = null;
        }

        public void ShowMiss(string text = "脱靶")
        {
            ShowMessage(string.IsNullOrEmpty(text) ? "脱靶" : text,
                new Color(0.72f, 0.72f, 0.72f), messageDuration * 0.4f);
        }

        public void ShowHitResult(ShotResult result, int gained, int combo)
        {
            bool head = result.Zone == HitZoneType.Head;

            // 分数打头、动物名去掉（正看着它）：一行里只留"这次发生了什么 + 得了多少"
            // 一枪打不死时补一个剩余血量，否则会误以为没打中
            string text;
            if (result.Killed)
            {
                text = $"+{gained}  " + (head ? "爆头击杀" : "击倒");
            }
            else
            {
                float max = result.Target != null ? result.Target.MaxHealth : 100f;
                int percent = Mathf.Clamp(
                    Mathf.CeilToInt(result.RemainingHealth / Mathf.Max(1f, max) * 100f), 1, 100);
                text = $"+{gained}  " + (head ? "爆头" : "命中") + $" · 剩 {percent}%";
            }

            if (combo >= 3)
                text += $"  · 连击 x{combo}";

            Color color = result.Killed
                ? new Color(1f, 0.84f, 0.28f)
                : new Color(0.82f, 1f, 0.82f);

            ShowMessage(text, color, messageDuration * (result.Killed ? 1.3f : 0.8f));
        }

        public void ShowMessage(string text, Color color, float duration)
        {
            if (messageText == null)
                return;

            messageText.text = text;
            messageText.color = color;
            messageHideTime = Time.unscaledTime + Mathf.Max(0.1f, duration);
        }

        public void ClearMessage()
        {
            if (messageText != null)
                messageText.text = string.Empty;

            messageHideTime = -1f;
        }

        public void SetZoomed(bool value)
        {
            if (scopeOverlay != null)
                scopeOverlay.SetActive(value);
        }

        /// <summary>
        /// 横风读数与弹着点标记。偏移量按"屏幕半高 = 1"归一化传入，
        /// 这里再换算成本画布的单位，保证不同分辨率下位置一致。
        /// </summary>
        public void SetWind(float directionSign, float degrees, float distance, float normalizedOffset)
        {
            if (windText != null)
            {
                // 每帧拼字符串会给机台机器带来无谓的 GC，读数变化才重建
                int rounded = Mathf.RoundToInt(distance);
                if (rounded != windDistance || !Mathf.Approximately(degrees, windDegrees)
                    || !Mathf.Approximately(directionSign, windDirection))
                {
                    windDistance = rounded;
                    windDegrees = degrees;
                    windDirection = directionSign;
                    windText.text = $"风偏 {degrees:F1}°  {(directionSign < 0f ? "←" : "→")}"
                                  + $"    {rounded}m";
                }
            }

            if (windMark != null)
            {
                var parent = windMark.parent as RectTransform;
                float halfHeight = parent != null ? parent.rect.height * 0.5f : 540f;

                Vector2 position = windMark.anchoredPosition;
                position.x = Mathf.Clamp(normalizedOffset * halfHeight,
                    -halfHeight * 1.8f, halfHeight * 1.8f);
                windMark.anchoredPosition = position;
            }
        }

        public void ShowRoundResult(RoundStats stats, int stars, int bestStars)
        {
            if (roundPanel == null)
                return;

            roundPanel.SetActive(true);
            ClearMessage();
            SetGameplayVisible(false);

            if (roundTitleText != null)
            {
                roundTitleText.text = stats.Score > 0
                    ? "回合结束    " + Progression.StarText(stars)
                    : "本回合未得分";
            }

            if (roundStatsText != null)
            {
                roundStatsText.text =
                    $"得分        {stats.Score}\n" +
                    $"击杀        {stats.Kills}\n" +
                    $"命中率      {stats.Accuracy * 100f:F0}%\n" +
                    $"最高连击    x{stats.BestCombo}\n" +
                    $"最高星级    {Progression.StarText(bestStars)}";
            }
        }

        /// <summary>
        /// 结算时把计时、阶段、弹药、准星全收起来：这一刻玩家只需要看结果和下一步，
        /// 背景上残留的游戏数据只会干扰判断。
        /// </summary>
        void SetGameplayVisible(bool visible)
        {
            if (timeText != null) timeText.gameObject.SetActive(visible);
            if (scoreText != null) scoreText.gameObject.SetActive(visible);
            if (ammoText != null) ammoText.gameObject.SetActive(visible);
            if (objectiveText != null) objectiveText.gameObject.SetActive(visible);
            if (messageText != null) messageText.gameObject.SetActive(visible);
            if (windText != null) windText.gameObject.SetActive(visible);
            if (windMark != null) windMark.gameObject.SetActive(visible);
            if (scopeOverlay != null) scopeOverlay.SetActive(visible);
            if (crosshair != null)
            {
                crosshair.gameObject.SetActive(visible);
                crosshair.alpha = visible ? 1f : 0f;
            }
        }

        public void HideRoundResult()
        {
            if (roundPanel != null)
                roundPanel.SetActive(false);

            SetGameplayVisible(true);
        }

    }
}
