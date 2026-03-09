using System.Windows.Media.Imaging;

namespace Task1.Core;

public class StackState
{
    public WriteableBitmap ConvBase { get; set; } = null!;
    public FilterState? FilterSettings { get; set; }
}
