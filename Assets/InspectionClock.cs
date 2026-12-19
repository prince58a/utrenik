using System;

public sealed class InspectionClock
{
    public const double Budget=30, Limit=60;
    double elapsed, outstanding;
    public double Remaining => Budget-elapsed;
    public double Debt => outstanding+Math.Max(0,-Remaining);
    public bool Lost => Debt>=Limit;
    public float Intensity => (float)Math.Min(1,Debt/Limit);

    public void Advance(double seconds)
    {
        elapsed=Math.Min(Budget+Limit-outstanding,elapsed+Math.Max(0,seconds));
    }

    public void Settle()
    {
        if(Lost) return;
        outstanding=Math.Max(0,outstanding-Remaining);
        elapsed=0;
    }
}
