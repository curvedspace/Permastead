using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Models;
using Permastead.ViewModels.Views;
using Serilog;
using Services;

namespace Permastead.ViewModels.Dialogs;

public partial class LocationWindowViewModel : ViewModelBase
{
    
    [ObservableProperty] 
    private GardenBed _bed;
    
    [ObservableProperty]
    private ObservableCollection<GardenBedType> _bedTypes = new ObservableCollection<GardenBedType>();
    
    private PlantingsViewModel _controlViewModel { get; set;  } = new PlantingsViewModel();


    public LocationWindowViewModel(GardenBed bed, PlantingsViewModel obsVm) : this()
    {
        _bed = bed;
        _controlViewModel = obsVm;
        
        if (_bed.GardenBedTypeId != 0 && _bedTypes.Count > 0) _bed.Type = _bedTypes.First(x => x.Id == _bed.Type.Id);
    }
    
    public LocationWindowViewModel()
    {
        _bed = new GardenBed();
        _bedTypes = new ObservableCollection<GardenBedType>(Services.PlantingsService.GetGardenBedTypes(AppSession.ServiceMode));
    }

    // The method that will be executed when the command is invoked
    public void SaveRecord()
    {
        bool rtnValue;
        
        if (_bed != null && _bed.Id == 0 && !string.IsNullOrEmpty(_bed.Description))
        {
        
            _bed.CreationDate = DateTime.Now;

            rtnValue = Services.PlantingsService.CommitGardenBed(AppSession.ServiceMode, _bed);
            
            Log.Logger.Information("Planting Location: " + _bed.Description + " saved: " + rtnValue);
        
        }
        else
        {
            // only existing locations are updated; a new location without a description is not saved
            rtnValue = _bed != null && _bed.Id > 0 &&
                       Services.PlantingsService.CommitGardenBed(AppSession.ServiceMode, _bed);
        }
    }
}