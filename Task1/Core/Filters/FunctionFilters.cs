using System.Windows;
using System.Windows.Media.Imaging;

namespace Task1.Core.Services;

public static class FunctionFilters
{
    public static void Invert(byte[] pixels)
    {
        LoopPixels((byte pixel, double value) => (value - pixel), pixels, 255);
    }

    public static void AdjustBrightness(byte[] pixels, double value)
    {
        if (value == 0) return;

        LoopPixels((byte pixel, double value) => Adjust(pixel + value), pixels, value);
    }
     
    public static void ApplyContrast(byte[] pixels, double value)
    {
        if (value == 0) return;

        LoopPixels((byte pixel,double value) => CalculateContrast(pixel,value), pixels, value);
    }

    public static void ApplyGamma(byte[] pixels, double gamma)
    {
        if (gamma == 1 || gamma <= 0) return;

        LoopPixels((byte pixel, double value) => CalculateGamma(pixel, 1 / gamma), pixels, gamma);
    }

    public static WriteableBitmap ApplyFilter(WriteableBitmap old, FilterState settings)
    {
        WriteableBitmap bitmap = new WriteableBitmap(old);

        int stride = bitmap.BackBufferStride;
        byte[] pixels = new byte[stride * bitmap.PixelHeight];

        bitmap.CopyPixels(pixels, stride, 0);

        if (settings.IsInverted)
            Invert(pixels);

        ApplyGamma(pixels, settings.Gamma);
        AdjustBrightness(pixels, settings.Brightness);
        ApplyContrast(pixels, settings.Contrast);

        bitmap.WritePixels(new Int32Rect(0, 0, bitmap.PixelWidth, bitmap.PixelHeight), pixels, stride, 0);
        return bitmap;
    }

    private static void LoopPixels(Func<byte,double,double> func, byte[] pixels, double value)
    {
        for (int i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = (byte)(func(pixels[i], value));
            pixels[i + 1] = (byte)(func(pixels[i + 1], value));
            pixels[i + 2] = (byte)(func(pixels[i + 2], value));
        }
    }
    private static double Adjust(double val, int offset = 0)
    {
        val += offset;
        if (val > 255) val = 255;
        if (val < 0) val = 0;
        return val;
    }

    private static double CalculateContrast(double pixel, double value)
    {
        double factor = (259 * (value + 255)) / (255 * (259 - value));
        return Adjust(factor * (pixel - 128) + 128);
    }
    private static double CalculateGamma(double pixel, double gamma) => (255 * Math.Pow(pixel / 255.0, gamma));
}

