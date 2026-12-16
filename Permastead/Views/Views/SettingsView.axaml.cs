using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Permastead.ViewModels.Views;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using Ursa.Controls;
using Image = SixLabors.ImageSharp.Image;

namespace Permastead.Views.Views;

public partial class SettingsView : UserControl
{
    private SettingsViewModel? _viewModel;
    
    public SettingsView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
    
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (DataContext is not SettingsViewModel vm) return;
        _viewModel = vm;
        _viewModel.ToastManager = new WindowToastManager(TopLevel.GetTopLevel(this)) { MaxItems = 3 };
    }
    
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _viewModel?.ToastManager?.Uninstall();
    }

    private async void Location_Button_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not SettingsViewModel vm) return;

        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null) return;

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open Permastead Database File",
                AllowMultiple = false
            });

            if (files.Count == 0) return;

            // TryGetLocalPath gives a real file-system path. Path.AbsolutePath is a URI path: it
            // percent-encodes spaces and starts with "/C:/" on Windows, so the file looks missing.
            var databaseFile = files[0].TryGetLocalPath();

            if (databaseFile is not null && File.Exists(databaseFile))
            {
                vm.DatabaseLocation = databaseFile;
            }
            else
            {
                Serilog.Log.Warning("Selected database is not a local file: {Uri}", files[0].Path);
                vm.DatabaseLocation = Services.SettingsService.GetLocalDatabaseSource();
            }
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Unable to select the database file");
            vm.DatabaseLocation = Services.SettingsService.GetLocalDatabaseSource();
        }
    }

    private async void MenuItemAddImage_OnClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            var topLevel = TopLevel.GetTopLevel(this);
            if (topLevel is null || DataContext is not SettingsViewModel vm) return;

            var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open Property Image File",
                SuggestedFileName = "*.jpg",
                AllowMultiple = false
            });

            if (files.Count == 0) return;

            // See Location_Button_OnClick: Path.AbsolutePath is not a usable file path.
            var sourceFile = files[0].TryGetLocalPath();
            if (sourceFile is null || !File.Exists(sourceFile))
            {
                Serilog.Log.Warning("Selected property image is not a local file: {Uri}", files[0].Path);
                return;
            }

            using var image = Image.Load(sourceFile);
            image.Mutate(x => x.Resize(1024, 1024));

            // save the file into the config area; the folder may not exist yet on a fresh install
            Directory.CreateDirectory(DataAccess.AppPaths.PropertyImagesFolder);
            var newLocation = DataAccess.AppPaths.GetPropertyImageFile(vm.HomesteadName);
            await image.SaveAsPngAsync(newLocation);

            await using (var stream = File.OpenRead(newLocation))
            {
                vm.PropertyPicture = new Bitmap(stream);
            }

            vm.ToastManager?.Show(new Toast("Image has been added for " + vm.HomesteadName + "."));
        }
        catch (Exception exception)
        {
            Serilog.Log.Error(exception, "Unable to add the property image");
        }
    }

    private void MenuItemRemoveImage_OnClick(object? sender, RoutedEventArgs e)
    {
        var newLocation = string.Empty;
        
        try
        {
            //check to see if the file exists before removing it
            var vm = (SettingsViewModel)DataContext;
            var userFolder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var isWindows = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

            if (isWindows)
            {
                newLocation = userFolder + @"\.config\permastead\images\properties\" + vm.HomesteadName + ".png";
            }
            else
            {
                newLocation = userFolder + @"/.config/permastead/images/properties/" + vm.HomesteadName + ".png";
            }
            
            FileInfo fi = new FileInfo(newLocation);
            if (fi.Exists)
            {
                fi.Delete();
                vm.ToastManager?.Show(new Toast("Image has been removed for " + vm.HomesteadName + "."));
            }
        
        }
        catch (Exception exception)
        {
            Serilog.Log.Error(exception, "Unexpected error");
        }
    }
}