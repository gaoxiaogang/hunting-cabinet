using System.Collections.Generic;
using Shoot.Gameplay;
using Shoot.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shoot.Game
{
    /// <summary>
    /// 灵敏度评估靶场。
    ///
    /// 说明：鼠标瞄准下射线严格沿相机正前方，弹着点必然落在准星上，
    /// 所以"打得准不准"本身不是可调项。真正决定手感的是灵敏度——
    /// 太低会拖不动，太高会甩过头。这个工具就是量化"过高"：
    /// 每次随机出靶，玩家把准星甩过去开火，统计
    ///   过冲（准星越过靶心后冲出去的度数）
    ///   稳定时间（进入靶心 1° 内并保持住的耗时）
    /// 8 次后给出建议档位。
    /// </summary>
    public class PracticeRangeController : MonoBehaviour
    {
        [SerializeField] GunTurretController gun;
        [SerializeField] Transform markerRoot;
        [SerializeField] Transform flickTarget;
        [SerializeField] TMP_Text readoutText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] Button backButton;
        [SerializeField] GameObject resultPanel;
        [SerializeField] TMP_Text resultStatsText;
        [SerializeField] TMP_Text resultVerdictText;
        [SerializeField] Button continueButton;
        [SerializeField] Button backToMapButton;
        [SerializeField] Button panelApplyButton;
        [SerializeField] GameObject controlRow;
        [SerializeField] Button tuneButton;

        const int TrialCount = 8;
        const float TargetDistance = 22f;
        const float SettleTolerance = 1f;
        const float SettleHold = 0.15f;


        readonly List<float> overshoots = new List<float>();
        readonly List<float> settleTimes = new List<float>();
        readonly List<float> missAngles = new List<float>();

        GunCalibrationPanel panel;
        AudioSource audioSource;
        [SerializeField] AudioClip hitClip;
        [SerializeField] AudioClip missClip;
        Material markerMaterial;
        bool editingMode;
        bool modalOpen;
        bool trialActive;
        bool finished;

        // 当前靶心要求的角度（与 GunTurretController 的 yaw/pitch 同一参考系）
        float targetYaw;
        float targetPitch;

        float trialStartTime;
        float settleTimer;
        float overshoot;
        bool settleDone;
        int initialSign;

        void Awake()
        {
            panel = GetComponent<GunCalibrationPanel>();

            if (panelApplyButton != null)
                panelApplyButton.onClick.AddListener(ApplySuggestion);

            if (tuneButton != null)
                tuneButton.onClick.AddListener(OpenTuning);

            if (continueButton != null)
                continueButton.onClick.AddListener(ContinueCalibration);

            if (backToMapButton != null)
                backToMapButton.onClick.AddListener(BackToMenu);

            if (resultPanel != null)
                resultPanel.SetActive(false);

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            audioSource.volume = 0.8f;

            markerMaterial = new Material(Shader.Find("Sprites/Default"))
            {
                name = "RangeMarker",
                color = new Color(0.1f, 0.1f, 0.12f, 0.95f)
            };
        }

        void OnDestroy()
        {
            if (panelApplyButton != null)
                panelApplyButton.onClick.RemoveListener(ApplySuggestion);

            if (tuneButton != null)
                tuneButton.onClick.RemoveListener(OpenTuning);

            if (continueButton != null)
                continueButton.onClick.RemoveListener(ContinueCalibration);

            if (backToMapButton != null)
                backToMapButton.onClick.RemoveListener(BackToMenu);

            if (markerMaterial != null)
                Destroy(markerMaterial);
        }


        /// <summary>打中气球按准度给不同音高，打空给一声沉闷低音，闭眼也能听出好坏。</summary>
        void PlayHitFeedback(float distanceToBall, bool hit)
        {
            if (audioSource == null)
                return;

            if (hit && hitClip != null)
            {
                // 越靠近球心音高越高，闭眼也能听出这一枪准不准
                float closeness = Mathf.Clamp01(1f - distanceToBall / 0.45f);
                audioSource.pitch = Mathf.Lerp(0.95f, 1.5f, closeness);
                audioSource.PlayOneShot(hitClip, 0.75f);
            }
            else if (!hit && missClip != null)
            {
                audioSource.pitch = 0.7f;
                audioSource.PlayOneShot(missClip, 0.5f);
            }
        }

        void OnEnable()
        {
            if (gun != null)
                gun.ShotResolved += HandleShot;

            editingMode = false;
            modalOpen = false;

            if (resultPanel != null)
                resultPanel.SetActive(false);

            if (controlRow != null)
                controlRow.SetActive(false);

            if (gun != null)
                gun.SetInputEnabled(true);

            Restart();
            UpdateHint();
        }

        void OnDisable()
        {
            if (gun != null)
                gun.ShotResolved -= HandleShot;
        }

        void Update()
        {
            // 结果面板是模态的：光标已释放、射击已停用，这里不再处理任何输入
            if (modalOpen)
                return;

            if (Input.GetKeyDown(KeyCode.Tab) || (editingMode && Input.GetKeyDown(KeyCode.Escape)))
            {
                SetEditing(!editingMode);
                return;
            }

            if (editingMode)
                return;

            if (Input.GetKeyDown(KeyCode.LeftBracket)) panel?.Slower();
            if (Input.GetKeyDown(KeyCode.RightBracket)) panel?.Faster();
            if (Input.GetKeyDown(KeyCode.X)) panel?.ToggleInvertX();
            if (Input.GetKeyDown(KeyCode.Y)) panel?.ToggleInvertY();

            if (Input.GetKeyDown(KeyCode.R))
                Restart();

            TrackAim();
        }

        /// <summary>逐帧记录准星轨迹：越过靶心记过冲，进入容差并保持记稳定。</summary>
        void TrackAim()
        {
            if (!trialActive || gun == null)
                return;

            float dyaw = gun.CurrentYaw - targetYaw;
            float dpitch = gun.CurrentPitch - targetPitch;
            float error = Mathf.Sqrt(dyaw * dyaw + dpitch * dpitch);

            // 一开始准星在靶心某一侧，越过靶心（符号翻转）后冲出去的最大距离就是过冲
            int sign = dyaw >= 0f ? 1 : -1;
            if (sign != initialSign)
                overshoot = Mathf.Max(overshoot, Mathf.Abs(dyaw));

            if (error <= SettleTolerance)
            {
                settleTimer += Time.deltaTime;
                if (!settleDone && settleTimer >= SettleHold)
                {
                    settleDone = true;
                    // 在稳住的那一刻记样本；提前开火的人不会进这个分支
                    settleTimes.Add(Time.time - trialStartTime);
                }
            }
            else
            {
                settleTimer = 0f;
            }

            if (!settleDone)
                SetReadout(TrialLabel(), new Color(1f, 0.92f, 0.7f));
        }

        string TrialLabel() => "第 " + (overshoots.Count + 1) + " / " + TrialCount + " 次";

        void StartTrial()
        {
            if (gun == null || flickTarget == null)
                return;

            if (overshoots.Count >= TrialCount)
            {
                Finish();
                return;
            }

            // 相对当前视线随机偏一个角度，逼一次真实甩枪；
            // 但最终位置要被限制在挡弹墙范围内，避免飞到够不到的高度
            float offsetYaw = Random.Range(-18f, 18f);
            float offsetPitch = Random.Range(-1f, 6f);

            // 水平也要夹到机台转动范围内，否则靶子会出现在转不过去的角度上
            float yawMargin = gun.YawLimit - 6f;
            float wantedYaw = Mathf.Clamp(gun.CurrentYaw + offsetYaw, -yawMargin, yawMargin);
            float wantedPitch = Mathf.Clamp(gun.CurrentPitch + offsetPitch,
                gun.MinPitch + 3f, gun.MaxPitch - 3f);

            Vector3 cameraPosition = gun.AimCamera.transform.position;
            Vector3 direction = Quaternion.Euler(-wantedPitch, wantedYaw, 0f) * Vector3.forward;
            Vector3 position = cameraPosition + direction * TargetDistance;
            position.y = Mathf.Clamp(position.y, 1.2f, 4.6f);

            flickTarget.position = position;
            flickTarget.LookAt(cameraPosition);
            flickTarget.gameObject.SetActive(true);

            // 以靶子的实际位置反算所需角度：随便落在哪都保证在机台的转动范围内
            Vector3 toTarget = position - cameraPosition;
            targetYaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
            targetPitch = Mathf.Asin(Mathf.Clamp(toTarget.y / toTarget.magnitude, -1f, 1f)) * Mathf.Rad2Deg;

            overshoot = 0f;
            settleTimer = 0f;
            settleDone = false;
            trialStartTime = Time.time;
            trialActive = true;

            float dyaw = gun.CurrentYaw - targetYaw;
            initialSign = dyaw >= 0f ? 1 : -1;

            SetReadout(TrialLabel(), new Color(1f, 0.92f, 0.7f));
            UpdateHint();
        }

        void HandleShot(ShotResult result)
        {
            if (editingMode)
                return;

            if (!trialActive)
                return;

            trialActive = false;

            float dyaw = gun.CurrentYaw - targetYaw;
            float dpitch = gun.CurrentPitch - targetPitch;
            float error = Mathf.Sqrt(dyaw * dyaw + dpitch * dpitch);

            // 红球没有碰撞体，用弹着点到球心的距离判断是否打中
            float distanceToBall = flickTarget != null && flickTarget.gameObject.activeSelf
                ? Vector3.Distance(result.Point, flickTarget.position)
                : 99f;
            bool hitBall = distanceToBall <= 0.45f;
            PlayHitFeedback(distanceToBall, hitBall);

            // 命中时让球消失并留一小段空档，玩家才看得见"打爆了"；
            // 打空则直接进入下一枪
            if (hitBall && flickTarget != null)
            {
                flickTarget.gameObject.SetActive(false);
                StartCoroutine(NextTrialAfter(0.2f));
            }
            else
            {
                AdvanceTrial();
            }

            overshoots.Add(overshoot);
            missAngles.Add(error);


            SpawnMarker(result.Point, result.Normal);
        }

        void AdvanceTrial()
        {
            if (overshoots.Count >= TrialCount)
                Finish();
            else
                StartTrial();
        }

        System.Collections.IEnumerator NextTrialAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            AdvanceTrial();
        }

        void Finish()
        {
            finished = true;
            trialActive = false;

            if (flickTarget != null)
                flickTarget.gameObject.SetActive(false);

            float avgOvershoot = Average(overshoots);
            float avgSettle = Average(settleTimes);
            float avgMiss = Average(missAngles);

            int current = CurrentLevel();
            int delta = SuggestDelta(avgOvershoot, avgMiss);

            string numbers = $"平均过冲 {avgOvershoot:F1}°    平均停留 {avgSettle:F2}s    平均偏差 {avgMiss:F1}°";

            // 不判定通过与否，只报数据和方向性提示，收不收手由玩家决定
            string hint;
            Color color;
            if (delta < 0)
            {
                hint = $"偏快：过冲和落点都偏大，可下调 { -delta } 档（当前 {current} 档）";
                color = new Color(1f, 0.82f, 0.55f);
            }
            else
            {
                hint = $"合适：当前 {current} 档就够了，保持即可";
                color = new Color(0.75f, 1f, 0.75f);
            }

            SetReadout($"{numbers}\n{hint}", color);

            if (audioSource != null)
            {
                var clip = delta < 0 ? missClip : hitClip;
                if (clip != null)
                {
                    audioSource.pitch = delta < 0 ? 0.7f : 1.45f;
                    audioSource.PlayOneShot(clip, 0.85f);
                }
            }

            ShowResult(numbers, hint, color);
        }

        /// <summary>弹出结果面板，同时停用射击并释放光标，玩家不需要知道 Tab。</summary>
        void ShowResult(string stats, string verdict, Color color)
        {
            modalOpen = true;

            // 数据已经在面板上了，顶部读数清空，避免两边重复
            if (readoutText != null)
                readoutText.text = string.Empty;

            if (gun != null)
                gun.SetInputEnabled(false);

            if (resultPanel != null)
                resultPanel.SetActive(true);

            if (resultStatsText != null)
                resultStatsText.text = stats;

            if (resultVerdictText != null)
            {
                resultVerdictText.text = verdict;
                resultVerdictText.color = color;
            }

            if (panelApplyButton != null)
            {
                int delta = SuggestDelta(Average(overshoots), Average(missAngles));
                panelApplyButton.gameObject.SetActive(delta < 0);
            }
        }

        /// <summary>从结果面板直接进设置模式，让原本不可见的 Tab 入口变得可见。</summary>
        public void OpenTuning()
        {
            modalOpen = false;

            if (resultPanel != null)
                resultPanel.SetActive(false);

            SetEditing(true);
        }

        public void ContinueCalibration()
        {
            modalOpen = false;

            if (resultPanel != null)
                resultPanel.SetActive(false);

            if (gun != null)
                gun.SetInputEnabled(!editingMode);

            Restart();
        }

        static float Average(List<float> values)
        {
            if (values.Count == 0)
                return 0f;

            float sum = 0f;
            for (int i = 0; i < values.Count; i++)
                sum += values[i];

            return sum / values.Count;
        }

        /// <summary>
        /// 只在"甩过头"这个方向上给建议。准确度已经很好时不再上调——
        /// 慢而准的玩家被推着调快只会更糟。
        /// </summary>
        static int SuggestDelta(float overshoot, float miss)
        {
            if (overshoot >= 5f || miss >= 2f)
                return -2;
            if (overshoot >= 3f || miss >= 1.5f)
                return -1;

            return 0;
        }

        static int CurrentLevel() => GameSettings.LevelForSensitivity(GameSettings.Sensitivity);

        void ApplySuggestion()
        {
            if (overshoots.Count == 0)
                return;

            int delta = SuggestDelta(Average(overshoots), Average(missAngles));
            if (delta == 0)
                return;

            int suggested = Mathf.Clamp(CurrentLevel() + delta, 1, 10);
            GameSettings.Sensitivity = GameSettings.SensitivityForLevel(suggested);
            panel?.RefreshLabels();
            ContinueCalibration();
        }

        void Restart()
        {
            overshoots.Clear();
            settleTimes.Clear();
            missAngles.Clear();
            finished = false;
            StartTrial();
        }

        /// <summary>
        /// 两套界面互斥：校准时只留读数和靶球，控件全部隐藏；
        /// 设置模式才显示灵敏度/方向按钮，并暂停出靶——中途改参数会让测量失效。
        /// </summary>
        void SetEditing(bool editing)
        {
            editingMode = editing;

            if (gun != null)
                gun.SetInputEnabled(!editing);

            if (controlRow != null)
                controlRow.SetActive(editing);

            if (flickTarget != null)
                flickTarget.gameObject.SetActive(!editing && !finished);

            if (readoutText != null)
                readoutText.text = string.Empty;

            if (editing)
            {
                trialActive = false;
            }
            else
            {
                // 改了参数，之前那几发的数据就不作数了，回来直接重开一轮。
                // 也顺带修掉"跑完 8 发后再进设置，出来没有气球"的死路。
                Restart();
            }

            UpdateHint();
        }

        void UpdateHint()
        {
            if (hintText == null)
                return;

            if (editingMode)
            {
                hintText.text = "设置模式：调完按 Tab 继续校准";
                hintText.color = new Color(1f, 0.86f, 0.5f);
                return;
            }

            // 进入校准的头一枪前给出明确指示，之后不再打扰
            if (overshoots.Count == 0)
            {
                hintText.text = "射击红色气球\n<size=22><color=#B8BEB2>Tab 调灵敏度</color></size>";
                hintText.color = new Color(1f, 0.92f, 0.55f);
            }
            else
            {
                hintText.text = string.Empty;
            }
        }

        void BackToMenu()
        {
            SceneManager.LoadScene(MapCatalog.MapSelectSceneName);
        }

        void SpawnMarker(Vector3 point, Vector3 normal)
        {
            if (point == Vector3.zero || markerRoot == null)
                return;

            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "ImpactMarker";
            var collider = marker.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            marker.transform.SetParent(markerRoot, true);
            marker.transform.position = point + normal.normalized * 0.01f;
            marker.transform.localScale = new Vector3(0.06f, 0.06f, 0.02f);
            marker.GetComponent<Renderer>().sharedMaterial = markerMaterial;
        }

        void SetReadout(string text, Color color)
        {
            if (readoutText == null)
                return;

            readoutText.text = text;
            readoutText.color = color;
        }
    }
}
