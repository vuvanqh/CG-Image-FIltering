using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Task1.Core;
using Task1.Core.Services;

namespace Task1;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
/// 


public enum FunctionFilterType
{
    Gamma, 
    Brightness,
    Contrast
}
public partial class MainWindow : Window
{
    private WriteableBitmap? _preview;
    private Stack<StackState> _stack { get; set; } = new Stack<StackState>();
    private Stack<StackState> _redo { get; set; } = new Stack<StackState>();
    private FunctionFilterType _type { get; set; } 
    private double _gamma { get; set; } = 0;
    private double _brightness { get; set; } = 0;
    private double _contrast { get; set; } = 0;
    private DateTime _lastUpdate = DateTime.MinValue;

    private int _anchorX = -1;
    private int _anchorY = -1;
    private List<CustomKernel> _customKernels = new List<CustomKernel>();


    public MainWindow()
    {
        InitializeComponent();
        BuildKernelGrid(3, 3);
        PopulateKernelDropdown();
    }

    public void Redo_Click(object sender, RoutedEventArgs e)
    {
        if (_redo.Count == 0) return;

        _stack.Push(_redo.Pop());

        if (_stack.Peek().FilterSettings == null) return;
        
        Recompute();
    }

    public void Undo_Click(object sender, RoutedEventArgs e)
    {
        if (_stack.Count == 0) return;

        _redo.Push(_stack.Pop());

        if (_redo.Peek().FilterSettings == null) return;

        Recompute();
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        _redo.Clear();
        _stack.Clear();
        if (OriginalImg.Source is BitmapSource source)
        {
            _stack.Push(new StackState()
            {
                ConvBase = new WriteableBitmap(source)
            });

            EditedImg.Source = _stack.Peek().ConvBase;
        }
    }

    private void AutoDivisorCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (DivisorBox == null) return;

        DivisorBox.IsEnabled = !(AutoDivisorCheck.IsChecked ?? true);
    }
    private void PopulateKernelDropdown()
    {
        KernelSelector.Items.Clear();

        KernelSelector.Items.Add(new ComboBoxItem { Content = "Box Blur" });
        KernelSelector.Items.Add(new ComboBoxItem { Content = "Gaussian Blur" });
        KernelSelector.Items.Add(new ComboBoxItem { Content = "Sharpen" });
        KernelSelector.Items.Add(new ComboBoxItem { Content = "Edge Detection" });
        KernelSelector.Items.Add(new ComboBoxItem { Content = "Emboss" });

        KernelSelector.Items.Add(new Separator());

        foreach (var filter in _customKernels)
        {
            KernelSelector.Items.Add(new ComboBoxItem
            {
                Content = filter.Name,
                Tag = filter
            });
        }

        KernelSelector.Items.Add(new Separator());

        KernelSelector.Items.Add(new ComboBoxItem
        {
            Content = "+Create Custom Filter"
        });
    }

    private void SaveKernel_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog();
        dialog.Title = "Save Kernel";
        dialog.Filter = "Kernel JSON|*.json";
        dialog.FileName = "kernel";

        if (dialog.ShowDialog() != true)
            return;

        var kernel = ReadKernelFromGrid();

        double offset = 0;
        double.TryParse(OffsetBox.Text, out offset);

        double? divisor = null;
        if (!AutoDivisorCheck.IsChecked.Value)
            if (double.TryParse(DivisorBox.Text, out double d))
                divisor = d;

        var filter = new CustomKernel
        {
            Name = Path.GetFileNameWithoutExtension(dialog.FileName),
            Kernel = ConvertToJagged(kernel),
            Offset = offset,
            AnchorX = _anchorX,
            AnchorY = _anchorY,
            Divisor = divisor
        };

        string json = JsonSerializer.Serialize(filter,
            new JsonSerializerOptions { WriteIndented = true });

        File.WriteAllText(dialog.FileName, json);

        _customKernels.Add(filter);
        PopulateKernelDropdown();
    }

    private void LoadKernel_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog();
        dialog.Title = "Load Kernel";
        dialog.Filter = "Kernel JSON|*.json";

        if (dialog.ShowDialog() != true)
            return;

        string json = File.ReadAllText(dialog.FileName);

        CustomKernel? filter = JsonSerializer.Deserialize<CustomKernel>(json);

        if (filter == null)
            return;

        _customKernels.Add(filter);

        PopulateKernelDropdown();
    }
    private double[][] ConvertToJagged(double[,] array)
    {
        int rows = array.GetLength(0);
        int cols = array.GetLength(1);

        double[][] jagged = new double[rows][];

        for (int i = 0; i < rows; i++)
        {
            jagged[i] = new double[cols];

            for (int j = 0; j < cols; j++)
            {
                jagged[i][j] = array[i, j];
            }
        }

        return jagged;
    }
    private double[,] ConvertTo2D(double[][] jagged)
    {
        int rows = jagged.Length;
        int cols = jagged[0].Length;

        double[,] result = new double[rows, cols];

        for (int i = 0; i < rows; i++)
        {
            for (int j = 0; j < cols; j++)
            {
                result[i, j] = jagged[i][j];
            }
        }

        return result;
    }
}