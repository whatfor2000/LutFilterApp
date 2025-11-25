using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using LutFilterApp.Models;
using LutFilterApp.Services;

namespace LutFilterApp
{
    public partial class MainWindow : Window
    {
        private BitmapSource _originalBitmap;
        private WriteableBitmap _processedBitmap;
        private ImageProcessor _imageProcessor;
        
        public ObservableCollection<LutViewModel> LutItems { get; set; }

        public MainWindow()
        {
            InitializeComponent();
            _imageProcessor = new ImageProcessor();
            LutItems = new ObservableCollection<LutViewModel>();
            LutList.ItemsSource = LutItems;
        }

        private void BtnLoadImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp";
            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(openFileDialog.FileName);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();

                    _originalBitmap = bitmap;
                    OriginalImage.Source = _originalBitmap;
                    StatusText.Text = "Image loaded.";
                    
                    _processedBitmap = null;
                    ProcessedImage.Source = null;
                    BtnSave.IsEnabled = false;

                    // Regenerate thumbnails if LUTs are present
                    if (LutItems.Count > 0)
                    {
                        RegenerateThumbnails();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnLoadLut_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Cube LUT|*.cube";
            openFileDialog.Multiselect = true;

            if (openFileDialog.ShowDialog() == true)
            {
                StatusText.Text = "Loading LUTs...";
                BtnLoadLut.IsEnabled = false;

                try
                {
                    foreach (var file in openFileDialog.FileNames)
                    {
                        var parser = new LutParser();
                        parser.Parse(file);
                        
                        var vm = new LutViewModel
                        {
                            Name = Path.GetFileNameWithoutExtension(file),
                            Parser = parser
                        };

                        if (_originalBitmap != null)
                        {
                            vm.PreviewImage = await GenerateThumbnail(_originalBitmap, parser);
                        }

                        LutItems.Add(vm);
                    }
                    StatusText.Text = $"{openFileDialog.FileNames.Length} LUTs loaded.";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error loading LUTs: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    BtnLoadLut.IsEnabled = true;
                }
            }
        }

        private async void RegenerateThumbnails()
        {
            if (_originalBitmap == null) return;
            
            StatusText.Text = "Generating thumbnails...";
            foreach (var item in LutItems)
            {
                item.PreviewImage = await GenerateThumbnail(_originalBitmap, item.Parser);
            }
            // Refresh list binding if needed, but ObservableCollection + PropertyChanged (if implemented) handles it.
            // Since LutViewModel doesn't implement INotifyPropertyChanged, we might need to force refresh or re-add.
            // Simpler: Just re-assign ItemsSource or use a fresh collection? 
            // Better: Implement INPC in ViewModel or just rely on the fact that we set the property. 
            // Actually, without INPC, the UI won't update if we just set the property.
            // Let's hack it by removing and re-adding or just creating a new list for now.
            // Or better, make LutViewModel simple and just re-create the collection.
            
            var newItems = new ObservableCollection<LutViewModel>(LutItems);
            LutList.ItemsSource = null;
            LutList.ItemsSource = LutItems; 
            StatusText.Text = "Thumbnails generated.";
        }

        private Task<System.Windows.Media.ImageSource> GenerateThumbnail(BitmapSource original, LutParser parser)
        {
            return Task.Run(() =>
            {
                // Create small thumbnail
                var thumb = new TransformedBitmap(original, new System.Windows.Media.ScaleTransform(150.0 / original.PixelWidth, 150.0 / original.PixelHeight));
                thumb.Freeze();

                var processed = _imageProcessor.ApplyLut(thumb, parser);
                processed.Freeze();
                return (System.Windows.Media.ImageSource)processed;
            });
        }

        private async void LutList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (LutList.SelectedItem is LutViewModel selectedLut && _originalBitmap != null)
            {
                StatusText.Text = $"Applying {selectedLut.Name}...";
                BtnLoadImage.IsEnabled = false;
                LutList.IsEnabled = false;

                try
                {
                    _processedBitmap = await Task.Run(() => 
                    {
                        var res = _imageProcessor.ApplyLut(_originalBitmap, selectedLut.Parser);
                        res.Freeze();
                        return res;
                    });

                    ProcessedImage.Source = _processedBitmap;
                    BtnSave.IsEnabled = true;
                    StatusText.Text = $"Applied {selectedLut.Name}.";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error applying LUT: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    BtnLoadImage.IsEnabled = true;
                    LutList.IsEnabled = true;
                }
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (_processedBitmap == null) return;

            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "PNG Image|*.png|JPEG Image|*.jpg";
            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    BitmapEncoder encoder;
                    if (saveFileDialog.FileName.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                        encoder = new JpegBitmapEncoder();
                    else
                        encoder = new PngBitmapEncoder();

                    encoder.Frames.Add(BitmapFrame.Create(_processedBitmap));

                    using (var stream = new FileStream(saveFileDialog.FileName, FileMode.Create))
                    {
                        encoder.Save(stream);
                    }
                    StatusText.Text = "Image saved.";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error saving image: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
    }
}
