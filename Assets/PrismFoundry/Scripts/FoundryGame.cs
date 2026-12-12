using UnityEngine;

namespace PrismFoundry
{
    public sealed class FoundryGame : MonoBehaviour
    {
        private enum Phase { Uninitialized, Intro, Falling, Passing, Miss, Results }
        private const string BestKey = "PrismFoundry.Gates.Best";
        private const string MuteKey = "PrismFoundry.Muted";

        [SerializeField] private FoundryTuning tuning;
        [SerializeField] private FoundryStage stage;
        [SerializeField] private FoundryHud hud;

        private FoundryBoard board;
        private Phase phase;
        private bool paused;
        private bool muted;
        private int score;
        private int best;
        private int startingBest;
        private int passed;
        private int chain;
        private int turns;
        private int offset;
        private float angle;
        private float initialAngle;
        private float turnTime;
        private float turnDuration;
        private float dropDuration;
        private float startHeight;
        private float elapsed;
        private int finger = -1;
        private Vector2 origin;

        private void Awake()
        {
            string error = tuning ? tuning.ValidationError() : "Missing Game Tuning.";
            if (error == null && (!stage || !hud)) error = "Assign Drift Chamber and Portrait UI.";
            if (error == null && !hud.TryPrepare()) error = "Check Portrait UI, including Header/Stage and Stage Track/Progress.";
            if (error == null) error = stage.Prepare(tuning);
            if (error != null)
            {
                enabled = false;
                Debug.LogError($"Prism Drift cannot start. {error} Reopen the scene via Prism Foundry/Open Game Scene.", this);
                return;
            }
            Application.targetFrameRate = 60;
            board = new FoundryBoard(tuning);
            best = PlayerPrefs.GetInt(BestKey, 0);
            muted = PlayerPrefs.GetInt(MuteKey, 0) != 0;
            stage.SetMuted(muted);
            hud.SetSound(muted);
            ResetRun();
            phase = Phase.Intro;
            UpdatePreview();
            hud.ShowIntro();
        }

        private void ResetRun()
        {
            paused = false;
            finger = -1;
            score = passed = chain = 0;
            startingBest = best;
            stage.ResetRun(board);
            hud.ResetScore(best);
            BeginDrop();
        }

        private void BeginDrop()
        {
            phase = Phase.Falling;
            elapsed = turnTime = turnDuration = 0f;
            offset = stage.Current.offset;
            angle = offset * 90f;
            turns = 0;
            startHeight = FoundryStage.StartHeight;
            dropDuration = tuning.Duration(passed);
            if (passed % tuning.gatesPerLevel == 0)
                hud.ShowProgress(passed, tuning.gatesPerLevel);
            UpdateHint();
        }

        private void UpdatePreview()
        {
            // Start the first fall from the visible preview pose, even mid-bob.
            startHeight = FoundryStage.StartHeight - .32f + .075f * Mathf.Sin(elapsed * 2f);
            stage.PlaceKey(startHeight, 1f);
        }

        public void PrimaryAction()
        {
            if (paused)
                paused = false;
            else if (phase == Phase.Intro)
            {
                elapsed = 0f;
                phase = Phase.Falling;
            }
            else if (phase == Phase.Results)
                ResetRun();
            else
                return;
            hud.ShowRun();
        }

        public void TogglePause()
        {
            if (phase != Phase.Falling && phase != Phase.Passing) return;
            if (paused)
            {
                PrimaryAction();
                return;
            }
            paused = true;
            finger = -1;
            hud.ShowPause();
        }

        public void ToggleSound()
        {
            if (phase == Phase.Uninitialized) return;
            muted = !muted;
            stage.SetMuted(muted);
            hud.SetSound(muted);
            PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        public void TurnLeft() => Turn(-1);
        public void TurnRight() => Turn(1);

        private void Turn(int direction)
        {
            if (paused || phase != Phase.Falling || elapsed >= dropDuration) return;
            float target = (offset + direction) * 90f;
            if (Mathf.Abs(target - angle) > 181f) return;
            offset += direction;
            turns++;
            initialAngle = angle;
            turnTime = 0f;
            turnDuration = Mathf.Max(tuning.minimumTurnTime, Mathf.Abs(target - angle) / tuning.turnDegreesPerSecond);
            stage.Play(tuning.turnSound, .75f, direction > 0 ? 1.07f : .98f);
            stage.ShowFit(false);
            hud.ShowHint(string.Empty, false);
        }

        private void UpdateHint()
        {
            bool fits = stage.Current.shape.Fits(offset);
            stage.ShowFit(fits);
            if (fits)
                hud.ShowHint("ALIGNED", true);
            else if (passed == 0)
                hud.ShowHint(stage.Current.shape.Fits(offset - 1) ? "TURN LEFT TO FIT" :
                    stage.Current.shape.Fits(offset + 1) ? "TURN RIGHT TO FIT" : "ROTATE THE OPENING", false);
            else
                hud.ShowHint(string.Empty, false);
        }

        private void OnApplicationPause(bool suspend)
        {
            if (!suspend || board == null) return;
            if (!paused) TogglePause();
            PlayerPrefs.Save();
        }

        private void Update()
        {
            ReadControls();
            float dt = Mathf.Min(Time.unscaledDeltaTime, .06f);
            hud.Tick(dt);
            if (!paused) Step(dt);
        }

        private void Step(float dt)
        {
            elapsed += dt;
            stage.Tick(dt);
            switch (phase)
            {
                case Phase.Intro:
                    UpdatePreview();
                    break;
                case Phase.Falling:
                    Fall(dt);
                    break;
                case Phase.Passing:
                    float progress = Mathf.Clamp01(elapsed / tuning.clearTime);
                    stage.Pass(progress);
                    if (progress >= 1f)
                    {
                        stage.Advance(board, passed);
                        BeginDrop();
                    }
                    break;
                case Phase.Miss:
                    float t = Mathf.Clamp01(elapsed / tuning.failTime);
                    stage.Fail(t);
                    if (t >= 1f)
                    {
                        phase = Phase.Results;
                        hud.ShowResults(score, best, best > startingBest);
                        PlayerPrefs.Save();
                    }
                    break;
            }
        }

        private void Fall(float dt)
        {
            if (turnTime < turnDuration)
            {
                turnTime = Mathf.Min(turnTime + dt, turnDuration);
                float f = turnTime / turnDuration;
                float ease = 1f + (f - 1f) * (f - 1f) * (1.8f * (f - 1f) + .8f);
                angle = Mathf.LerpUnclamped(initialAngle, offset * 90f, ease);
                stage.Rotate(angle);
                if (turnTime >= turnDuration) UpdateHint();
            }

            float t = Mathf.Clamp01(elapsed / dropDuration);
            float y = Mathf.Lerp(startHeight, .28f, t * (.74f + .26f * t));
            stage.PlaceKey(y, passed == 0 ? 1f : Mathf.SmoothStep(.74f, 1f, elapsed * 8f));
            // Honor the last input before contact, then judge the pose the player actually sees.
            if (t < 1f || turnTime < turnDuration) return;

            elapsed = 0f;
            hud.ShowHint(string.Empty, false);
            bool success = stage.Current.shape.Fits(offset);
            if (!success)
            {
                phase = Phase.Miss;
                stage.Impact(false, 0);
                return;
            }
            phase = Phase.Passing;
            passed++;
            bool perfect = turns == stage.Current.shape.MinimumTurns(stage.Current.offset);
            chain = perfect ? Mathf.Min(chain + 1, tuning.maxChain) : 0;
            int gain = tuning.gatePoints + chain * tuning.perfectBonus;
            score += gain;
            if (score > best)
            {
                best = score;
                hud.SetBest(best);
                PlayerPrefs.SetInt(BestKey, best);
            }
            hud.ShowProgress(passed, tuning.gatesPerLevel, completing: true);
            hud.SetScore(score);
            hud.ShowGain(gain, chain, stage.Current.color);
            stage.Impact(true, chain);
        }

        private void ReadControls()
        {
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) PrimaryAction();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
            if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) TurnLeft();
            if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) TurnRight();
            if (paused || phase != Phase.Falling)
            {
                finger = -1;
                return;
            }

            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began) BeginGesture(touch.fingerId, touch.position);
                    else if (touch.fingerId == finger)
                    {
                        if (touch.phase == TouchPhase.Canceled) finger = -1;
                        else MoveGesture(touch.position, touch.phase == TouchPhase.Ended);
                    }
                }
                return;
            }
            // Recover if the OS consumed the final touch while switching windows.
            if (finger >= 0) finger = -1;
            if (Input.GetMouseButtonDown(0)) BeginGesture(-2, Input.mousePosition);
            if (finger == -2) MoveGesture(Input.mousePosition, !Input.GetMouseButton(0));
        }

        private void BeginGesture(int id, Vector2 point)
        {
            if (finger != -1 || point.y < Screen.height * .21f || point.y > Screen.height * .8f) return;
            finger = id;
            origin = point;
        }

        private void MoveGesture(Vector2 point, bool ended)
        {
            Vector2 delta = point - origin;
            if (Mathf.Abs(delta.x) > Screen.width * .065f && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                Turn(delta.x > 0f ? 1 : -1);
                finger = -1;
            }
            else if (ended)
            {
                if (delta.magnitude < Screen.width * .04f)
                    Turn(point.x < Screen.width * .5f ? -1 : 1);
                finger = -1;
            }
        }
    }
}
