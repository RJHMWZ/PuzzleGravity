using UnityEngine;
using UnityEngine.UI;

namespace PrismFoundry
{
    public sealed class FoundryHud : MonoBehaviour
    {
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private Text score;
        [SerializeField] private Text best;
        [SerializeField] private Text guidance;
        [SerializeField] private Text overlayTitle;
        [SerializeField] private Text overlayBody;
        [SerializeField] private Text actionLabel;
        [SerializeField] private Text soundLabel;
        [SerializeField] private Text level;
        [SerializeField] private RectTransform progress;
        [SerializeField] private GameObject pauseButton;
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private Text toast;

        private int targetScore;
        private int shownScore;
        private float scoreTween;
        private float scorePop;
        private float toastTime;
        private Rect lastSafeArea;
        private int lastWidth;
        private int lastHeight;
        private RectTransform powers, deadline, map;
        private Button levels;
        private Text count;
        private readonly Button[] tools = new Button[3];
        private readonly Text[] toolLabels = new Text[3];
        private readonly Button[] slots = new Button[FoundryJourney.PerWorld];
        private readonly Text[] numbers = new Text[FoundryJourney.PerWorld];
        private readonly Transform[] ratings = new Transform[FoundryJourney.PerWorld];
        private RectTransform medals;
        private float awardTime;
        private GameObject hintShade;
        internal FoundryHome Home { get; private set; }

        internal FoundryCut CreateMenu(FoundryGame game)
        {
            // Older scenes have four buttons. Reuse one row for the entire campaign.
            for (int i = 0; i < slots.Length; i++)
            {
                var rect = map.Find("Level " + i) as RectTransform;
                if (!rect)
                {
                    rect = Instantiate((RectTransform)slots[0].transform, map, false);
                    rect.name = "Level " + i;
                }
                rect.anchoredPosition = new Vector2((i - 2) * 180, -21);
                rect.sizeDelta = new Vector2(164, 174);
                slots[i] = rect.GetComponent<Button>();
                // A cloned button otherwise retains the template's serialized level index.
                int index = i;
                slots[i].onClick = new Button.ButtonClickedEvent();
                slots[i].onClick.AddListener(() => game.SelectLevel(index));
                numbers[i] = rect.Find("Number").GetComponent<Text>();
                ratings[i] = rect.Find("Rating");
            }
            Home = new FoundryHome(transform, best, game);
            return FoundryCut.Create(transform);
        }
        private static readonly Color Active = new Color32(113,255,228,255);
        private static readonly Color Spent = new Color32(116,124,159,255);

        public bool TryPrepare()
        {
            if (!safeArea) safeArea = transform.Find("Safe Area") as RectTransform;
            if (!safeArea) return false;
            if (!level) level = safeArea.Find("Header/Stage")?.GetComponent<Text>();
            if (!progress) progress = safeArea.Find("Header/Stage Track/Progress") as RectTransform;
            if (!overlay) return false;
            hintShade = safeArea.Find("Hint Shade")?.gameObject;
            levels = overlay.transform.Find("Levels")?.GetComponent<Button>();
            powers = safeArea.Find("Powers") as RectTransform;
            deadline = safeArea.Find("Deadline") as RectTransform;
            map = safeArea.Find("Worlds") as RectTransform;
            count = safeArea.Find("Count")?.GetComponent<Text>();
            medals = overlay.transform.Find("Rating") as RectTransform;
            if (!powers || !deadline || !map || !count || !levels || !medals || powers.childCount < 3) return false;
            for (int i = 0; i < 3; i++)
            {
                tools[i] = powers.GetChild(i).GetComponent<Button>();
                toolLabels[i] = powers.GetChild(i).Find("State")?.GetComponent<Text>();
                if (!tools[i] || !toolLabels[i]) return false;
            }
            return level && progress && score && best && guidance && overlayTitle && overlayBody &&
                actionLabel && soundLabel && pauseButton && overlay && toastGroup && toast;
        }

        public void ResetScore(int record)
        {
            scoreTween = 0f;
            shownScore = 0;
            targetScore = 0;
            scorePop = 0f;
            score.text = "0";
            score.rectTransform.localScale = Vector3.one;
            SetBest(record);
            toastGroup.alpha = 0f;
            toastTime = 0f;
        }

        public void SetScore(int value) => targetScore = value;
        public void SetBest(int value) => best.text = "BEST  " + value;
        public void SetLevel(int number, int target)
        {

            level.text = $"LEVEL  {number:D2}";
            ShowProgress(0, target);
            SetDeadline(0f);
            CloseMap();
        }

        public void ShowProgress(int passed, int target)
        {
            count.text = $"{passed} / {target}  GATES";
            progress.anchorMax = new Vector2((float)passed / target, 1f);
        }

        public void SetDeadline(float fraction) =>
            deadline.localScale = new Vector3(Mathf.Clamp01(fraction),1,1);

        public void SetTools(bool freezeUsed, bool alignUsed, bool shieldUsed, float frozen, bool armed)
        {
            int seconds = Mathf.CeilToInt(frozen);
            Tool(0, freezeUsed, seconds > 0, seconds > 0 ? seconds + "s" : "FREEZE");
            Tool(1, alignUsed, false, "ALIGN");
            Tool(2, shieldUsed, armed, armed ? "ARMED" : "SHIELD");
        }

        private void Tool(int index, bool used, bool active, string label)
        {
            tools[index].interactable = !used;
            var colors = tools[index].colors;
            Color off = active ? Color.white : new Color(.34f,.34f,.45f,.72f);
            if (colors.disabledColor != off)
            {
                colors.disabledColor = off;
                tools[index].colors = colors;
            }
            toolLabels[index].text = used && !active ? "USED" : label;
            toolLabels[index].color = active ? Active : used ? Spent : Color.white;
        }

        public void SetSound(bool muted)
        {
            soundLabel.text = muted ? "OFF" : "ON";
            Home.SetSound(muted);
        }

        public void ShowHint(string hint, bool aligned)
        {
            if (hintShade) hintShade.SetActive(powers.gameObject.activeSelf && hint.Length > 0);
            guidance.text = hint;
            guidance.color = aligned ? new Color32(98, 255, 220, 255) : new Color32(242, 230, 255, 255);
        }

        public void ShowIntro(int number)
        {
            safeArea.gameObject.SetActive(false);
            Home.Show(number);
        }

        private void ShowBoard()
        {
            Home.Hide();
            safeArea.gameObject.SetActive(true);
        }

        private void OnDestroy() => Home?.Dispose();

        public void ShowPause()
        {
            ShowOverlay("Paused", "Drag to rotate   /   Keys 1, 2, 3 use powers", "RESUME");
        }

        public void ShowResults(int number, int passed, int target) =>
            ShowOverlay("Try again", $"Level {number}    ·    {passed} of {target} gates    ·    Powers refilled", "RETRY");

        private static void Stars(Transform parent, int filled)
        {
            for (int i = 0; i < 3; i++)
                parent.GetChild(i).GetComponent<Image>().color = i < filled ?
                    new Color32(255,213,80,255) : new Color32(80,91,144,255);
        }

        public void ShowClear(int number, int stars, int perfect, int target)
        {
            bool last = number == FoundryJourney.Last;
            string next = last ? "All worlds cleared" : "Next   " + FoundryJourney.Title(number + 1);
            ShowOverlay(last ? "Journey complete" : $"Level {number:D2} clear",
                $"{perfect}/{target} perfect    ·    {next}", last ? "REPLAY LEVELS" : "NEXT LEVEL");
            PositionMedals();
            medals.gameObject.SetActive(true);
            Stars(medals,stars);
            awardTime = 0f;
            AnimateStars();
        }

        private void AnimateStars()
        {
            for (int i = 0; i < 3; i++)
            {
                var star = medals.GetChild(i);
                float t = Mathf.Clamp01((awardTime - i * .115f) / .36f);
                float ease = 1f - (1f - t) * (1f - t) * (1f - 2.8f * t);
                star.localScale = Vector3.one * (ease * (i == 1 ? 1.17f : 1f));
                star.localRotation = Quaternion.Euler(0f, 0f, (1f-t)*75f+(1-i)*13f);
            }
        }

        public void ShowMap(int page)
        {
            ShowBoard();
            toastTime = 0f;
            toastGroup.alpha = 0f;
            overlay.gameObject.SetActive(false);
            map.gameObject.SetActive(true);
            safeArea.Find("Header").gameObject.SetActive(false);
            score.gameObject.SetActive(false);
            count.gameObject.SetActive(false);
            int first = page * FoundryJourney.PerWorld + 1;
            int unlocked = FoundryJourney.Unlocked;
            map.Find("World").GetComponent<Text>().text = $"WORLD  {page+1:D2}  /  {FoundryJourney.WorldCount:D2}";
            map.Find("Name").GetComponent<Text>().text = FoundryJourney.Title(first);
            map.Find("Previous").GetComponent<Button>().interactable = page > 0;
            map.Find("Next").GetComponent<Button>().interactable = page < FoundryJourney.WorldCount - 1;
            map.Find("Help").GetComponent<Text>().text = first > unlocked ?
                $"Clear level {first-1} to enter" : "Perfect every gate to earn three stars";
            for (int i = 0; i < FoundryJourney.PerWorld; i++)
            {
                int number = first + i;
                slots[i].interactable = number <= unlocked;
                numbers[i].text = number.ToString("D2");
                numbers[i].color = number <= unlocked ? Active : Spent;
                Stars(ratings[i],FoundryJourney.Stars(number));
            }
        }

        public void CloseMap()
        {
            map.gameObject.SetActive(false);
            safeArea.Find("Header").gameObject.SetActive(true);
            score.gameObject.SetActive(true);
            count.gameObject.SetActive(false);
            overlay.gameObject.SetActive(true);
        }

        public bool OverButton(Vector2 point)
        {
            if (powers.gameObject.activeSelf)
                foreach (var button in tools)
                    if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)button.transform,point)) return true;
            if (overlay.gameObject.activeSelf &&
                RectTransformUtility.RectangleContainsScreenPoint((RectTransform)overlay.transform,point)) return true;
            return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)soundLabel.transform.parent, point)
                || (pauseButton.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, point))
                || (overlay.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)actionLabel.transform.parent, point));
        }

        public void ShowRun()
        {
            ShowBoard();
            Home.OfferHome(false);
            count.gameObject.SetActive(true);
            overlay.gameObject.SetActive(false);
            powers.gameObject.SetActive(true);
            if (hintShade) hintShade.SetActive(guidance.text.Length > 0);
            deadline.gameObject.SetActive(true);
            guidance.gameObject.SetActive(true);
            pauseButton.SetActive(true);
        }

        public void HideControls()
        {
            powers.gameObject.SetActive(false);
            if (hintShade) hintShade.SetActive(false);
            deadline.gameObject.SetActive(false);
            guidance.gameObject.SetActive(false);
            pauseButton.SetActive(false);
        }

        private void ShowOverlay(string title, string body, string action)
        {
            HideControls();
            Home.OfferHome(true);
            count.gameObject.SetActive(false);
            levels.interactable = true;
            medals.gameObject.SetActive(false);
            overlayTitle.text = title;
            overlayBody.text = body;
            actionLabel.text = action;
            overlay.alpha = 0f;
            overlay.transform.localScale = Vector3.one * .96f;
            overlay.gameObject.SetActive(true);
        }

        public void ShowGain(int gain, int chain, Color color)
        {
            toast.text = chain > 0 ? $"PERFECT  ×{chain}    +{gain}" : $"+{gain}";
            toast.color = Color.Lerp(color, Color.white, .3f);
            toastTime = .93f;
            scorePop = 1f;
        }

        public void Tick(float dt)
        {
            ApplySafeArea();
            if (!safeArea.gameObject.activeSelf) return;
            if (awardTime < .6f && medals.gameObject.activeInHierarchy)
            {
                awardTime += dt;
                AnimateStars();
            }
            if (overlay.gameObject.activeSelf && overlay.alpha < 1f)
            {
                overlay.alpha = Mathf.MoveTowards(overlay.alpha, 1f, dt * 7f);
                overlay.transform.localScale = Vector3.one * Mathf.Lerp(.96f, 1f, overlay.alpha);
            }

            scoreTween = Mathf.MoveTowards(scoreTween, targetScore, dt * Mathf.Max(55f, (targetScore - scoreTween) * 7f));
            int display = Mathf.RoundToInt(scoreTween);
            if (display != shownScore)
            {
                shownScore = display;
                score.text = shownScore.ToString();
            }

            if (scorePop > 0f)
            {
                scorePop = Mathf.MoveTowards(scorePop, 0f, dt * 2.9f);
                score.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(scorePop * Mathf.PI) * .15f);
            }

            if (toastTime > 0f)
            {
                toastTime = Mathf.Max(0f, toastTime - dt);
                toastGroup.alpha = Mathf.Clamp01(Mathf.Min((.94f - toastTime) * 14f, toastTime * 3f));
                toast.rectTransform.anchoredPosition = new Vector2(0f, (1f - toastTime) * 41f);
            }
        }

        private void PositionMedals() =>
            medals.anchoredPosition = new Vector2(0f,safeArea.rect.height * .57f - 211f);

        private void ApplySafeArea()
        {
            Rect area = Screen.safeArea;
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0 || (lastWidth == width && lastHeight == height && lastSafeArea == area))
                return;

            lastWidth = width;
            lastHeight = height;
            lastSafeArea = area;
            Home.Layout();
            safeArea.anchorMin = new Vector2(area.xMin / width, area.yMin / height);
            safeArea.anchorMax = new Vector2(area.xMax / width, area.yMax / height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            PositionMedals();
        }
    }
}
