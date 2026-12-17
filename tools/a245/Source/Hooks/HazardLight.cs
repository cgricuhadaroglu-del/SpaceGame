namespace SpaceNext;

// Pure readout of surviving fittings. Intervals use the simulation clock, including
// during tactical pause. A stationary alarm is retained in reduced-flash mode.
internal readonly record struct HazardLight(bool Alert,float Heat,float Lamp,float Arc,bool Branch)
{
    public static HazardLight Read(float time,int index,float hp,float fire,bool powered,bool missing,bool steady)
    {
        if (missing || hp <= 0) return default;
        float heat = Math.Clamp(fire,0,1);
        bool fault = powered && hp < .70f;
        if (!fault && heat <= 0 && hp >= .35f) return default;
        float t = time + (index % 11)*.17f;
        float lamp = steady ? .78f : .64f+.3f*MathF.Cos(t*MathF.Tau*.94f);
        float phase = t * 1.42f;
        int burst = (int)MathF.Floor(phase);
        float pulse = Math.Clamp((phase-burst)/.46f,0,1);
        float arc = !fault ? 0 : steady ? .24f :
            MathF.Max(0,MathF.Sin(MathF.PI*pulse))*(.76f+.24f*MathF.Cos(10*pulse));
        return new(true,heat,lamp,arc,!steady && (burst&1)!=0);
    }
}
