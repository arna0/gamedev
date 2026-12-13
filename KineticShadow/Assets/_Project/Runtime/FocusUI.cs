using UnityEngine;
using UnityEngine.UI;

namespace KineticShadow.Escape
{
    public sealed partial class UIManager
    {
        Image energyTrack, focusStripe;

        void ShowFocus(ReflexWindow focus)
        {
            bool ready=focus.Ready && !focus.Early;
            bool duck=focus.Shift<0;
            if (game.ReadingWarning)
                focusAction.text=game.Relaxed ? "Tap F once to redirect" : "Space   Start the timing drill";
            else if (game.Training && game.Exercise==0)
                focusAction.text="Hold S to duck under the line";
            else if (game.Relaxed)
            {
                if (focus.Pending==ReflexWindow.Choice.Counter)
                    focusAction.text=focus.IsBolt ? "Redirect ready" : "Counter ready";
                else if (focus.Pending==ReflexWindow.Choice.Store)
                    focusAction.text="Ready to store a dash";
                else if (game.ReflexLessonActive) focusAction.text="Tap F to redirect";
                else if (game.Training)
                    focusAction.text=game.Exercise==1 ? "Tap F to redirect" : "Tap G to store a dash";
                else if (!focus.IsBolt)
                    focusAction.text=focus.CanLeap ? "F   Counter       Space   Jump" : "F   Counter";
                else if (focus.CanDuck)
                    focusAction.text=game.Reserve ? "S   Duck       F   Redirect" : "S   Duck       F   Redirect       G   Store";
                else if (focus.CanLeap)
                    focusAction.text=game.Reserve ? "Space   Jump       F   Redirect" : "Space   Jump       F   Redirect       G   Store";
                else focusAction.text=game.Reserve ? "F   Redirect" : "F   Redirect       G   Store a dash";
            }
            else if (focus.Early)
                focusAction.text="Too early. Wait for green.";
            else if (game.ReflexLessonActive)
                focusAction.text=ready ? "F   Redirect now" : "Get ready to tap F on green";
            else if (game.Training)
                focusAction.text=game.Exercise==1
                    ? (ready ? "F   Redirect now" : "Press F when the marker reaches green")
                    : (ready ? "G   Store dash now" : "Press G when the marker reaches green");
            else if(ready)
                focusAction.text=!focus.IsBolt ? "F   Counter now" : game.Reserve ?
                    "F   Redirect now       Reserve full" : "F   Redirect       G   Store dash";
            else
                focusAction.text=focus.CanDuck ? "S   Duck now       F   On green" :
                    focus.CanLeap ? "Space   Jump now       F   On green" : "F   On green";
            focusAction.color=ready ? Art.SafeGreen : White;
            focusStripe.color=ready ? Art.SafeGreen : Art.Signal;
            if (game.ReadingWarning)
                focusData.text=game.Relaxed ? "Time paused. Your suit will act on green.    Enter   Skip" :
                    "Time paused. Press F when the marker turns green.    Enter   Skip";
            else if (game.ResponseHeld && focus.Pending==ReflexWindow.Choice.None)
                focusData.text="Release the key and tap again for this warning.";
            else if (game.Relaxed && focus.Pending!=ReflexWindow.Choice.None)
                focusData.text="The suit will act on green. No second tap needed.";
            else if (game.Relaxed && !game.ShowTelemetry)
                focusData.text=game.Training && game.Exercise==0 ? "Stay low until the line passes" :
                    game.Reserve && focus.IsBolt ? "Reserve full. Tap F now to redirect." :
                    "Choose now. The suit handles the timing.";
            else focusData.SetText(duck ? "Impact in {0:2} s      /      Clear {1:2} m down" :
                "Impact in {0:2} s      /      Clear {1:2} m up",focus.Eta,Mathf.Abs(focus.Shift));
            meterFill.rectTransform.anchoredPosition=new Vector2(
                60+940*Mathf.Clamp01(focus.Eta/ReflexWindow.Horizon),-85);
        }

        void TrainingResult()
        {
            Label("3 / 3    Exercises complete",66,202,450,60,28,Art.SafeGreen,true);
            WrappedLabel(panel,$"{game.DrillSeconds:0.0} s    /    {game.Misses} missed\n\nS clears a high path. F returns a bolt on green. G stores one spare dash.\n\nIn a run, press C again during cooldown to spend it.",66,300,430,335,25,White);
            Link("REPEAT   [R]",686,game.StartTraining,true,29);
            Link("FULL RUN",765,()=>game.StartRun(false),false,28);
        }
    }
}
