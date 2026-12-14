using UnityEngine;

namespace KineticShadow.Escape
{
    public enum StoryLeg { Course, RelayRoom }

    public readonly struct RoomSpec
    {
        public readonly int Length, Save, Gate, Edge, Pane, Field, Gap;
        public readonly string Name, Objective, Restored;
        public RoomSpec(string name,int length,int save,string objective,string restored,
            int gate=-100,int edge=-100,int pane=-100,int field=-100,int gap=0)
        {
            Name=name; Length=length; Save=save; Objective=objective; Restored=restored;
            Gate=gate; Edge=edge; Pane=pane; Field=field; Gap=gap;
        }
        public bool HasField => Field>0;
    }

    public sealed partial class EscapeGame
    {
        static readonly RoomSpec[] Rooms={
            new("Ward corridor",72,24,"Catch three crosses to power the beds.",
                "Mara, the corridor lights just came back.",14,32,54),
            new("Switch house",92,20,"Push the weight to open the bypass, or dash through glass.",
                "The pumps are turning. I can hear water upstairs.",pane:58),
            new("River junction",104,72,"Choose the upper boost or bank a spare dash.",
                "Both banks have power. The ferry can cross again.",pane:63,field:22,gap:12),
            new("East platform",112,60,"Race the train to the signal for a bridge.",
                "The train made it. Everyone is inside.",gate:40,edge:78),
            new("Hospital roof",120,42,"Outrun the dark. Carry the last charge to the mast.",
                "The monitors are back. Stay with me, Mara.",gate:17,pane:100,field:60,gap:14)
        };

        public StoryLeg Leg { get; private set; }
        public bool InRoom => Story && Leg==StoryLeg.RelayRoom;
        public RoomSpec Room => Rooms[Level];
        public float RemainingToRelay => Mathf.Max(0,LevelEnd-Distance)+(Story && !InRoom ? Room.Length : 0);
        public string RouteId { get; private set; }
        public bool Bypass { get; private set; }
        public bool RoomHigh { get; private set; }
        public bool RoomStarted { get; private set; }
        public bool ExtraLight { get; private set; }
        bool patrolSent;
        float roomLead;
        struct RoomSave
        {
            public int Health, Banks, Precision, Assisted, Landings, Lamps;
            public float Train;
            public float Dash, Energy, Lead, RollJ;
            public float[] Cooldowns;
            public bool Reserve, High, Bypass, Extra;
            public string Route;
            public LandingReport? Landing;
        }
        RoomSave roomSave;

        void SaveRoom(float lead)
        {
            roomSave=new RoomSave {
                Lamps=lampMask, Train=TrainX,
                Health=runner.Integrity, RollJ=runner.RecoveredJ, Dash=runner.DashRemaining, Energy=runner.core.Energy,
                Cooldowns=runner.core.RemainingCooldowns(), Reserve=Reserve,Banks=Banks,High=RoomHigh,
                Bypass=Bypass, Lead=lead, Route=RouteId, Extra=ExtraLight, Precision=Precision,
                Assisted=Assisted, Landings=Landings, Landing=LastLanding
            };
        }

        public bool TryEnterRelayRoom()
        {
            if (!Active || !Story || InRoom || Distance<LevelEnd) return false;
            float lead=Level==Last ? Mathf.Max(16,SafetyMargin) : 16;
            lampMask=0;
            SaveRoom(lead);
            Leg=StoryLeg.RelayRoom;
            Checkpoint=0;
            BuildStage(true,true);
            return true;
        }

        void RestoreRoom()
        {
            var state=roomSave;
            lampMask=state.Lamps;
            runner.RestoreRoomVitals(state.Health,state.Dash,state.RollJ);
            runner.core.RestoreCharge(state.Energy,state.Cooldowns);
            Reserve=state.Reserve; Banks=state.Banks; Bypass=state.Bypass;
            RoomHigh=state.High; RouteId=state.Route; ExtraLight=state.Extra;
            Precision=state.Precision; Assisted=state.Assisted; Landings=state.Landings;
            LastLanding=state.Landing;
            RoomStarted=patrolSent=false;
            roomLead=state.Lead;
            Blackout=Checkpoint-roomLead;
            if (outage) outage.localPosition=new Vector3(Blackout,0);
            if (Bypass) city.OpenBypass();
            if (Level==Last) city.LightMast(ExtraLight ? .8f : .28f);
            TeachingTransition();
        }

        void TeachingTransition()
        {
            selectionFrame=Time.frameCount;
            audioFx.PlayTune();
            Notify(GuideKind.Result,Checkpoint==0 ? Room.Name+"    /    Hold D to run" : "Relay checkpoint    /    Hold D to run",1.2f);
        }

        public void PowerBypass(float energy)
        {
            if (!InRoom || Level!=1 || Bypass || !Active || energy<.65f) return;
            Bypass=true; RouteId="Pendulum bypass";
            city.OpenBypass();
            audioFx.PlayTune();
            Notify(GuideKind.Physics,$"Switch powered    {energy:0.0} kJ    Gate open");
        }

        public void TakeRoomRail()
        {
            if (!InRoom || RoomHigh || (Level!=2 && Level!=3)) return;
            RoomHigh=true;
            RouteId=Level==2 ? "Upper cable" : "Express line";
            if (Level==3 && !HighLine) BankDash();
            Notify(GuideKind.Result,RouteId);
        }

        void TickRoom()
        {
            float x=Distance;
            if (!RoomStarted && (x>Checkpoint+.1f || runner.MoveInput>0)) RoomStarted=true;
            if (!RoomStarted) return;
            if (x>=Room.Save && Checkpoint<Room.Save && runner.Grounded && !runner.InFlight)
            {
                Checkpoint=Room.Save;
                runner.RestorePoint();
                if (string.IsNullOrEmpty(RouteId))
                    RouteId=Level==2 ? "Lower cable" : Level==3 ? "Street" : Room.Name;
                SaveRoom(16);
                audioFx.PlayTune();
            }
            if (Level==1 && !patrolSent && x>=64 && x<79)
            {
                patrolSent=true;
                director.Spawn(Role.Interceptor,81,.92f);
            }
            if (Level==1 && x>=60 && !Bypass) RouteId="Glass route";
            if (Level==2 && x>=72)
            {
                city.LightMast(RoomHigh ? .82f : .55f);
                city.LightCable(RoomHigh);
            }
            if (Level==Last)
            {
                if (x>=75 && (runner.LastRollKJ>0 || Precision>roomSave.Precision)) ExtraLight=true;
                city.LightMast(x<60 ? .22f : ExtraLight ? .9f : x>=100 ? .73f : .52f);
            }
            if (x>=Room.Length-8 && !roomMessage)
            {
                roomMessage=true;
                Notify(GuideKind.Result,"Len    /    "+Room.Restored,2);
            }
        }

        bool roomMessage;
        bool RoomUrgent => Room.Gate>0 && Distance>=Room.Gate-WarningRange && Distance<Room.Gate+1.4f ||
            Room.Edge>0 && Distance>=Room.Edge-WarningRange && Distance<Room.Edge ||
            !Bypass && Room.Pane>0 && Distance>=Room.Pane-7 && Distance<Room.Pane ||
            NextField && NextField.startPos.x-Distance<8;

        string RoomGuide()
        {
            float x=Distance;
            if (runner.InFlight) return "Hold S to roll on landing";
            if (NextField && NextField.startPos.x-x<11) return RunUpHint;
            if (runner.JumpQueued) return "Jump ready. Keep holding D";
            if (x>=Room.Gate-WarningRange && x<Room.Gate+1.4f && runner.Body.position.y<2)
                return "Hold S under the beam";
            if (BridgeDown && x<Room.Edge+5) return "Green bridge. Run straight across";
            if (Room.Edge>0 && x>=Room.Edge-WarningRange && x<Room.Edge)
                return runner.Low ? "Release S to jump" : x<Room.Edge-5.5f ? "Gap ahead. Prepare to jump" : "Press Space now to jump";
            if (!Bypass && x>Room.Pane-8 && x<Room.Pane && runner.Body.position.y<3)
                return DashInstruction(Room.Pane-x);
            if (RoomHigh && Level==2 && x>45 && x<75) return "Stay on the upper cable";
            if (Level==1 && x>18 && x<36 && !Bypass) return "Push the weight or hold S to slip under";
            if (Level==2 && x>=34 && x<46 && !runner.InFlight) return "Jump to ride the cable or dash through glass";
            if (Level==3 && x>=14 && x<=26) return "Jump onto the rail to beat the train";
            if (Level==3 && x>=45 && x<SignalX) return "Beat the train to the signal. C to dash";
            if (Level==Last && SafetyMargin<9 && runner.GetDashState()==DashState.Ready) return "Tap C to stay ahead";
            if (x<14) return Room.Objective;
            return "Hold D to reach the relay";
        }
    }
}
