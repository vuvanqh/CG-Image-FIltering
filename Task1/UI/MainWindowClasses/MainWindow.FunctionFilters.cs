using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows;
using Task1.Core.Services;
using Task1.Core;

namespace Task1;

public partial class MainWindow
{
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
    private void FunctionalSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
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
    private void HideSlider()
    {
        SliderLabel.Visibility = Visibility.Collapsed;
        FunctionalSlider.Visibility = Visibility.Collapsed;
        SliderCancel_Button.Visibility = Visibility.Collapsed;
        SliderApply_Button.Visibility = Visibility.Collapsed;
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
}