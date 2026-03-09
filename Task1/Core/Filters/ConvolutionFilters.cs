using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Task1.Core;

public class ConvolutionFilters
{
    public List<double[,]> CustomConvolutions = new List<double[,]>();
 
    //public WriteableBitmap ApplyBoxBlur(WriteableBitmap old)
    //{
    //    double[,] kernel = new double[,]
    //    {
    //        { 1,1,1},
    //        {1,1,1 },
    //        {1,1,1 }
    //    };
    //    return ApplyConvolution(old, kernel);
    //}
    //public WriteableBitmap ApplyGaussianSmoothing(WriteableBitmap old)
    //{
    //    double[,] kernel = new double[,]
    //    {
    //        { 0,1,0},
    //        {1,4,1 },
    //        {0,1,0 }
    //    };
    //    return ApplyConvolution(old, kernel);
    //}
    //public WriteableBitmap ApplySharpness(WriteableBitmap old)
    //{
    //    double[,] kernel = new double[,]
    //    {
    //        { 0,-1,0},
    //        {-1,5,-1 },
    //        {0,-1,0 }
    //    };
    //    return ApplyConvolution(old, kernel);
    //}
    //public WriteableBitmap ApplyEdgeDetection(WriteableBitmap old)
    //{
    //    double[,] kernel = new double[,]
    //    {
    //        { -1,-1,-1},
    //        {-1,8,-1 },
    //        {-1,-1,-1 }
    //    };
    //    return ApplyConvolution(old, kernel);
    //}
    //public WriteableBitmap ApplyEmboss(WriteableBitmap old)
    //{
    //    double[,] kernel = new double[,]
    //    {
    //        { -1,-1,0},
    //        {-1,1,1 },
    //        {0,1,1 }
    //    };
    //    return ApplyConvolution(old, kernel);
    //}
    public static WriteableBitmap ApplyConvolution(WriteableBitmap old, double[,] kernel, double? divisor = null, double offset = 0, int anchorX = -1, int anchorY = -1)
    {
        double d = divisor!=null? divisor.Value : GetMatrixSum(kernel);
        if (d == 0) d = 1;

        //double[,] normalizedKernel = Normalize(kernel, d);

        int width = old.PixelWidth;
        int height = old.PixelHeight;
        int stride = old.BackBufferStride;

        byte[] pixels = new byte[stride * height];
        byte[] output = new byte[stride * height];

        old.CopyPixels(pixels, stride, 0);

        int rows = kernel.GetLength(0);
        int cols = kernel.GetLength(1);

        if (anchorX < 0) anchorX = cols / 2;
        if (anchorY < 0) anchorY = rows / 2;

        int halfY = rows / 2;
        int halfX = cols / 2;

        for (int y = 0; y < height; y++)
        {
            for(int x = 0; x < width; x++)
            {
                double p1 = 0, p2 = 0, p3 = 0;
                for (int ky = 0; ky < rows; ky++)
                {
                    for(int kx = 0; kx < cols; kx++)
                    {
                        int px = Reflection(x + kx - anchorX, width);
                        int py = Reflection(y + ky - anchorY, height);

                        int idx = py * stride + px * 4;
                        double kval = kernel[ky, kx];
                        p1 += pixels[idx] * kval;
                        p2 += pixels[idx+1] * kval;
                        p3 += pixels[idx+2] * kval;
                    }
                }

                int out_idx = y*stride + x * 4;

                output[out_idx] = (byte)Adjust(p1/d, offset);
                output[out_idx+1] = (byte)Adjust(p2/d, offset);
                output[out_idx+2] = (byte)Adjust(p3/d, offset);
                output[out_idx+3] = pixels[out_idx+3];
            }
        }
        WriteableBitmap map = new WriteableBitmap(old);
        map.WritePixels(new Int32Rect(0, 0, width, height), output, stride, 0);
 
        return map;
     }


    private static int Reflection(int coord, int max)
    {
        if (coord < 0) return -coord;
        if (coord >= max) return 2 * max - coord - 2;
        return coord;
    }
    private static double Adjust(double val, double offset = 0)
    {
        val += offset;
        if (val > 255) val = 255;
        if (val < 0) val = 0;
        return val;
    }
    public static double GetMatrixSum(double[,] mat)
    {
        int rows = mat.GetLength(0);
        int cols = mat.GetLength(1);
        double sum = 0;
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                sum += mat[i, j];
            }
        }
        return sum;
    }
    private static double[,] Normalize(double[,] mat, double divisor)
    {
        int rows = mat.GetLength(0);
        int cols = mat.GetLength(1);
        double[,] kernelCopy = new double[rows, cols];
        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                kernelCopy[i,j] = mat[i, j]/=divisor;
            }
        }
        return kernelCopy;
    }
}
