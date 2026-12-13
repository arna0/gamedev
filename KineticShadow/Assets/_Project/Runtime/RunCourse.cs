using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    // Positions are shared by the city, HUD and Play Mode route tests.
    public static class Course
    {
        public const float Finish = 640f;
        public static readonly float[] Pads = {55, 285, 358, 558};
        public static readonly float[] Gaps = {14, 12, 16, 15};
        public static readonly float[] Saves = {40,49,73,106,145,196,246,278,311,351,386,433,487,520,551,586,616};
        public static readonly float[] Gates = {163, 210, 259, 324, 400, 477, 529, 604};
        public static readonly float[] Panes = {184, 242, 342, 465, 515, 593, 629};
        public static readonly float[] Edges = {222, 420, 500, 612};
        public static readonly float[] Rails = {174, 232, 312, 411, 446, 489, 581, 622};
        public static readonly float[] Sectors = {0,145,250,385,490};
        public static readonly string[] Titles = {"ROOFTOPS", "IRONWORKS", "POWER STATION", "TRANSIT", "EXTRACTION"};

        public static int Area(float x)
        {
            for (int i = Sectors.Length - 1; i > 0; --i)
                if (x >= Sectors[i]) return i;
            return 0;
        }

        public static string Hint(float x)
        {
            foreach (float gate in Gates)
                if (x >= gate-10 && x < gate+1) return "Hold S to slip under the gate.";
            foreach (float edge in Edges)
                if (x >= edge-10 && x < edge+5) return "Hold Space at the lip. Use C in the air if short.";
            foreach (float pane in Panes)
                if (x >= pane-9 && x < pane) return "Build 5 kJ or dash with C to break the glass.";
            foreach (float rail in Rails)
                if (x >= rail-10 && x < rail+3) return "Jump onto the rail for speed or run underneath.";
            foreach (float pad in Pads)
                if (x >= pad-10 && x < pad) return "Tune the launch. Aim for the bright landing strip.";
            return x < 250 ? "Slide into a jump for a longer leap."
                : x < 385 ? "Land on the bright strip to earn a speed boost."
                : x < 490 ? "Take the high rail to pass the patrol."
                : x < 630 ? "Use your implant to escape the patrol."
                : "Carry the spine through the beacon.";
        }
    }

    public sealed partial class EscapeGame
    {
        public bool Practice { get; private set; }
        public bool Guidance = true, ReducedFX, ShowTelemetry;
        public bool Ending { get; private set; }
        public float PeakSpeed, PeakEnergy, BestTime;
        public int BestFlow, Hits, Precision, Assisted, Landings;
        public bool PersonalBest { get; private set; }
        public int Area => Course.Area(Distance);
        public string Rank
        {
            get
            {
                if (Practice) return "Practice";
                if (Story)
                {
                    int grade = 85 + Mathf.Min(10,BestFlow) + (HighLine || Precision+Banks>0 ? 5 : 0)
                        - 6*Retries - 3*Hits - 4*Assisted;
                    return grade>=94 ? "S" : grade>=84 ? "A" : grade>=70 ? "B" : "C";
                }
                int score = 60 + 6 * Precision + Mathf.Min(10,BestFlow) + (RunSeconds<65 ? 6 : 0)
                    - 5 * Retries - 2 * Hits - 3 * Assisted;
                return score >= 92 ? "S" : score >= 80 ? "A" : score >= 66 ? "B" : score >= 48 ? "C" : "D";
            }
        }
        string RecordKey => Story ? $"KS.story.{Level}.{sector}.best" : "KS.640.best." + sector;
        public bool Reserve { get; private set; }
        public int Banks { get; private set; }
        public void BankDash()
        {
            Banks++;
            Reserve=true;
            audioFx.PlayTune();
            Cue("Reserve charged    /    Dash again during cooldown");
        }
        public bool SpendReserve()
        {
            if(!Reserve) return false;
            Reserve=false;
            Cue("Reserve dash");
            return true;
        }
        public KineticCurvePlatform[] fields = new KineticCurvePlatform[Course.Pads.Length];
        public KineticCurvePlatform NextField { get; private set; }
        KineticCurvePlatform airborneField;
        int fieldIndex;
        float launchAt, cueUntil;
        string cue;
        public string RecentCue => Time.time < cueUntil ? cue : null;
        public float EndProgress { get; private set; }
        public float FinishDrop { get; private set; }
        bool promptedSlide, promptedJump, promptedDash;
        public void StartRun(bool practice)
        {
            Level = -1;
            Training = false;
            Practice = practice;
            ResetStage(true);
        }

        void ClearStats()
        {
            Banks = 0;
            Reserve = false;
            PeakSpeed = PeakEnergy = EndProgress = 0;
            BestFlow = Hits = Precision = Assisted = Landings = 0;
            BestTime = PlayerPrefs.GetFloat(RecordKey);
            PersonalBest = promptedSlide = promptedJump = promptedDash = false;
        }

        void SetField(int index)
        {
            fieldIndex = index;
            NextField = index < fields.Length ? fields[index] : null;
            Linked = NextField == null;
        }

        void RestoreCourse()
        {
            ResetMissionState();
            Ending = false;
            airborneField = null;
            cueUntil = 0;
            int idx = 0;
            while (idx < fields.Length && fields[idx].startPos.x < Checkpoint)
            {
                fields[idx].Skip();
                idx++;
            }
            SetField(idx);
        }

        public void Cue(string text, float seconds = 1.6f)
        {
            cue = text;
            cueUntil = Time.time + seconds;
        }

        void TickCourse()
        {
            float x = Distance;
            RunSeconds += Time.deltaTime;
            PeakSpeed = Mathf.Max(PeakSpeed, runner.SpeedMs);
            PeakEnergy = Mathf.Max(PeakEnergy, runner.KineticEnergyKJ);
            BestFlow = Mathf.Max(BestFlow, runner.Chain);
            if (Guidance && !clock.Slow && !Teaching)
            {
                if (x >= 8 && x < 13 && !promptedSlide) { promptedSlide = true; clock.Teach(); }
                if (x >= FirstEdge-5 && x < FirstEdge && !promptedJump) { promptedJump = true; clock.Teach(); }
                if (x >= FirstEdge+7 && x < GlassX && !promptedDash) { promptedDash = true; clock.Teach(); }
            }

            if (airborneField && !runner.InFlight && runner.Grounded)
            {
                var landed = airborneField;
                airborneField = null;
                float travel = x - launchAt;
                if (x >= landed.Landing)
                {
                    Landings++;
                    bool precise = !landed.Assisted && Mathf.Abs(x - landed.Target) <= 1.25f;
                    if (precise)
                    {
                        Precision++;
                        runner.AwardFlowTrick("PRECISION", 1.4f);
                        runner.Impulse(Vector2.right * 6f);
                        audioFx.PlayTune();
                    }
                    bool banked = !landed.Assisted && Mathf.Abs(x-landed.ReserveTarget)<=1.25f;
                    if (banked) BankDash();
                    string reward = precise ? "PRECISION +6 m/s" : banked ? "DASH STORED" : "LANDING";
                    Cue($"{reward}    /    {landed.Range:0.0} m predicted    /    {travel:0.0} m actual", 2.2f);
                }
            }

            float old = Checkpoint;
            foreach (float save in Course.Saves)
                if (x >= save && save > Checkpoint && (runner.Grounded || save == 49)) Checkpoint = save;
            if (Checkpoint > old)
            {
                runner.RestorePoint();
                audioFx.PlayTune();
            }
            if (!Practice && Level!=0 && !Pursuit && x >= Mathf.Max(GlassX+1, Story ? Mathf.Max(LevelStart+6,Checkpoint+2) : Checkpoint + (Retries>0 ? 2f : 0f)))
                director.SpawnSquad();

            if (NextField && x >= NextField.startPos.x - 5f)
            {
                if (!Linked)
                {
                    SelectCurvePlatform(NextField);
                    return;
                }
                if (x >= NextField.startPos.x)
                {
                    launchAt = x;
                    airborneField = NextField;
                    if (NextField.Assisted) Assisted++;
                    NextField.Release(runner);
                    SetField(fieldIndex + 1);
                }
            }
        }

        public void Assist()
        {
            if (!Editing || !selectedPlatform.IsLauncher) return;
            selectedPlatform.TuneForDistrict();
            ui.SyncCurveEditor(selectedPlatform);
            audioFx.PlayTune();
        }

        IEnumerator Extract()
        {
            Ending = true;
            reflex.Cancel();
            CompleteMission();
            clock.Freeze(true);
            runner.ReadKeyboard = false;
            if (!Practice && !Application.isBatchMode && (BestTime == 0 || RunSeconds < BestTime))
            {
                PersonalBest = true;
                BestTime = RunSeconds;
                PlayerPrefs.SetFloat(RecordKey, BestTime);
                PlayerPrefs.Save();
            }
            audioFx.PlayResult(true);
            // Let the visual rig land even if the crossing happened mid-roll
            // or mid-jump. Never move the rigidbody after recording the finish.
            var floor=Physics2D.Raycast(runner.Body.position,Vector2.down,15f,1<<Layers.Ground);
            FinishDrop=floor ? Mathf.Max(0,floor.distance-.9f) : 0;
            var origin = view.transform.position;
            var goal = runner.transform.position + new Vector3(0.7f, 0.35f-FinishDrop, -10);
            fx.Shockwave(runner.Body.position, Art.NeonLavender, 7f);
            fx.Sparks(runner.Body.position, Art.SafeGreen, 28);
            while (EndProgress < 1)
            {
                EndProgress = Mathf.Min(1, EndProgress + RealStep / 1.35f);
                float u = Mathf.SmoothStep(0, 1, EndProgress);
                view.orthographicSize = Mathf.Lerp(5.6f, 2.7f, u);
                view.transform.position = Vector3.Lerp(origin,goal,u);
                yield return null;
            }
            if (Level==4)
            {
                foreach(var particles in runner.GetComponentsInChildren<ParticleSystem>())
                    particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                foreach(var trail in runner.GetComponentsInChildren<TrailRenderer>()) trail.Clear();
                yield return Cinematic(true);
            }
            Ending = Playing = false;
            ui.result = Story ? (Level==4 ? "GRID ONLINE" : "RELAY ONLINE") : "EXTRACTED";
            ui.Show(UIManager.Page.Result);
        }
    }
}
