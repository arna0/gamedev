using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    public sealed partial class EscapeGame
    {
        const string LessonKey="KS.lesson.reflex.v1";
        public bool ReflexLessonActive { get; private set; }
        public bool ReadingWarning { get; private set; }
        public bool ResponseThisFrame => responseFrame==Time.frameCount;
        public bool ResponseHeld { get; private set; }
        bool learnedCounter;
        int responseFrame=-1;
        KineticBolt lessonBolt;
        float emitAfter;

        Vector2 lessonOrigin;
        KineticBolt PracticePass()
        {
            if (ReflexLessonActive || Exercise==1)
            {
                // A real run-up supplies the momentum for the guided demonstration.
                runner.InputMove(1,false,false,false,false);
                return KineticBolt.Spawn(this,runner.Body.position+new Vector2(13,.4f),Vector2.left,Shot.Hostile,null);
            }
            return KineticBolt.Spawn(this,runner.Body.position+new Vector2(8,.4f),Vector2.left,Shot.Hostile,null);
        }

        void ResetDemonstration()
        {
            runner.InputMove(0,false,false,false,false);
            runner.Body.linearVelocity=Vector2.zero;
            runner.Body.position=lessonOrigin;
        }

        void ReadResponse(Keyboard k)
        {
            var mouse=Mouse.current;
            bool counter=k!=null && k.fKey.wasPressedThisFrame || mouse!=null && mouse.rightButton.wasPressedThisFrame;
            bool store=k!=null && k.gKey.wasPressedThisFrame;
            ResponseHeld=reflex.Live && !counter && !store && (k!=null && (k.fKey.isPressed || k.gKey.isPressed)
                || mouse!=null && mouse.rightButton.isPressed);
            if (!reflex.Live)
            {
                if(store && !counter) RepelBlackout();
                if (counter && !Training && !ReflexLessonActive && !InputBlocked) runner.combat.Melee();
                return;
            }
            if (!Training && !ReflexLessonActive && k!=null &&
                (reflex.CanDuck && (k.sKey.isPressed || k.downArrowKey.isPressed) ||
                 reflex.CanLeap && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame)))
                return;
            if (!counter && !store) return;
            responseFrame=Time.frameCount;
            if (Training && (Exercise==1 ? !counter : counter) || ReflexLessonActive && !counter) return;
            var choice=counter ? ReflexWindow.Choice.Counter : ReflexWindow.Choice.Store;
            if (reflex.TryChoose(choice,reflex.EncounterId) && reflex.Live) audioFx.PlayQueued();
        }

        void StartReflexLesson()
        {
            lessonOrigin=runner.Body.position;
            ReflexLessonActive=true;
            ReadingWarning=false;
            runner.ClearBuffer();
            emitAfter=Time.time+.7f;
            lessonBolt=null;
        }

        public void EndReflexLesson(bool completed)
        {
            if (lessonBolt && lessonBolt.Hostile) lessonBolt.Absorb();
            lessonBolt=null;
            ResetDemonstration();
            ReflexLessonActive=ReadingWarning=false;
            reflex.Cancel();
            if (!completed) clock.Freeze(Paused);
            if (completed)
            {
                learnedCounter=true;
                if (!Application.isBatchMode)
                {
                    PlayerPrefs.SetInt(LessonKey,1);
                    PlayerPrefs.Save();
                }
            }
            selectionFrame=Time.frameCount;
            Notify(GuideKind.Result,completed ? "Counter learned. Hold D to move." : "Hold D to start the run",1.8f);
        }

        public void ResumeWarning()
        {
            if (!ReadingWarning || Paused) return;
            ReadingWarning=false;
            runner.InputMove(1,false,false,false,false);
            clock.Freeze(false);
        }

        void TickReflexLesson(Keyboard k)
        {
            if (k!=null && k.enterKey.wasPressedThisFrame) { EndReflexLesson(false); return; }
            if (lessonBolt && !lessonBolt.Hostile && lessonBolt.Reflected)
            {
                EndReflexLesson(true);
                return;
            }
            if (!lessonBolt || !lessonBolt.Hostile)
            {
                if (Time.time<emitAfter) return;
                ResetDemonstration();
                lessonBolt=PracticePass();
                emitAfter=Time.time+1.5f;
                shownWarning=false;
            }
            if (!reflex.Live) return;
            if (!shownWarning)
            {
                ReadingWarning=shownWarning=true;
                clock.Freeze(true);
                return;
            }
            ReadResponse(k);
            if (reflex.Pending!=ReflexWindow.Choice.None || lessonBolt.Reflected) ResumeWarning();
        }
        bool shownWarning;
    }
}
