using UnityEngine;
using UnityEngine.UI;

namespace KineticShadow.Escape
{
    public sealed partial class UIManager
    {
        Image energyTrack, focusStripe;

        void ShowFocus(ReflexWindow focus)
        {
            bool strong=focus.CanCounter;
            bool bolt=focus.IsBolt;
            string avoid=focus.CanDuck ? "S   Duck" : focus.CanLeap ? "Space   Jump" : "Move clear";
            if (game.Training && game.Exercise==0) focusAction.text="Hold S to duck under the line";
            else if (focus.Pending==ReflexWindow.Choice.Store) focusAction.text="Absorbing impulse";
            else if (focus.Pending==ReflexWindow.Choice.Counter) focusAction.text=strong ? "Counter queued" : "Low momentum. Dodge now";
            else if (game.Training && game.Exercise==2) focusAction.text="G   Store the impulse";
            else if (game.ReflexLessonActive) focusAction.text="More momentum. Tap F to redirect";
            else if (strong) focusAction.text=(bolt ? "F   Redirect" : "F   Counter")+
                (bolt && !game.Reserve ? "       G   Store" : "       "+avoid);
            else focusAction.text=avoid+(bolt && !game.Reserve ? "       G   Store" : "       F risks knockback");
            focusAction.color=strong ? Art.SafeGreen : White;
            focusStripe.color=strong ? Art.SafeGreen : Art.Signal;
            if (game.ResponseHeld && focus.Pending==ReflexWindow.Choice.None)
                focusData.text="Release and tap again for this encounter.";
            else if(game.ReadingWarning)
                focusData.text=$"You {focus.RunnerMomentum:0} > incoming {focus.RequiredMomentum:0} N s    /    Enter   Skip";
            else focusData.SetText("You {0:0}    /    Incoming {1:0} N s       {2:2} s       Clear {3:2} m",
                focus.RunnerMomentum,focus.RequiredMomentum,focus.Eta,Mathf.Abs(focus.Shift));
            meterFill.rectTransform.anchoredPosition=new Vector2(
                60+940*Mathf.Clamp01(focus.Eta/ReflexWindow.Horizon),-85);
        }

        void TrainingResult()
        {
            Label("3 / 3    Exercises complete",66,202,450,60,28,Art.SafeGreen,true);
            WrappedLabel(panel,$"{game.DrillSeconds:0.0} s    /    {game.Misses} missed\n\nS clears a high path. F needs more momentum. G stores one spare dash.\n\nIn a run, press C again during cooldown to spend it.",66,300,430,335,25,White);
            Link("REPEAT   [R]",686,game.StartTraining,true,29);
            Link("FULL RUN",765,()=>game.StartRun(false),false,28);
        }
    }
}
