using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    // Use the same contact predictor, hitbox and reaction window as a live run.
    public sealed partial class EscapeGame
    {
        public bool Training { get; private set; }
        public int Exercise { get; private set; }
        public int Misses { get; private set; }
        public string CoachLine { get; private set; }
        public float DrillSeconds { get; private set; }
        public static readonly string[] DrillNames = { "Duck", "Redirect", "Store a dash" };
        static readonly string[] DrillHelp = {
            "Hold S when the path appears. Stay low until it passes.",
            "Wait for the marker to enter green, then press F.",
            "Wait for green, then press G to store a second dash."
        };
        KineticBolt practiceBolt;
        float nextExercise;
        bool contact;

        public void StartTraining()
        {
            Training=true;
            Level=-1;
            Practice=true;
            ResetStage(true);
        }

        void PrepareTraining()
        {
            Exercise=Misses=0;
            DrillSeconds=0;
            nextExercise=Time.time+2f;
            CoachLine=DrillHelp[0];
            contact=false;
            practiceBolt=null;
            runner.ReadKeyboard=false;
        }

        public void RecordTrainingContact() => contact=true;

        void MarkExercise(bool passed)
        {
            if (practiceBolt && practiceBolt.Hostile) practiceBolt.Absorb();
            practiceBolt=null;
            reflex.Cancel();
            runner.InputMove(0,false,false,false,false);
            contact=false;
            if (!passed)
            {
                Misses++;
                CoachLine="Missed. "+DrillHelp[Exercise];
                audioFx.PlayDamage();
            }
            else
            {
                Exercise++;
                if (Exercise==3)
                {
                    Playing=false;
                    clock.Freeze(true);
                    audioFx.PlayResult(true);
                    ui.result="DRILL CLEAR";
                    ui.Show(UIManager.Page.Result);
                    return;
                }
                CoachLine=Exercise==1 ? "Clear. Release S. Wait for green, then press F." :
                    "Redirected. Now press G on green to store a dash.";
                audioFx.PlayTune();
            }
            if (Relaxed && Exercise>0)
                CoachLine=(passed ? "Good. " : "Try again. ")+(Exercise==1 ?
                    "Tap F when the warning appears." : "Tap G when the warning appears.");
            nextExercise=Time.time+2.1f;
        }

        void UpdateTraining(Keyboard keys)
        {
            DrillSeconds+=RealStep;
            if (contact) { MarkExercise(false); return; }
            if (Exercise==1 && reflex.Returns>0 || Exercise==2 && Reserve)
            {
                MarkExercise(true);
                return;
            }
            if (!practiceBolt)
            {
                if (Time.time<nextExercise) return;
                CoachLine=Relaxed && Exercise>0 ? (Exercise==1 ? "Tap F when the warning appears." :
                    "Tap G when the warning appears.") : DrillHelp[Exercise];
                practiceBolt=PracticePass();
            }

            if (Exercise==0)
            {
                if (reflex.Live && keys!=null && (keys.sKey.isPressed || keys.downArrowKey.isPressed))
                    runner.InputMove(0,false,true,false,false);
                if (practiceBolt.transform.position.x < runner.Body.position.x-.75f)
                    MarkExercise(runner.Low);
            }
            else
            {
                ReadResponse(keys);
                if (Exercise==1 && reflex.Returns>0 || Exercise==2 && Reserve) MarkExercise(true);
            }
        }
    }
}
