using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    public sealed partial class EscapeGame
    {
        const string ProgressKey = "KS.relay.unlocked.v1";
        const int Last = 4;
        public int Level { get; private set; } = -1;
        public int Unlocked { get; private set; }
        public bool Story => Level >= 0;
        public float LevelStart => InRoom ? 0 : Story ? Course.Sectors[Level] : 0;
        public float LevelEnd => InRoom ? Room.Length : Story && Level<Last ? Course.Sectors[Level+1] : Course.Finish;
        public float Length => Story ? (Level<Last ? Course.Sectors[Level+1] : Course.Finish)-Course.Sectors[Level]+Room.Length : Course.Finish;
        public int PadCount => (InRoom && Room.HasField ? 1 : 0) + (Level switch { 0 or 1 or 4 => 1, 2 => 2, 3 => 0, _ => Course.Pads.Length });
        public static float RealStep => Time.captureDeltaTime>0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
        public bool Teaching => !InRoom && Level==0 && Guidance && !skipLessons;
        public bool LessonPaused { get; private set; }
        public int Lesson { get; private set; }
        public bool HighLine { get; private set; }
        public bool SkipFilm { get; set; }
        public float Blackout { get; private set; }
        public float SafetyMargin => Distance-Blackout;
        bool skipLessons;
        Transform outage;

        public static readonly string[] Names = {
            "Borrowed light", "The night shift", "Two live wires", "Last train", "Daybreak"
        };
        public static readonly string[] Missions = {
            "Follow the signal. Light the three ward lamps.",
            "Jump from the orange vents. Swing the weight into the pump switch.",
            "Read the wind at each launch. Connect both banks.",
            "Beat the train to the signal to extend the bridge.",
            "Stay ahead of the blackout. G spends a spare dash to push it back."
        };
        static readonly string[] Transmission = {
            "Mara, see my lamp? Two short flashes. The hospital's on its last battery.",
            "Pump three just seized. The steel is still pouring. Get clear of the pressure lines!",
            "The tow cable snapped. I've got six night nurses on this ferry and we're drifting.",
            "Last train out. I can see the Hunter's searchlight on the carriage roofs.",
            "Mara, the towers just went dark. I can't see you anymore."
        };
        static readonly string[] Reply = {
            "Two flashes, Len. I see you. I'll start with the lights outside your room.",
            "I used to work those lines. The steam can lift me over the glass.",
            "The wind shifts at the second bank. Keep your lamp on. I'll bring the cable across.",
            "Keep going. If I reach the signal first, I can drop the bridge.",
            "Count to two, little brother. I'm taking the last charge up to the mast."
        };
        static readonly string[] Voices={"Len","Foreman","Ferry pilot","Conductor","Len"};

        public static readonly string[] Lessons = {
            "Hold D to run. Keep holding it through each obstacle.",
            "Keep D held and hold S to slide under the beam.",
            "Release S. Hold D and Space to clear the gap.",
            "Keep D held. Tap C to dash through the glass."
        };

        void LoadCampaign()
        {
            learnedCounter=!Application.isBatchMode && PlayerPrefs.GetInt(LessonKey,0)==1;
            Unlocked = Application.isBatchMode ? 0 : Mathf.Clamp(PlayerPrefs.GetInt(ProgressKey,0),0,Last);
        }

        public void StartMission(int index)
        {
            if (index<0 || index>Unlocked || index>Last) return;
            Level=index;
            Training=Practice=false;
            skipLessons=false;
            ResetStage(true);
        }

        void CompleteMission()
        {
            if (!Story) return;
            Unlocked=Mathf.Max(Unlocked,Mathf.Min(Last,Level+1));
            if (Application.isBatchMode) return;
            PlayerPrefs.SetInt(ProgressKey,Unlocked);
            PlayerPrefs.SetInt("KS.relay.clear."+Level,1);
            PlayerPrefs.Save();
        }

        void ResetMissionState()
        {
            ReadingWarning=ReflexLessonActive=false;
            LessonPaused=false;
            if (!InRoom) Lesson=0;
            if (!InRoom && Retries==0) HighLine=false;
            Blackout=Checkpoint-16;
            outage=null;
            if (Level!=Last) return;
            outage=Art.Node(stage,"Rolling blackout",Blackout,0);
            Art.Shape(outage,fx.art.box,-12,0,24,28,Art.Ink,17,0,unlit);
            Art.Shape(outage,fx.art.box,0,0,.10f,28,Art.Signal,18,0,unlit);
            Art.Shape(outage,fx.art.glow,0,1,3,15,new Color(1,.08f,.19f,.45f),18,0,unlit);
        }

        IEnumerator BeginMission()
        {
            InIntro=true;
            runner.ReadKeyboard=false;
            runner.Body.simulated=false;
            runner.IntroCrouching=true;
            yield return Cinematic(false);
            runner.IntroCrouching=false;
            runner.Body.simulated=true;
            InIntro=false;
            Playing=true;
            runner.ReadKeyboard=true;
            SnapCamera();
            ui.Show(UIManager.Page.Run);
            if (Teaching) BeginLesson();
            else if (Level==1 && Guidance && !learnedCounter) StartReflexLesson();
            else Cue(Missions[Level],3.4f);
            introRoutine=null;
        }

        IEnumerator Cinematic(bool epilogue)
        {
            SkipFilm=false;
            ui.Show(UIManager.Page.Film);
            float x=runner.Body.position.x;
            int opened=Time.frameCount;
            for (int shot=0;shot<2 && !SkipFilm;shot++)
            {
                bool ward=epilogue ? shot==1 : shot==0;
                string line = epilogue
                    ? (shot==0 ? "Len? The mast is live. Give me our signal. Please." :
                       ExtraLight ? "Two short flashes, sis. Even the spare battery's full. Come downstairs." :
                                    "Two short flashes, sis. The ventilators are humming. Come downstairs.")
                    : shot==0 ? Transmission[Level] : Reply[Level];
                ui.FrameFilm(epilogue ? "First light" : Names[Level],ward ? (epilogue ? "Len" : Voices[Level]) : "Mara",line,
                    epilogue ? "All five relays online" : Missions[Level],ward,epilogue);
                if(ward) audioFx.PlayLocation(epilogue ? 0 : Level);
                else audioFx.PlayUI();
                float duration=Mathf.Max(3.2f,line.Length*.056f);
                bool held=false;
                for(float t=0;t<duration && !SkipFilm;)
                {
                    // Enter also opens the next chapter from Results.
                    var k=Time.frameCount==opened ? null : Keyboard.current;
                    if (k!=null && (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame))
                        SkipFilm=true;
                    if (k!=null && k.spaceKey.wasPressedThisFrame) break;
                    if (k!=null && k.pKey.wasPressedThisFrame)
                    {
                        held=!held;
                        Paused=held;
                        clock.Freeze(epilogue || held);
                        ui.HoldFilm(held);
                    }
                    if(held || Paused) { yield return null; continue; }
                    float u=ReducedFX ? .5f : Mathf.SmoothStep(0,1,t/duration);
                    if(ward) ui.DrawWard(ReducedFX ? .5f : t/duration);
                    // Keep each reverse shot anchored in the corresponding playable space.
                    if(!ward)
                    {
                        Vector3 pose=epilogue ? new Vector3(-4+3*u,1.2f,5.1f-u) : Level switch {
                            1=>new Vector3(1+2*u,.42f,2.5f+1.25f*u),
                            2=>new Vector3(1.1f,1.8f-1.3f*u,4.1f-1.45f*u),
                            3=>new Vector3(3.6f-2.5f*u,.42f,3.4f),
                            4=>new Vector3(-2+2.8f*u,.65f,3.5f-1.3f*u),
                            _=>new Vector3(1.6f-.8f*u,.38f,3.3f-.65f*u)
                        };
                        view.transform.position=new Vector3(x+pose.x,runner.Body.position.y+pose.y,-10);
                        view.orthographicSize=pose.z;
                    }
                    if (epilogue) city.LightMast(shot==0 ? u : 1);
                    t+=RealStep;
                    yield return null;
                }
                if(held)
                {
                    Paused=false;
                    clock.Freeze(epilogue);
                }
                yield return null;
            }
            if (epilogue) city.LightMast(1);
        }

        void BeginLesson()
        {
            LessonPaused=true;
            clock.Freeze(true);
            audioFx.PlayUI();
        }

        public void SkipLessons()
        {
            skipLessons=true;
            LessonPaused=false;
            clock.Freeze(false);
            Cue("Training skipped. Esc pauses the run.");
        }

        void ReadLesson(Keyboard k)
        {
            if(k==null) return;
            if(k.escapeKey.wasPressedThisFrame) { Pause(!Paused); return; }
            if(Paused) return;
            if(k.enterKey.wasPressedThisFrame) { SkipLessons(); return; }
            bool forward=k.dKey.isPressed || k.rightArrowKey.isPressed;
            bool low=k.sKey.isPressed || k.downArrowKey.isPressed;
            bool jump=k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed;
            bool dash=k.cKey.isPressed || k.leftCtrlKey.isPressed;
            if (!forward || (Lesson==1 && !low) || (Lesson==2 && (!jump || low)) || (Lesson==3 && !dash)) return;
            CompleteLesson();
        }

        public void CompleteLesson()
        {
            if (!LessonPaused || Paused) return;
            LessonPaused=false;
            clock.Freeze(false);
            selectionFrame=Time.frameCount;
            runner.ReadMovement(1,Lesson==2,Lesson==1,Lesson==1,Lesson==3,Lesson==2);
            Lesson++;
            audioFx.PlayTune();
        }

        public void RideExpress()
        {
            if(Level!=3 || HighLine) return;
            HighLine=true;
            BankDash();
        }

        void TickMission()
        {
            TickChapter(Distance);
            if (Teaching && ((Lesson==1 && Distance>=9f) ||
                (Lesson==2 && Distance>=FirstEdge-1f) || (Lesson==3 && Distance>=GlassX-2.7f)))
            {
                BeginLesson();
                return;
            }
            if (Level!=Last || Distance>=LevelEnd || InRoom && !RoomStarted) return;
            Blackout+=7.4f*Time.deltaTime;
            outage.localPosition=new Vector3(Blackout,0);
            if (SafetyMargin<=0) FinishRun("BLACKOUT");
        }
    }
}
