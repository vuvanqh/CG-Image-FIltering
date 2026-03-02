using Microsoft.Win32;
using System.IO;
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
    private ConvolutionFilters _convolutionFilters { get; set; } = new ConvolutionFilters();

    public MainWindow()
    {
        InitializeComponent();
    }

    private void KernelSizeCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (KernelGrid == null) return;

        if (KernelSizeCombo.SelectedItem is ComboBoxItem item && int.TryParse(item.Content.ToString(), out int size))     
            BuildKernelGrid(size);
        
    }

    private void BuildKernelGrid(int size)
    {
        KernelGrid.Rows = size;
        KernelGrid.Columns = size;
        KernelGrid.Children.Clear();

        for (int i = 0; i < size * size; i++)
        {
            TextBox tb = new TextBox
            {
                Text = "0",
                HorizontalContentAlignment = HorizontalAlignment.Center,
                VerticalContentAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
            };

            KernelGrid.Children.Add(tb);
        }
    }


    private void Invert_Click(object sender, RoutedEventArgs e)
    {
        if (_stack.Count == 0) return;
        FilterState filter = new FilterState() { IsInverted = true };
        WriteableBitmap map = FunctionFilters.ApplyFilter(_stack.Peek().ConvBase, filter);
        _stack.Push(new StackState()
        {
            ConvBase = map,
            FilterSettings = filter
        });
        UpdateImage();
    }

    private void Contrast_Click(object sender, RoutedEventArgs e)
    {
        _type = FunctionFilterType.Contrast;
        _preview = _stack.Peek().ConvBase;
        ShowSlider(_contrast);
    }

    private void Gamma_Click(object sender, RoutedEventArgs e)
    {
        _type = FunctionFilterType.Gamma;
        _preview = _stack.Peek().ConvBase;
        ShowSlider(_gamma);
    }

    private void Brightness_Click(object sender, RoutedEventArgs e) //store the filter values somewhere later
    {
        _type = FunctionFilterType.Brightness;
        _preview = _stack.Peek().ConvBase;
        ShowSlider(_brightness);
    }

    private void ShowSlider(double value)
    {
        SliderLabel.Content = _type.ToString();
        SliderLabel.Visibility = Visibility.Visible;
        FunctionalSlider.Visibility = Visibility.Visible;
        FunctionalSlider.Value = value;
        SliderCancel_Button.Visibility = Visibility.Visible;
        SliderApply_Button.Visibility = Visibility.Visible;

        //SlidebarVisibilityToggle.Visibility = Visibility.Visible;
    }
    private void DragWindow(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            this.DragMove();
    }

    private void Load_Click(object sender, RoutedEventArgs e)
    {
        LoadImage();
    }

    //
    private void SaveFile_Click(object sender, RoutedEventArgs e)
    {
        if (_stack.Count() == 0) return;

        var dialog = new SaveFileDialog();
        dialog.Title = "Select Directory";
        dialog.Filter = "Select Format|*.png;*.jpg;*.jpeg;*.bmp";
        dialog.FileName = "image";

        if (dialog.ShowDialog() == true)
        {            
            WriteableBitmap map = _stack.Peek().ConvBase;
            
            BitmapEncoder encoder;

            switch (Path.GetExtension(dialog.FileName).ToLower())
            {
                case "jpg":
                case "jpeg": encoder = new JpegBitmapEncoder(); break;
                case "bmp": encoder = new BmpBitmapEncoder(); break;
                default: encoder = new PngBitmapEncoder(); break;
            }

            encoder.Frames.Add(BitmapFrame.Create(map));
            using FileStream stream = new FileStream(dialog.FileName, FileMode.Create);
            encoder.Save(stream);
        }
    }

    private void LoadImage()
    {
        OpenFileDialog dialog = new OpenFileDialog();
        dialog.Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp";
        
        if (dialog.ShowDialog()==true)
        {
            BitmapImage img = new BitmapImage();
            img.BeginInit(); //apparently wpf being a stupid graphical env it is, would load the incorrect img? lol
            img.UriSource = new Uri(dialog.FileName);
            img.CacheOption = BitmapCacheOption.OnLoad; //no lazy loading
            img.EndInit();
         
            _redo.Clear();
            _stack.Clear();

            WriteableBitmap baseBitmap = new WriteableBitmap(img);

            _stack.Push(new StackState()
            {
                ConvBase = baseBitmap
            });

            //MessageBox.Show($"{_stack.Peek().ConvBase.PixelHeight}");

            OriginalImg.Source = img;
            EditedImg.Source = _stack.Peek().ConvBase;
        }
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


    private void UpdateImage()
    {
        EditedImg.Source = _stack.Peek().ConvBase;
        FilterState? settings = _stack.Peek().FilterSettings;
        if (settings == null) return;

        _gamma = settings.Gamma;
        _brightness = settings.Brightness;
        _contrast = settings.Contrast;
    }

    private void Recompute()
    {
        var state = _stack.Peek().FilterSettings!;
        var baseBitmap = _stack.Peek().ConvBase;

        var result = FunctionFilters.ApplyFilter(baseBitmap, state);

        _stack.Peek().ConvBase = result;
        EditedImg.Source = result;
    }


    //expensive computationally -> only on click?
    private async void FunctionalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_stack.Count() == 0 || _preview == null) return;

        if ((DateTime.Now - _lastUpdate).TotalMilliseconds < 40)
            return;

        _lastUpdate = DateTime.Now;

        FilterState state = FactorFilterSettings();

        state.Brightness = _brightness;
        state.Contrast = _contrast;
        state.Gamma = _gamma;

        WriteableBitmap map = FunctionFilters.ApplyFilter(_preview, state);
        EditedImg.Source = map;
        //_stack.Push(new StackState()
        //{
        //    ConvBase = new WriteableBitmap(curr!.ConvBase),
        //    FilterSettings = state
        //});
        //Recompute();
    }


    private void SaveFilterApplication_Click(object sender, RoutedEventArgs e)
    {
        FilterState settings = FactorFilterSettings();

        WriteableBitmap map = FunctionFilters.ApplyFilter(_stack.Peek().ConvBase, settings);

        _stack.Push(new StackState()
        {
            ConvBase = map,
            FilterSettings = settings
        });

        EditedImg.Source = map;
        HideSlider();
    }

    private void CancelFilterApplication_Click(object sender, RoutedEventArgs e)
    {
        EditedImg.Source = _stack.Peek().ConvBase;

        HideSlider();
    }

    private void ConvolutionFilter_Click(object sender, RoutedEventArgs e)
    {
        if (_stack.Count() == 0) return;

        WriteableBitmap curr = _stack.Peek().ConvBase;
        if (sender is Button button)
        {
            switch (button.Name) {
                case "Sharpen": curr = _convolutionFilters.ApplySharpness(curr); break;
                case "Emboss": curr = _convolutionFilters.ApplyEmboss(curr); break;
                case "BoxBlur": curr = _convolutionFilters.ApplyBoxBlur(curr); break;
                case "Gauss": curr = _convolutionFilters.ApplyGaussianSmoothing(curr); break;
                case "EdgeDetection": curr = _convolutionFilters.ApplyEdgeDetection(curr); break;
                default: return; //ADD CUSTOM
            }
        }

        _stack.Push(new StackState()
        {
            ConvBase = curr,
        });
        EditedImg.Source = curr;
    }

    private void HideSlider()
    {
        SliderLabel.Visibility = Visibility.Collapsed;
        FunctionalSlider.Visibility = Visibility.Collapsed;
        SliderCancel_Button.Visibility = Visibility.Collapsed;
        SliderApply_Button.Visibility = Visibility.Collapsed;
    }

    private void ApplyConvolutionFilter()
    {
       
    }

    private FilterState FactorFilterSettings()
    {
        StackState curr = _stack.Peek();
        FilterState state = new FilterState();
        switch (_type)
        {
            case FunctionFilterType.Brightness:
                {
                    _brightness = FunctionalSlider.Value;
                    break;
                }
            case FunctionFilterType.Contrast: _contrast = FunctionalSlider.Value; break;
            case FunctionFilterType.Gamma: _gamma = FunctionalSlider.Value; break;
        }

        state.Brightness = _brightness;
        state.Contrast = _contrast;
        state.Gamma = _gamma;

        return state;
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
}