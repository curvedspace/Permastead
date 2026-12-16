using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml.Schema;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Common;
using Models;
using Permastead.ViewModels.Dialogs;
using Permastead.ViewModels.Views;
using Permastead.Views.Dialogs;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using Ursa.Controls;
using Image = SixLabors.ImageSharp.Image;

namespace Permastead.Views.Views;

public partial class PlantsView : UserControl
{
    private PlantsViewModel? _viewModel;
    
    public PlantsView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (DataContext is not PlantsViewModel vm) return;
        _viewModel = vm;
        _viewModel.ToastManager = new WindowToastManager(TopLevel.GetTopLevel(this)) { MaxItems = 3 };
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _viewModel?.ToastManager?.Uninstall();
    }
    
    private void Add_OnTapped(object? sender, TappedEventArgs e)
    {
        // add a new plant via a dialog
        try
        {
            PlantsViewModel plantVm  = (PlantsViewModel)DataContext;
            
            var plantWindow = new PlantWindow();
            var vm = new PlantWindowViewModel();
            
            vm.ToastManager = _viewModel?.ToastManager;
            
            plantWindow.DataContext = vm;
            
            plantWindow.Topmost = true;
            plantWindow.Width = 900;
            plantWindow.Height = 700;
            plantWindow.Opacity = 0.95;
            plantWindow.Title = "New Plant";
            plantWindow.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                
            plantWindow.Show();

        }
        catch (Exception exception)
        {
            Serilog.Log.Error(exception, "Unexpected error");
        }
    }

    private void PlantsList_OnTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            var currentItem = sender as ListBox;
            var current = currentItem.SelectedValue as Plant;
           
            var vm = (PlantsViewModel)DataContext;
            vm.CurrentPlant = current;
            vm.GetMetaData();
        }
        catch (Exception exception)
        {
            Serilog.Log.Error(exception, "Unexpected error");
        }
    }

    private void SaveButton_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            //check for a new tag to be added in the search text
            var newTag = Tags.SearchText;
            if (!string.IsNullOrEmpty(newTag))
            {
                // if there is a new tag to be added, add it to selected items before saving
                var newTagModel = new TagData() { TagText =  newTag }; 
            
                // check to see if the newtag is the search text from the last selected item - if so, do not add it again
                // only add if it a truly new tag
                var si = Tags.SelectedItems;

                if (si.Count > 0)
                {
                    var lastTag = (TagData)si[Tags.SelectedItems.Count-1];
            
                    if  (!lastTag.TagText.Contains(newTagModel.TagText, StringComparison.InvariantCultureIgnoreCase))
                        Tags.SelectedItems.Add(newTagModel);
                }
                else
                {
                    Tags.SelectedItems.Add(newTagModel);
                }
                
            }
            // //check for a new tag to be added in the search text
            // var newTag = Tags.SearchText;
            //
            // if (newTag != "")
            // {
            //     // if there is a new tag to be added, add it to selected items before saving
            //     var newTagModel = new TagData() { TagText =  newTag };
            //     Tags.SelectedItems.Add(newTagModel);
            //     
            // }
            
            _viewModel.SavePlant();
            
            Tags.Text = "";
            
            _viewModel?.ToastManager.Show(new Toast("Plant record (" + _viewModel.CurrentPlant.Description + ") has been updated."));
            
        }
        catch (Exception exception)
        {
            Serilog.Log.Error(exception, "Unexpected error");
        }
    }

    private void SearchBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        // if the key is return, do a search and filter the grid data
        if (e.Key == Key.Return)
        {
            var textValue = SearchBox.Text;
            var vm = (PlantsViewModel)this.DataContext;

            if (vm != null)
            {
                vm.RefreshDataOnly(textValue);
            }
        }

        if (e.Key == Key.Escape)
        {
            var vm = (PlantsViewModel)this.DataContext;

            if (vm != null)
            {
                vm.SearchText = "";
                vm.RefreshDataOnly(vm.SearchText);
            }
        }
    }

    private void TextBox_OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        
    }

    private async void MenuItemAddImage_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null || DataContext is not PlantsViewModel vm) return;

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open Image File",
                SuggestedFileName = "*.jpg",
                AllowMultiple = false
            });

            if (files.Count == 0) return;

            // TryGetLocalPath gives a real file-system path. Path.AbsolutePath is a URI path: it
            // percent-encodes spaces and starts with "/C:/" on Windows, so the file can't be opened.
            var sourceFile = files[0].TryGetLocalPath();
            if (sourceFile is null || !File.Exists(sourceFile))
            {
                Serilog.Log.Warning("Selected plant image is not a local file: {Uri}", files[0].Path);
                return;
            }

            using var image = Image.Load(sourceFile);
            var isWindows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
            image.Mutate(x => x.Resize(isWindows ? 400 : 300, isWindows ? 300 : 400)); // 4x3 on Windows, 3x4 elsewhere

            // save the file into the config area
            Directory.CreateDirectory(DataAccess.AppPaths.PlantImagesFolder);
            var newLocation = DataAccess.AppPaths.GetPlantImageFile(vm.CurrentPlant.Id);
            await image.SaveAsPngAsync(newLocation);

            await using (var stream = File.OpenRead(newLocation))
            {
                vm.Picture = new Bitmap(stream);
            }

            vm.ToastManager?.Show(new Toast("Image has been added for " + vm.CurrentPlant.Description + "."));
            vm.CheckImageCoverage();
        }
        catch (Exception exception)
        {
            Serilog.Log.Error(exception, "Unable to add the plant image");
        }
    }

    private void MenuItemRemoveImage_OnClick(object? sender, RoutedEventArgs e)
    {
        var newLocation = string.Empty;
        
        try
        {
            //check to see if the file exists before removing it
            var vm = (PlantsViewModel)DataContext;
            var userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var isWindows = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

            if (isWindows)
            {
                newLocation = userFolder + @"\.config\permastead\images\plants\" + vm.CurrentPlant.Id + ".png";
            }
            else
            {
                newLocation = userFolder + @"/.config/permastead/images/plants/" + vm.CurrentPlant.Id + ".png";
            }
            
            FileInfo fi = new FileInfo(newLocation);
            if (fi.Exists)
            {
                fi.Delete();
                vm.GetMetaData();
                vm.ToastManager?.Show(new Toast("Image has been removed for " + vm.CurrentPlant.Description + "."));
            }
        
        }
        catch (Exception exception)
        {
            Serilog.Log.Error(exception, "Unexpected error");
        }
    }
    
}