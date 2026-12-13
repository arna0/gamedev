using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace KineticShadow.Escape
{
    public sealed partial class EscapeGame
    {
        const string ComfortKey="KS.preferences.v1";
        // The unset preference also covers profiles saved before pace was added.
        public bool Relaxed { get; private set; } = true;
        public bool CalmRun => Relaxed && !Training;
        public void TogglePace()
        {
            Relaxed=!Relaxed;
            if (Playing && !Ending) { MixedPace=true; BestTime=0; }
            SaveComfort();
        }

        void LoadComfort()
        {
            if(Application.isBatchMode || !PlayerPrefs.HasKey(ComfortKey)) return;
            int bits=PlayerPrefs.GetInt(ComfortKey);
            Relaxed=(bits&32)==0;
            Guidance=(bits&1)!=0;
            rain=(bits&2)!=0;
            shake=(bits&4)!=0;
            SetAudioEnabled((bits&8)!=0);
            ReducedFX=(bits&16)!=0;
            ApplyQuality();
        }

        public void SaveComfort()
        {
            if(Application.isBatchMode) return;
            int bits=(Guidance?1:0)|(rain?2:0)|(shake?4:0)|(audioEnabled?8:0)|(ReducedFX?16:0)|(Relaxed?0:32);
            PlayerPrefs.SetInt(ComfortKey,bits);
            PlayerPrefs.Save();
        }
    }

    public sealed partial class UIManager
    {
        TMP_Text rateLabel;
        float sampleTime;
        int frameCount;
        bool showRate;

        void DisplayFrameRate()
        {
            if(Keyboard.current!=null && Keyboard.current.pKey.wasPressedThisFrame)
                showRate=!showRate;
            bool visible=showRate && game.Active && !game.reflex.Live;
            if(rateLabel.enabled!=visible)
            {
                rateLabel.enabled=visible;
                sampleTime=frameCount=0;
                rateLabel.text="";
            }
            if(!visible) return;
            sampleTime+=Time.unscaledDeltaTime;
            frameCount++;
            if(sampleTime<1) return;
            rateLabel.SetText("{0:0} FPS    /    {1:1} ms",frameCount/sampleTime,1000*sampleTime/frameCount);
            sampleTime=frameCount=0;
        }
    }
}
