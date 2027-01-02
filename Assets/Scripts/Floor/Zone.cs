/// <summary>A vertical strip of the floor. The director's density cap is applied per zone.</summary>
public class Zone
{
    public int Index;
    /// <summary>Inclusive cell column range.</summary>
    public int MinX, MaxX;
    public int Density;
}
