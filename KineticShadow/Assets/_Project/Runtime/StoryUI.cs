using TMPro;
using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed partial class UIManager
    {
        RectTransform coach;
        TMP_Text coaching, coachKeys, speaker, subtitle, reserve;
        int lessonShown;

        void ChapterList()
        {
            WrappedLabel(panel,"Restore the five relays. Each chapter saves your progress.",66,201,430,88,23,Muted);
            for(int i=0;i<EscapeGame.Names.Length;i++)
            {
                int id=i;
                float y=310+i*109;
                string caption=$"0{i+1}    {EscapeGame.Names[i]}";
                if(i<=game.Unlocked)
                    Link(caption,y,()=>game.StartMission(id),i==game.Unlocked,28);
                else Label(caption,98,y,420,54,27,Muted);
                bool clear=!Application.isBatchMode && PlayerPrefs.GetInt("KS.relay.clear."+i)>0;
                string status=i>game.Unlocked ? "Locked" : clear ? "Cleared" : "Available";
                Label(Course.Titles[i]+"    /    "+status,99,y+53,435,36,18,
                    clear ? Art.SafeGreen : i<=game.Unlocked ? Art.NeonLavender : Muted);
            }
        }

        public void FrameFilm(string name,string actor,string line,string goal)
        {
            if(!subtitle || subtitle.transform.parent!=panel)
            {
                Band(panel,0,0,1920,129,PanelBg);
                Band(panel,0,822,1920,258,PanelBg);
                Band(panel,76,822,176,5,Purple);
                Label(name,76,23,900,80,49,White,true);
                Label("Space   Next       Enter   Skip",1190,32,650,64,23,Muted,true,TextAlignmentOptions.MidlineRight);
                speaker=Label(actor,78,843,460,48,29,Art.NeonLavender,true);
                subtitle=WrappedLabel(panel,line,78,900,1660,105,35,White);
                Label(goal,78,1003,1720,58,24,Muted);
            }
            speaker.text=actor;
            subtitle.text=line;
        }

        void ChapterResult()
        {
            string next=game.Level==4 ? "The ward has power again." : "Next    /    "+EscapeGame.Names[game.Level+1];
            Label(EscapeGame.Names[game.Level]+"    /    "+game.Rank,66,201,460,58,30,Art.SafeGreen,true);
            string best=game.PersonalBest ? "New best" : game.BestTime>0 ? $"Best {game.BestTime:0.00} s" : "Complete";
            string extra=game.PadCount>0 ? $"Precision    {game.Precision} / {game.PadCount}     Assist    {game.Assisted}" :
                game.Level==3 ? (game.HighLine ? "Express rail reached" : "Street route") : $"Peak energy    {game.PeakEnergy:0.0} kJ";
            WrappedLabel(panel,$"{game.Length:0} m     /     {game.RunSeconds:0.00} s     /     {best}\n\n{extra}\nStored dashes    {game.Banks}\nCounters    {game.reflex.Returns}\nHits    {game.Hits}     /     Retries    {game.Retries}\n\n{next}",66,300,445,360,24,White);
            if(game.Level<4) Link("NEXT CHAPTER   [Enter]",677,()=>game.StartMission(game.Level+1),true,27);
            else Link("FULL RUN   /   640 m",677,()=>game.StartRun(false),true,27);
            Link("REPLAY   [R]",753,()=>game.ResetStage(true),false,27);
            Link("CHAPTERS",829,()=>{game.ResetStage(false);Show(Page.Chapters);},false,26);
        }

        void BuildCoaching()
        {
            reserve=Label("C    /    Spare dash ready",1420,99,465,60,23,Color.cyan,true,TextAlignmentOptions.MidlineRight);
            reserve.enabled=false;
            coach=Rect(panel,"Lesson",380,211,1160,193);
            Band(coach,0,0,1160,193,PanelBg);
            Band(coach,0,0,6,193,Purple);
            coaching=CreatePanelLabel(coach,"",38,24,1090,76,31,White,true);
            coachKeys=CreatePanelLabel(coach,"",38,107,1090,58,24,Art.NeonLavender,true);
            coach.gameObject.SetActive(false);
            lessonShown=-1;
        }

        void MissionHud(bool focusing)
        {
            bool teaching=game.LessonPaused;
            if (coach.gameObject.activeSelf!=teaching) coach.gameObject.SetActive(teaching);
            if(teaching && lessonShown!=game.Lesson)
            {
                lessonShown=game.Lesson;
                coaching.text=EscapeGame.Lessons[game.Lesson];
                coachKeys.text=$"Training    {game.Lesson+1} / 4        Keep D held        Enter   Skip lessons";
            }
            bool clear=focusing || teaching || game.Ending || game.Training;
            energy.enabled=energyTrack.enabled=!clear;
            for (int i=0;i<2;i++)
            {
                bool show=!clear && (i==0 ? game.implantA : game.implantB)>=0;
                if(slotRoots[i].gameObject.activeSelf!=show) slotRoots[i].gameObject.SetActive(show);
            }
            reserve.enabled=game.Reserve && !clear && !game.Editing;
            physicsReadout.enabled=loadout.enabled=hudWeaponIcon.enabled=flowBadge.enabled=!clear;
            if (cross && cross.gameObject.activeSelf!=(!clear && !game.Editing)) cross.gameObject.SetActive(!clear && !game.Editing);
            if (clear)
            {
                prompt.text="";
                sandyOverlayGroup.alpha=speedLinesGroup.alpha=0;
                if (teaching) bannerText.text="";
                if (game.Training)
                {
                    speed.text="REFLEX TRAINING";
                    speed.fontSize=23;
                    health.SetText("STEP {0} / 3",game.Exercise+1);
                    if (!focusing) bannerText.text=game.CoachLine;
                    prompt.text="R   Restart drill       Esc   Pause";
                }
            }
            else if (game.Editing && game.selectedPlatform.IsLauncher)
            {
                var pad=game.selectedPlatform;
                bannerText.SetText("Boost   {0:1} m      /      Reserve   {1:1} m",pad.Gap+2.5f,pad.Gap+5.5f);
                if (game.Level==0) prompt.text="Hold Left to fly farther. Press Space when green.";
            }
            else if(game.Level==3 && game.Distance>425 && game.Distance<441)
                prompt.text="Jump onto the high rail to store a dash.";
            else if(game.Level==4 && !game.Editing && game.SafetyMargin<10)
                prompt.text="Blackout closing. Dash with C!";
        }
    }
}
