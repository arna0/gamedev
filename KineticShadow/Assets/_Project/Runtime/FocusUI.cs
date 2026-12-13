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
            if (game.Training && game.Exercise==0)
                focusAction.text="Hold S to duck under the line";
            else if (focus.Early)
                focusAction.text="Too early. Wait for green.";
            else if (game.Training)
                focusAction.text=game.Exercise==1
                    ? (ready ? "F   Redirect now" : "Press F when the marker reaches green")
                    : (ready ? "G   Store dash now" : "Press G when the marker reaches green");
            else if(ready)
                focusAction.text=!focus.IsBolt ? "F   Counter now" : game.Reserve ?
                    "F   Redirect now       Reserve full" : "F   Redirect       G   Store dash";
            else
                focusAction.text=duck ? "S   Duck now       F   On green" :
                    game.runner.Grounded ? "Space   Jump now       F   On green" : "F   On green";
            focusAction.color=ready ? Art.SafeGreen : White;
            focusStripe.color=ready ? Art.SafeGreen : Art.Signal;
            focusData.SetText(duck ? "Impact in {0:2} s      /      Clear {1:2} m down" :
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
