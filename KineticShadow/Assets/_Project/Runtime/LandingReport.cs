namespace KineticShadow.Escape
{
    public readonly struct LandingReport
    {
        public readonly string Field, Outcome;
        public readonly float LaunchX, ContactX, Height, Predicted, Gravity;
        public readonly bool Assisted;
        public float Actual => ContactX-LaunchX;
        public float Error => Actual-Predicted;
        public string Summary => $"Predicted {Predicted:0.0} m    Landed {Actual:0.0} m    {Outcome}";
        public string Detail => $"{Summary}    Error {Error:+0.00;-0.00;0} m";
        public LandingReport(KineticCurvePlatform field,float from,float to,float height,string outcome)
        {
            Field=field.label;
            Outcome=outcome;
            LaunchX=from;
            ContactX=to;
            Height=height;
            Predicted=field.CommittedRange;
            Gravity=field.CommittedGravity;
            Assisted=field.Assisted;
        }
    }
}
