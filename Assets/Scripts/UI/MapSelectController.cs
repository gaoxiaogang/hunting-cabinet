using System.Collections.Generic;
using Shoot.Game;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shoot.UI
{
    /// <summary>
    /// 地图选择：卡片按 MapCatalog 在运行时克隆模板生成，3 列 × 2 行分页。
    /// 加地图只要往目录里加一条，界面自动多一张卡；超过一页自动出现翻页。
    /// </summary>
    public class MapSelectController : MonoBehaviour
    {
        [SerializeField] RectTransform cardContainer;
        [SerializeField] MapSelectButton cardTemplate;
        [SerializeField] TMP_Text totalStarsText;
        [SerializeField] TMP_Text pageLabel;
        [SerializeField] RectTransform dotsRoot;
        [SerializeField] Sprite dotSprite;

        const int Columns = 3;
        const int Rows = 2;
        const int PerPage = Columns * Rows;
        const float CardWidth = 540f;
        const float CardHeight = 312f;
        const float GapX = 36f;
        const float GapY = 24f;

        static readonly Color UnlockedColor = new Color(0.17f, 0.21f, 0.16f, 0.95f);
        static readonly Color LockedColor = new Color(0.12f, 0.12f, 0.13f, 0.9f);
        static readonly Color NameColor = new Color(1f, 0.94f, 0.82f);
        static readonly Color LockedNameColor = new Color(0.52f, 0.52f, 0.54f);

        readonly List<MapSelectButton> cards = new List<MapSelectButton>();
        readonly List<Image> dots = new List<Image>();
        Button prevButton;
        Button nextButton;
        int page;
        int PageCount => Mathf.Max(1, Mathf.CeilToInt(MapCatalog.Maps.Length / (float)PerPage));

        void Start()
        {
            BuildCards();
            BindPager();
            Refresh();
            ShowPage(0);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.LeftArrow))
                ShowPage(page - 1);
            else if (Input.GetKeyDown(KeyCode.RightArrow))
                ShowPage(page + 1);
        }

        void BuildCards()
        {
            if (cardTemplate == null || cardContainer == null)
                return;

            cardTemplate.gameObject.SetActive(false);

            foreach (var map in MapCatalog.Maps)
            {
                var card = Instantiate(cardTemplate, cardContainer);
                card.name = "Card_" + map.Id;
                card.mapId = map.Id;
                card.gameObject.SetActive(true);

                if (card.thumbnail != null)
                {
                    if (!string.IsNullOrEmpty(map.Thumbnail))
                        card.thumbnail.sprite = Resources.Load<Sprite>(map.Thumbnail);
                    card.thumbnail.enabled = card.thumbnail.sprite != null;
                }

                cards.Add(card);
            }

            BuildDots();
        }

        void BuildDots()
        {
            if (dotsRoot == null)
                return;

            foreach (var dot in dots)
                if (dot != null)
                    Destroy(dot.gameObject);
            dots.Clear();

            for (int i = 0; i < PageCount; i++)
            {
                var dotObject = new GameObject("Dot_" + i, typeof(RectTransform), typeof(Image));
                var rect = dotObject.GetComponent<RectTransform>();
                rect.SetParent(dotsRoot, false);
                rect.sizeDelta = new Vector2(14f, 14f);
                rect.anchoredPosition = new Vector2((i - (PageCount - 1) * 0.5f) * 26f, 0f);

                var image = dotObject.GetComponent<Image>();
                image.sprite = dotSprite;
                image.raycastTarget = false;
                dots.Add(image);
            }
        }

        void BindPager()
        {
            var buttons = GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                if (button.name == "PrevPageButton")
                {
                    prevButton = button;
                    button.onClick.AddListener(() => ShowPage(page - 1));
                }
                else if (button.name == "NextPageButton")
                {
                    nextButton = button;
                    button.onClick.AddListener(() => ShowPage(page + 1));
                }
            }
        }

        void ShowPage(int target)
        {
            page = Mathf.Clamp(target, 0, PageCount - 1);

            // 这一页用几行，决定整体是贴着上排还是垂直居中
            int firstIndex = page * PerPage;
            int onPage = Mathf.Clamp(cards.Count - firstIndex, 0, PerPage);
            int usedRows = Mathf.Max(1, Mathf.CeilToInt(onPage / (float)Columns));

            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                bool visible = i / PerPage == page;
                card.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                int local = i % PerPage;
                int col = local % Columns;
                int row = local / Columns;
                var rect = (RectTransform)card.transform;
                rect.anchoredPosition = new Vector2(
                    (col - (Columns - 1) * 0.5f) * (CardWidth + GapX),
                    ((usedRows - 1) * 0.5f - row) * (CardHeight + GapY));
            }

            bool showPager = PageCount > 1;
            if (pageLabel != null)
            {
                pageLabel.gameObject.SetActive(showPager);
                pageLabel.text = $"第 {page + 1} / {PageCount} 页 · 共 {cards.Count} 张";
            }

            if (dotsRoot != null)
                dotsRoot.gameObject.SetActive(showPager);

            // 只有一页时左右箭头没有意义，直接收起来
            if (prevButton != null)
            {
                prevButton.gameObject.SetActive(showPager);
                prevButton.interactable = page > 0;
            }

            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(showPager);
                nextButton.interactable = page < PageCount - 1;
            }

            for (int i = 0; i < dots.Count; i++)
                if (dots[i] != null)
                    dots[i].color = i == page ? new Color(0.22f, 0.7f, 0.42f) : new Color(0.27f, 0.29f, 0.27f);
        }

        public void Refresh()
        {
            int totalStars = Progression.TotalStars;

            if (totalStarsText != null)
                totalStarsText.text = "总星数 " + Progression.StarText(totalStars);

            foreach (var card in cards)
            {
                if (card == null)
                    continue;

                var map = MapCatalog.Find(card.mapId);
                if (map == null)
                    continue;

                bool unlocked = Progression.IsUnlocked(map);
                int stars = Progression.GetStars(map.Id);
                int best = Progression.GetBestScore(map.Id);

                if (card.nameText != null)
                {
                    card.nameText.text = map.DisplayName;
                    card.nameText.color = unlocked ? NameColor : LockedNameColor;
                }

                if (card.taglineText != null)
                    card.taglineText.text = map.Tagline;

                if (card.starsText != null)
                {
                    card.starsText.gameObject.SetActive(unlocked);
                    card.starsText.text = unlocked ? Progression.StarText(stars) : string.Empty;
                }

                if (card.detailText != null)
                    card.detailText.text = Summarize(map);

                if (card.bestText != null)
                    card.bestText.text = unlocked
                        ? (best > 0 ? "最佳 " + best : "尚未挑战")
                        : string.Empty;

                if (card.background != null)
                    card.background.color = unlocked ? UnlockedColor : LockedColor;

                if (card.lockBadge != null)
                    card.lockBadge.SetActive(!unlocked);

                if (card.lockText != null)
                    card.lockText.text = "需要 " + map.RequiredStars + " 星解锁";

                if (card.button != null)
                {
                    card.button.interactable = unlocked;
                    card.button.onClick.RemoveAllListeners();
                    if (unlocked)
                    {
                        string sceneName = map.SceneName;
                        card.button.onClick.AddListener(() => LoadMap(sceneName));
                    }
                }
            }
        }

        /// <summary>让玩家在选图前就知道这张图的规模和节奏。</summary>
        static string Summarize(MapEntry map)
        {
            if (map.Stages == null || map.Stages.Length == 0)
                return string.Empty;

            int kills = 0;
            float duration = 0f;
            foreach (var stage in map.Stages)
            {
                kills += stage.Kills;
                duration += stage.Duration;
            }

            return $"{map.Stages.Length} 阶段 · {kills} 头 · {Mathf.RoundToInt(duration)} 秒";
        }

        void LoadMap(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;

            SceneManager.LoadScene(sceneName);
        }
    }
}
