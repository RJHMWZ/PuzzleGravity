using UnityEngine;

namespace PrismFoundry
{
    public sealed class FoundryGame : MonoBehaviour
    {
        private enum Phase { Uninitialized, Intro, Rising, Blocked, Passing, Miss, Results, Celebrating, Cleared, Choosing }
        private const string MuteKey = "PrismFoundry.Muted";

        [SerializeField] private FoundryTuning tuning;
        [SerializeField] private FoundryStage stage;
        [SerializeField] private FoundryHud hud;

        private FoundryBoard board;
        private FoundryCut cut;
        private Phase phase;
        private bool paused;
        private bool muted;
        private int score;
        private int level, goal, perfects;
        private int page;
        private Phase beforeMap;
        private bool freezeUsed, alignUsed, shieldUsed, shieldArmed, assisted;
        private float frozen, snapTime, snapFrom, snapDelta;
        private int rating;
        private const float SnapDuration = .18f;
        private int passed;
        private int chain;
        private float angle;
        private float keyboardSpeed;
        private float dropDuration;
        private float elapsed;
        private bool aligned;
        private int finger = -1;
        private float lastX;

        private bool CanRotate => !cut.Busy && !paused && (phase == Phase.Rising || phase == Phase.Blocked);

        private void Awake()
        {
            string error = tuning ? tuning.ValidationError() : "Missing Game Tuning.";
            if (error == null && (!stage || !hud)) error = "Assign Drift Chamber and Portrait UI.";
            if (error == null && !hud.TryPrepare()) error = "Check Portrait UI, including Header/Stage and Stage Track/Progress.";
            if (error == null) error = stage.Prepare(tuning);
            if (error != null)
            {
                enabled = false;
                Debug.LogError($"Puzzle Drift cannot start. {error} Reopen the scene via Prism Foundry/Open Game Scene.", this);
                return;
            }
            Application.targetFrameRate = 60;
            board = new FoundryBoard(tuning);
            cut = hud.CreateMenu(this);
            muted = PlayerPrefs.GetInt(MuteKey, 0) != 0;
            stage.SetMuted(muted);
            hud.SetSound(muted);
            ShowHome();
        }

        private void ShowHome()
        {
            paused = false;
            level = FoundryJourney.Unlocked;
            phase = Phase.Intro;
            stage.Preview(-1);
            hud.ShowIntro(level);
        }

        public void ReturnHome()
        {
            if (cut.Busy || phase == Phase.Choosing || (!paused && phase != Phase.Results && phase != Phase.Cleared)) return;
            ShowHome();
        }

        private void EnterLevel(int number)
        {
            finger = -1;
            cut.Play(hud.Home.GlassEnabled, () =>
            {
                level = number;
                ResetRun();
                hud.ShowRun();
            }, () => stage.Play(tuning.powerSound, .58f, 1.65f),
               () => stage.Play(tuning.splinter, .87f));
        }

        private void ResetRun()
        {
            paused = false;
            finger = -1;
            score = passed = chain = perfects = 0;
            freezeUsed = alignUsed = shieldUsed = shieldArmed = assisted = false;
            snapTime = frozen = 0f;
            board.StartLevel(level);
            goal = tuning.Goal(level);
            stage.SetLevel(level, goal);
            stage.ResetRun(board);
            hud.ResetScore(FoundryJourney.Best(level));
            hud.SetLevel(level, goal);
            angle = 0f;
            keyboardSpeed = 0f;
            stage.RotatePiece(angle);
            BeginGate();
        }

        private void BeginGate(float timeInMotion = 0f)
        {
            phase = Phase.Rising;
            elapsed = timeInMotion;
            dropDuration = tuning.Duration(level, passed);
            stage.Rise(elapsed / dropDuration);
            assisted = false;
            stage.SetCharge(chain, shieldArmed, false);
            RefreshTools();
            UpdateAlignment(true);
        }

        public void PrimaryAction()
        {
            if (cut.Busy || phase == Phase.Choosing || hud.Home.SettingsOpen) return;
            if (paused)
            {
                paused = false;
                hud.ShowRun();
            }
            else if (phase == Phase.Intro || phase == Phase.Results) EnterLevel(level);
            else if (phase == Phase.Cleared)
            {
                if (level == FoundryJourney.Last) { OpenLevels(); return; }
                EnterLevel(level + 1);
            }
        }

        public void OpenLevels()
        {
            if (cut.Busy || hud.Home.SettingsOpen || phase == Phase.Choosing) return;
            if (!paused && phase != Phase.Intro && phase != Phase.Cleared && phase != Phase.Results) return;
            beforeMap = phase;
            phase = Phase.Choosing;
            page = FoundryJourney.World(level);
            ShowPage();
        }

        public void ChangePage(int direction)
        {
            if (cut.Busy || phase != Phase.Choosing) return;
            page = Mathf.Clamp(page + direction, 0, FoundryJourney.WorldCount - 1);
            ShowPage();
        }

        private void ShowPage()
        {
            stage.Preview(page);
            hud.ShowMap(page);
        }

        public void SelectLevel(int slot)
        {
            int selected = page * FoundryJourney.PerWorld + slot + 1;
            if (cut.Busy || phase != Phase.Choosing || slot < 0 || slot >= FoundryJourney.PerWorld ||
                selected > FoundryJourney.Unlocked) return;
            EnterLevel(selected);
        }

        public void CloseLevels()
        {
            if (cut.Busy || phase != Phase.Choosing) return;
            if (beforeMap == Phase.Intro) { ShowHome(); return; }
            stage.ClosePreview(paused || beforeMap == Phase.Results);
            if (paused) stage.SetCharge(chain, shieldArmed, frozen > 0f);
            phase = beforeMap;
            hud.CloseMap();
        }

        private void RefreshTools() => hud.SetTools(freezeUsed, alignUsed, shieldUsed, frozen, shieldArmed);

        public void Freeze()
        {
            if (!CanRotate || freezeUsed || assisted) return;
            freezeUsed = true;
            frozen = tuning.freezeSeconds;
            stage.SetCharge(chain, shieldArmed, true);
            stage.Power(0);
            RefreshTools();
        }

        public void AutoAlign()
        {
            if (!CanRotate || alignUsed || assisted || aligned) return;
            alignUsed = true;
            Assist(1);
        }

        public void Shield()
        {
            if (!CanRotate || shieldUsed) return;
            shieldUsed = shieldArmed = true;
            stage.Power(2);
            stage.SetCharge(chain, true, frozen > 0f);
            RefreshTools();
        }

        private void Assist(int tool)
        {
            assisted = true;
            frozen = 0f;
            snapTime = SnapDuration;
            snapFrom = angle;
            snapDelta = stage.Current.shape.AngleError(angle, stage.Current.gateAngle);
            stage.SetCharge(chain, shieldArmed, false);
            stage.Power(tool);
            RefreshTools();
            hud.ShowHint(tool == 1 ? "AUTO ALIGN" : "SHIELD SAVE", true);
        }

        public void TogglePause()
        {
            if (cut.Busy || phase == Phase.Choosing) return;
            if (paused) { PrimaryAction(); return; }
            if (!CanRotate && phase != Phase.Passing) return;
            paused = true;
            finger = -1;
            keyboardSpeed = 0f;
            hud.ShowPause();
        }

        public void ToggleSound()
        {
            if (phase == Phase.Uninitialized || cut.Busy) return;
            muted = !muted;
            stage.SetMuted(muted);
            hud.SetSound(muted);
            PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void Rotate(float degrees)
        {
            if (!CanRotate || assisted || degrees == 0f) return;
            angle = Mathf.Repeat(angle + degrees, 360f);
            stage.RotatePiece(angle);
            UpdateAlignment(false);
        }

        private void UpdateAlignment(bool newGate)
        {
            var drop = stage.Current;
            bool fits = Mathf.Abs(drop.shape.AngleError(angle, drop.gateAngle)) <= tuning.fitTolerance;
            if (!newGate && fits == aligned) return;
            aligned = fits;
            stage.ShowFit(fits);
            if (fits && !newGate) stage.Play(tuning.turnSound, .5f);
            hud.ShowHint(fits ? "ALIGNED" : passed == 0 ? "DRAG LEFT OR RIGHT TO ROTATE" : string.Empty, fits);
        }

        private void OnApplicationPause(bool suspend)
        {
            if (!suspend || board == null) return;
            if (!paused) TogglePause();
            PlayerPrefs.Save();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .06f);
            if (cut.Busy) return;
            ReadControls(dt);
            hud.Tick(dt);
            if (!cut.Busy && phase != Phase.Intro) Step(dt);
        }

        private void Step(float dt)
        {
            if (paused && phase != Phase.Choosing) return;
            stage.Tick(dt);
            if (phase == Phase.Intro || phase == Phase.Results || phase == Phase.Choosing || phase == Phase.Cleared) return;
            if (snapTime > 0f)
            {
                snapTime = Mathf.Max(0f, snapTime - dt);
                angle = Mathf.Repeat(snapFrom + snapDelta * Mathf.SmoothStep(0f, 1f, 1f - snapTime / SnapDuration), 360f);
                stage.RotatePiece(angle);
                if (snapTime <= 0f) UpdateAlignment(false);
                return;
            }
            if (frozen > 0f)
            {
                int previousSecond = Mathf.CeilToInt(frozen);
                frozen = Mathf.Max(0f, frozen - dt);
                if (Mathf.CeilToInt(frozen) != previousSecond) RefreshTools();
                if (frozen <= 0f) stage.SetCharge(chain, shieldArmed, false);
                if (phase != Phase.Blocked || !aligned) return;
            }
            elapsed += dt;
            switch (phase)
            {
                case Phase.Rising:
                    stage.Rise(Mathf.Clamp01(elapsed / dropDuration));
                    if (elapsed < dropDuration) return;
                    if (aligned)
                        BeginPass(!assisted);
                    else
                    {
                        phase = Phase.Blocked;
                        elapsed = 0f;
                        stage.Blocked();
                        hud.ShowHint("ROTATE TO FIT", false);
                    }
                    break;
                case Phase.Blocked:
                    hud.SetDeadline(1f - elapsed / tuning.correctionSeconds);
                    if (aligned)
                        BeginPass(false);
                    else if (elapsed >= tuning.correctionSeconds)
                    {
                        if (shieldArmed)
                        {
                            shieldArmed = false;
                            Assist(2);
                            return;
                        }
                        hud.SetDeadline(0f);
                        phase = Phase.Miss;
                        finger = -1;
                        elapsed = 0f;
                        hud.ShowHint(string.Empty, false);
                        stage.Impact(false, 0);
                    }
                    break;
                case Phase.Passing:
                    float insertion = Mathf.Clamp01(elapsed / tuning.clearTime);
                    float nextTime = Mathf.Min(elapsed, dropDuration * .5f);
                    stage.Insert(insertion, angle, nextTime / dropDuration);
                    if (elapsed >= tuning.clearTime + tuning.impactHold)
                    {
                        stage.Impact(true, chain);
                        if (passed == goal)
                        {
                            rating = FoundryJourney.Complete(level, score, perfects, goal);
                            hud.SetBest(FoundryJourney.Best(level));
                            hud.HideControls();
                            stage.Celebrate();
                            phase = Phase.Celebrating;
                            finger = -1;
                            elapsed = 0f;
                            return;
                        }
                        stage.Advance(board, passed);
                        BeginGate(nextTime);
                    }
                    break;
                case Phase.Celebrating:
                    if (elapsed >= .82f)
                    {
                        phase = Phase.Cleared;
                        hud.ShowClear(level, rating, perfects, goal);
                    }
                    break;
                case Phase.Miss:
                    float t = Mathf.Clamp01(elapsed / tuning.failTime);
                    if (t >= 1f)
                    {
                        phase = Phase.Results;
                        hud.ShowResults(level, passed, goal);
                        PlayerPrefs.Save();
                    }
                    break;
            }
        }

        private void BeginPass(bool perfect)
        {
            phase = Phase.Passing;
            if (perfect) perfects++;
            frozen = 0f;
            hud.SetDeadline(0f);
            elapsed = 0f;
            hud.ShowHint(string.Empty, false);
            passed++;
            dropDuration = tuning.Duration(level, passed);
            chain = perfect ? Mathf.Min(chain + 1, tuning.maxChain) : 0;
            int gain = tuning.gatePoints + chain * tuning.perfectBonus;
            score += gain;
            hud.ShowProgress(passed, goal);
            hud.SetScore(score);
            hud.ShowGain(gain, chain, stage.Current.color);
        }

        private void ReadControls(float dt)
        {
            if (phase == Phase.Intro)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) hud.Home.ShowSettings(!hud.Home.SettingsOpen);
                else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) PrimaryAction();
                return;
            }
            if (phase == Phase.Choosing)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) CloseLevels();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Alpha1)) Freeze();
            if (Input.GetKeyDown(KeyCode.Alpha2)) AutoAlign();
            if (Input.GetKeyDown(KeyCode.Alpha3)) Shield();
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) PrimaryAction();
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) TogglePause();
            if (!CanRotate && (paused || phase != Phase.Passing)) return;
            int axis = (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D) ? 1 : 0)
                     - (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A) ? 1 : 0);
            int touchCount = Input.touchCount;
            if (touchCount > 0)
            {
                for (int i = 0; i < touchCount; i++)
                {
                    Touch touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began) BeginGesture(touch.fingerId, touch.position);
                    else if (touch.fingerId == finger)
                    {
                        if (touch.phase == TouchPhase.Canceled) finger = -1;
                        else MoveGesture(touch.position, touch.phase == TouchPhase.Ended);
                    }
                }
            }
            else
            {
                if (finger >= 0) finger = -1;
                if (Input.GetMouseButtonDown(0)) BeginGesture(-2, Input.mousePosition);
                if (finger == -2) MoveGesture(Input.mousePosition, !Input.GetMouseButton(0));
            }
            KeyboardTurn(finger == -1 ? axis : 0, dt);
        }

        private void KeyboardTurn(int axis, float dt)
        {
            if (axis == 0 || !CanRotate) { keyboardSpeed = 0f; return; }
            if (keyboardSpeed * axis <= 0f) keyboardSpeed = axis * tuning.keyboardStartSpeed;
            Rotate(keyboardSpeed * dt);
            keyboardSpeed = Mathf.Lerp(keyboardSpeed, axis * tuning.keyboardMaxSpeed,
                1f - Mathf.Exp(-tuning.keyboardAcceleration * dt));
        }

        private void BeginGesture(int id, Vector2 point)
        {
            if (finger != -1 || hud.OverButton(point)) return;
            if (!CanRotate && phase != Phase.Passing) return;
            finger = id;
            lastX = point.x;
        }

        private void MoveGesture(Vector2 point, bool ended)
        {
            float width = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
            Rotate((point.x - lastX) * tuning.dragDegreesPerWidth / width);
            lastX = point.x;
            if (ended) finger = -1;
        }
    }
}
