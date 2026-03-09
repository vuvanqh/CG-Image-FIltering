using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows;
using Task1.Core;
using System.Windows.Input;
using System.Windows.Media;

namespace Task1;

public partial class MainWindow
{
    private void KernelSizeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (KernelRowsCombo.SelectedItem is not ComboBoxItem r) return;
        if (KernelColsCombo.SelectedItem is not ComboBoxItem c) return;

        int rows = int.Parse(r.Content.ToString());
        int cols = int.Parse(c.Content.ToString());

        BuildKernelGrid(rows, cols);
    }

    private void BuildKernelGrid(int rows, int cols)
    {
        KernelGrid.Rows = rows;
        KernelGrid.Columns = cols;
        KernelGrid.Children.Clear();

        for (int i = 0; i < rows * cols; i++)
        {
            TextBox tb = new TextBox
            {
                Text = "0",
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };

            tb.Tag = i;
            tb.MouseDoubleClick += KernelCell_Click;

            KernelGrid.Children.Add(tb);
        }

        int centerIndex = (rows / 2) * cols + (cols / 2);

        ((TextBox)KernelGrid.Children[centerIndex]).Background = Brushes.Gray;

        _anchorX = cols / 2;
        _anchorY = rows / 2;
    }
    private void ApplyConvolution_Click(object sender, RoutedEventArgs e)
    {
        ApplyConvolutionFilter();
    }

    private void ApplyConvolutionFilter()
    {
        if (_stack.Count == 0)
            return;

        double[,] kernel = ReadKernelFromGrid();

        double? divisor = null;

        if (!AutoDivisorCheck.IsChecked.Value)
        {
            if (double.TryParse(DivisorBox.Text, out double d))
                divisor = d;
        }
        double offset = 0;
        double.TryParse(OffsetBox.Text, out offset);

        WriteableBitmap result =
            ConvolutionFilters.ApplyConvolution(
                _stack.Peek().ConvBase,
                kernel,
                divisor,
                offset,
                _anchorX,
                _anchorY
            );

        _stack.Push(new StackState()
        {
            ConvBase = result
        });

        EditedImg.Source = result;
    }
    private void KernelSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_stack.Count == 0 || e.AddedItems.Count == 0)
            return;

        if (KernelSelector.SelectedItem is not ComboBoxItem item)
            return;

        string selected = item.Content.ToString();

        if (item.Tag is CustomKernel filter)
        {
            LoadKernelToGrid(ConvertTo2D(filter.Kernel));   

            _anchorX = filter.AnchorX;
            _anchorY = filter.AnchorY;

            OffsetBox.Text = filter.Offset.ToString();

            if (filter.Divisor != null)
            {
                AutoDivisorCheck.IsChecked = false;
                DivisorBox.Text = filter.Divisor.ToString();
            }
            else
            {
                AutoDivisorCheck.IsChecked = true;
            }

            SaveBtn.Visibility = Visibility.Visible;
            DeleteBtn.Visibility = Visibility.Visible;

            return;
        }

        switch (selected)
        {
            case "Box Blur":
                LoadPredefKernel(new double[,]
                {
                {1,1,1},
                {1,1,1},
                {1,1,1}
                });
                break;

            case "Gaussian Blur":
                LoadPredefKernel(new double[,]
                {
                {0,1,0},
                {1,4,1},
                {0,1,0}
                });
                break;

            case "Sharpen":
                LoadPredefKernel(new double[,]
                {
                {0,-1,0},
                {-1,5,-1},
                {0,-1,0}
                });
                break;

            case "Edge Detection":
                LoadPredefKernel(new double[,]
                {
                {-1,-1,-1},
                {-1,8,-1},
                {-1,-1,-1}
                });
                break;

            case "Emboss":
                LoadPredefKernel(new double[,]
                {
                {-1,-1,0},
                {-1,1,1},
                {0,1,1}
                });
                break;

            case "+Create Custom Filter":
                SaveBtn.Visibility = Visibility.Visible;
                DeleteBtn.Visibility = Visibility.Collapsed;
                KernelRowsCombo.IsEnabled = true;
                KernelColsCombo.IsEnabled = true;

                KernelRowsCombo.SelectedIndex = 1;
                KernelColsCombo.SelectedIndex = 1;
                BuildKernelGrid(3,3);                
                break;
        }
    }
    private void LoadPredefKernel(double[,] kernel)
    {
        LoadKernelToGrid(kernel);
        KernelRowsCombo.IsEnabled = false;
        KernelColsCombo.IsEnabled = false;
        SaveBtn.Visibility = Visibility.Visible;
        DeleteBtn.Visibility = Visibility.Collapsed;
        KernelRowsCombo.SelectedIndex = 1; // 3
        KernelColsCombo.SelectedIndex = 1;
    }
    private void LoadKernelToGrid(double[,] kernel)
    {
        int rows = kernel.GetLength(0);
        int cols = kernel.GetLength(1);

        BuildKernelGrid(rows, cols);

        int index = 0;

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                TextBox tb = (TextBox)KernelGrid.Children[index];
                tb.Text = kernel[y, x].ToString();
                index++;
            }
        }
    }

    private double[,] ReadKernelFromGrid()
    {
        int rows = KernelGrid.Rows;
        int cols = KernelGrid.Columns;

        double[,] kernel = new double[rows, cols];

        int index = 0;

        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                TextBox tb = (TextBox)KernelGrid.Children[index];

                if (!double.TryParse(tb.Text, out double value))
                    value = 0;

                kernel[y, x] = value;

                index++;
            }
        }

        return kernel;
    }
    private void PreviewKernel_Click(object sender, RoutedEventArgs e)
    {
        Keyboard.ClearFocus();
        if (_stack.Count == 0)
            return;

        double[,] kernel = ReadKernelFromGrid();

        double? divisor = null;

        if (!AutoDivisorCheck.IsChecked.Value)
        {
            if (double.TryParse(DivisorBox.Text, out double d))
                divisor = d;
        }

        double offset = 0;
        double.TryParse(OffsetBox.Text, out offset);

         _preview =
            ConvolutionFilters.ApplyConvolution(
                _stack.Peek().ConvBase,
                kernel,
                divisor,
                offset,
                _anchorX,
                _anchorY
            );

        EditedImg.Source = _preview;
    }

    private void KernelCell_Click(object sender, MouseButtonEventArgs e)
    {

        if (sender is TextBox tb)
        {

            int index = (int)tb.Tag;

            int rows = KernelGrid.Rows;
            int cols = KernelGrid.Columns;

            _anchorY = index / cols;
            _anchorX = index % cols;

            foreach (TextBox cell in KernelGrid.Children)
                cell.Background = Brushes.White;

            tb.Background = Brushes.Gray;
        }
    }
    private void CancelKernelPreview_Click(object sender, RoutedEventArgs e)
    {
        if (_stack.Count == 0) return;

        EditedImg.Source = _stack.Peek().ConvBase;
    }
}
