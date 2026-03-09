namespace Task1.Core;

public class FilterState
{
    public bool IsInverted { get; set; } = false;
    public double Brightness { get; set; } = 0;
    public double Contrast { get; set; } = 0;
    public double Gamma { get; set; } = 0;

    public FilterState() : base() { }
    public FilterState(FilterState state)
    {
        IsInverted = state.IsInverted;
        Brightness = state.Brightness;
        Contrast = state.Contrast;
        Gamma = state.Gamma;
    }
}
