using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    // Positions are shared by the city, HUD and Play Mode route tests.
    public static class Course
    {
        // Only redirect energy already carried into the field. A roll stores
        // its unused fraction of mgh once. Changing the angle changes no term.
        public static float EntryEnergy(float mass,Vector2 incoming) =>
            .5f*mass*incoming.sqrMagnitude;
        public static float LaunchSpeed(float mass,float entryJ,float recoveredJ) =>
            Mathf.Sqrt(2f*(entryJ+recoveredJ)/mass);
        public static Vector2 Redirect(float speed,float degrees)
        {
            float theta=degrees*Mathf.Deg2Rad;
            return speed*new Vector2(Mathf.Cos(theta),Mathf.Sin(theta));
        }

        public const float Finish = 640f;
        public static readonly float[] Pads = {EscapeGame.LaunchX, FurnaceX, 285, 358, 558};
        public const float FurnaceX=218f;
        public static readonly float[] LaterGaps = {12, 16, 15};
        public static readonly float[] Saves = {40,49,73,106,145,196,212,249,278,311,351,386,433,487,520,551,586,616};
        public static readonly float[] Gates = {163, 210, 259, 324, 400, 477, 529, 604};
        public static readonly float[] Panes = {184, 245, 342, 465, 515, 593, 629};
        public static readonly float[] Edges = {420, 500, 612};
        public static readonly float[] Rails = {174, 312, 411, 446, 489, 581, 622};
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
        public bool Guidance = true, ReducedFX, ShowTelemetry=true;
        public bool Ending { get; private set; }
        public float PeakSpeed, PeakEnergy, BestTime;
        public int BestFlow, Hits, Precision, Assisted, Landings;
        public bool PersonalBest { get; private set; }
        public int Area => InRoom ? Level : Course.Area(Distance);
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
        public static string BestKey(int chapter,int gravity,bool relaxed,bool assisted)
        {
            string route=chapter<0 ? "full.2.640" : "story.3."+chapter;
            return $"KS.best.v2.{route}.{gravity}.{(relaxed ? "relaxed" : "classic")}.{(assisted ? "assist" : "manual")}";
        }
        public bool MixedPace { get; private set; }
        public bool UsedAssist { get; private set; }
        public bool Ranked => !Practice && !Training && !MixedPace && !Application.isBatchMode;
        bool startRelaxed;
        int startLevel,startGravity;
        public string RecordKey => BestKey(startLevel,startGravity,startRelaxed,UsedAssist);
        public float LegacyTime { get; private set; }
        public string Category => (MixedPace ? "Mixed pace" : startRelaxed ? "Relaxed" : "Classic")+
            (UsedAssist ? "   /   Assisted" : "   /   Manual");
        public string TimeResult => Practice || Training ? "Practice" : MixedPace ? "Unranked" :
            PersonalBest ? "New best" : BestTime>0 ? $"Best {BestTime:0.00}" : "Clear";
        void ReadBest() => BestTime=Ranked ? PlayerPrefs.GetFloat(RecordKey) : 0;

        public bool Reserve { get; private set; }
        public int Banks { get; private set; }
        public void BankDash()
        {
            if (Reserve) return;
            Banks++;
            Reserve=true;
            runner.rig.ChargeSpine();
            audioFx.PlayStored();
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
        bool LastShortfall;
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
            ActiveSeconds=PausedSeconds=EditorSeconds=CoachingSeconds=FilmSeconds=0;
            LastLanding=null;
            Banks = 0;
            Reserve = false;
            PeakSpeed = PeakEnergy = EndProgress = 0;
            BestFlow = Hits = Precision = Assisted = Landings = 0;
            startRelaxed=Relaxed;
            startLevel=Level;
            startGravity=sector;
            MixedPace=UsedAssist=false;
            ReadBest();
            LegacyTime=Application.isBatchMode ? 0 : PlayerPrefs.GetFloat(Story ? $"KS.story.{Level}.{sector}.best" : "KS.640.best."+sector);
            PersonalBest = promptedSlide = promptedJump = promptedDash = false;
        }

        void SetField(int index)
        {
            fieldIndex = index;
            NextField = index < fields.Length ? fields[index] : null;
        }

        void RestoreCourse()
        {
            ResetMissionState();
            Ending = false;
            LastShortfall=false;
            airborneField = null;
            cueUntil = guideTime = 0;
            notice=default;
            int idx = 0;
            while (idx < fields.Length && fields[idx].startPos.x < Checkpoint)
            {
                fields[idx].Skip();
                idx++;
            }
            SetField(idx);
        }

        public LandingReport? LastLanding { get; private set; }
        float launchHeight;

        public void RecordLanding(float x)
        {
            if (!airborneField || runner.Body.linearVelocity.y>1.8f) return;
            var field=airborneField;
            airborneField=null;
            if (x<field.Landing) return;
            Landings++;
            bool boost=!field.Assisted && Mathf.Abs(x-field.Target)<=1.25f;
            bool store=!field.Assisted && Mathf.Abs(x-field.ReserveTarget)<=1.25f;
            string outcome=field.Assisted ? "Assisted" : "Landed";
            if (boost)
            {
                Precision++;
                runner.AwardFlowTrick("PRECISION",1.4f);
                runner.Impulse(Vector2.right*6);
                audioFx.PlayTune();
                outcome="Boost +6 m/s";
            }
            if (store)
            {
                outcome=Reserve ? "Reserve full" : "Dash stored";
                BankDash();
            }
            var report=new LandingReport(field,launchAt,x,launchHeight,outcome);
            LastLanding=report;
            Notify(GuideKind.Physics,report.Summary);
            Cue(report.Detail,1.6f);
            if (Application.isBatchMode)
                Debug.Log($"TOUCH {report.Field} height={launchHeight:F2} gravity={report.Gravity:F2} {report.Detail}");
        }

        public void Cue(string text, float seconds = 1.6f)
        {
            cue = text;
            cueUntil = Time.time + seconds;
        }

        [Header("Showcase crossings")]
        [SerializeField,Range(14,17)] float hospitalGap=16;
        [SerializeField,Range(17,19)] float furnaceGap=18;
        [SerializeField,Range(11.8f,12.6f)] float furnaceGravity=12.26f;
        public float GapAt(int index) => index==0 ? hospitalGap : index==1 ? furnaceGap : Course.LaterGaps[index-2];
        public float LandingX => LaunchX+hospitalGap;
        public bool InFurnace => !InRoom && Distance>=Course.FurnaceX-6 && Distance<Course.FurnaceX+furnaceGap+7;
        // Preserve the same g through a long flight past the district boundary.
        public void UpdateFieldGravity()
        {
            float gravity=InFurnace || (runner.InFlight && airborneField && airborneField.startPos.x==Course.FurnaceX)
                ? furnaceGravity : city.SectorGravityMs2;
            if(!Mathf.Approximately(-Physics2D.gravity.y,gravity))
                Physics2D.gravity=Vector2.down*gravity;
        }

        void TickCourse()
        {
            UpdateFieldGravity();
            float x = Distance;
            if (!InRoom || RoomStarted) RunSeconds += Time.deltaTime;
            PeakSpeed = Mathf.Max(PeakSpeed, runner.SpeedMs);
            PeakEnergy = Mathf.Max(PeakEnergy, runner.KineticEnergyKJ);
            BestFlow = Mathf.Max(BestFlow, runner.Chain);
            if (!InRoom && Guidance && !Relaxed && !clock.Slow && !Teaching)
            {
                if (x >= 8 && x < 13 && !promptedSlide) { promptedSlide = true; clock.Teach(); }
                if (x >= FirstEdge-5 && x < FirstEdge && !promptedJump) { promptedJump = true; clock.Teach(); }
                if (x >= FirstEdge+7 && x < GlassX && !promptedDash) { promptedDash = true; clock.Teach(); }
            }

            // The first supporting contact is recorded in the physics step.
            if (airborneField && !runner.InFlight && runner.Grounded) RecordLanding(x);
            if (airborneField && runner.Body.position.y<-.5f)
            {
                LastShortfall=true;
                airborneField=null;
                Notify(GuideKind.Physics,"Short landing. Build speed and aim near 45 degrees.");
            }

            if (InRoom) TickRoom();
            else TickExterior(x);

            if (NextField && x>=NextField.startPos.x && !runner.InFlight)
                SelectCurvePlatform(NextField);
        }

        void LaunchField(KineticCurvePlatform field)
        {
            launchAt=Distance;
            launchHeight=runner.Body.position.y;
            airborneField=field;
            if (field.Assisted)
            {
                Assisted++;
                UsedAssist=true;
                ReadBest();
            }
            SelectCurvePlatform(null);
            field.Release(runner);
            SetField(fieldIndex+1);
            clock.ResolveImpulse();
        }

        void TickExterior(float x)
        {
            float old = Checkpoint;
            foreach (float save in Course.Saves)
                if (x >= save && save > Checkpoint && (runner.Grounded || save == 49)) Checkpoint = save;
            if (Checkpoint > old)
            {
                runner.RestorePoint();
                audioFx.PlayTune();
            }
            if (!Practice && Level!=0 && !Pursuit && x >= Mathf.Max(GlassX+1, Story ? Mathf.Max(LevelStart+(CalmRun && Level==1 ? 21 : 6),Checkpoint+2) : Checkpoint + (Retries>0 ? 2f : 0f)))
                director.SpawnSquad();

        }

        public void Assist()
        {
            if (!Editing || !selectedPlatform.IsLauncher || !selectedPlatform.FullPreview) return;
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
            if (Ranked && (BestTime == 0 || RunSeconds < BestTime))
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
