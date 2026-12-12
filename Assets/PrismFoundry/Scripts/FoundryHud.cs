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
        [SerializeField] private GameObject controls;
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
        private int shownLevel;

        public bool TryPrepare()
        {
            if (!safeArea) safeArea = transform.Find("Safe Area") as RectTransform;
            if (!safeArea) return false;
            if (!level) level = safeArea.Find("Header/Stage")?.GetComponent<Text>();
            if (!progress) progress = safeArea.Find("Header/Stage Track/Progress") as RectTransform;
            return level && progress && score && best && guidance && overlayTitle && overlayBody &&
                actionLabel && soundLabel && controls && pauseButton && overlay && toastGroup && toast;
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
        public void ShowProgress(int passed, int gatesPerLevel, bool completing = false)
        {
            // Keep the final segment lit through the pass animation.
            int stageIndex = (completing ? passed - 1 : passed) / gatesPerLevel;
            if (shownLevel != stageIndex + 1)
            {
                shownLevel = stageIndex + 1;
                level.text = "STAGE  " + shownLevel.ToString("D2");
            }
            float fraction = (passed - stageIndex * gatesPerLevel) / (float)gatesPerLevel;
            progress.anchorMax = new Vector2(fraction, 1f);
        }
        public void SetSound(bool muted) => soundLabel.text = muted ? "OFF" : "ON";

        public void ShowHint(string hint, bool aligned)
        {
            guidance.text = hint;
            guidance.color = aligned ? new Color32(98, 255, 220, 255) : new Color32(242, 230, 255, 255);
        }

        public void ShowIntro() => ShowOverlay("Prism Drift", "Rotate the disc to fit the falling shape.", "PLAY");
        public void ShowPause() => ShowOverlay("Paused", "Resume when you’re ready.", "RESUME");

        public void ShowResults(int finalScore, int record, bool newRecord) =>
            ShowOverlay(newRecord ? "New best!" : "Missed the fit", $"Score  {finalScore}     Best  {record}", "PLAY AGAIN");

        public void ShowRun()
        {
            overlay.gameObject.SetActive(false);
            controls.SetActive(true);
            guidance.gameObject.SetActive(true);
            pauseButton.SetActive(true);
        }

        private void ShowOverlay(string title, string body, string action)
        {
            controls.SetActive(false);
            guidance.gameObject.SetActive(false);
            pauseButton.SetActive(false);
            overlayTitle.text = title;
            overlayBody.text = body;
            actionLabel.text = action;
            overlay.alpha = 0f;
            overlay.transform.localScale = Vector3.one * .96f;
            overlay.gameObject.SetActive(true);
        }

        public void ShowGain(int gain, int chain, Color color)
        {
            toast.text = chain > 0 ? $"CLEAN  ×{chain}    +{gain}" : $"+{gain}";
            toast.color = Color.Lerp(color, Color.white, .3f);
            toastTime = .93f;
            scorePop = 1f;
        }

        public void Tick(float dt)
        {
            ApplySafeArea();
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
            safeArea.anchorMin = new Vector2(area.xMin / width, area.yMin / height);
            safeArea.anchorMax = new Vector2(area.xMax / width, area.yMax / height);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
        }
    }
}
