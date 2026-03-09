using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Task1.Core;

namespace Task1;

public partial class MainWindow
{
    private void Load_Click(object sender, RoutedEventArgs e)
    {
        LoadImage();
    }

    private void SaveFile_Click(object sender, RoutedEventArgs e)
    {
        if (_stack.Count == 0) return;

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

        if (dialog.ShowDialog() == true)
        {
            BitmapImage img = new BitmapImage();

            img.BeginInit();
            img.UriSource = new Uri(dialog.FileName);
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.EndInit();

            _redo.Clear();
            _stack.Clear();

            WriteableBitmap baseBitmap = new WriteableBitmap(img);

            _stack.Push(new StackState()
            {
                ConvBase = baseBitmap
            });

            OriginalImg.Source = img;
            EditedImg.Source = baseBitmap;
        }
    }
}