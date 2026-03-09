using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace Task1.Core;

public class CustomKernel
{
    public string Name { get; set; } = null!;

    public double[][] Kernel { get; set; } = null!;

    public double? Divisor { get; set; }

    public double Offset { get; set; }

    public int AnchorX { get; set; }

    public int AnchorY { get; set; }
}

