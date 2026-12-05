using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Permastead.ViewModels.Views;

namespace Permastead.Views.Views;

public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);

        // DataContext is assigned by ViewLocator after construction. Guard against it
        // arriving before the named controls exist (e.g. if set from XAML during load).
        if (DataContext is not DashboardViewModel vm || MyChart is null || SuccessRate is null) return;

        // set the xaxis here, it does not work from XAML for some reason
        MyChart.XAxes = vm.XAxes;

        SuccessRate.Content = "Planting Success Rate: " +  vm.PlantingSuccessPercentage.ToString("N2") + "%";
    }

    private void SelectingItemsControl_OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        // refresh the display when the planting year has changed
        try
        {
            var vm = (DashboardViewModel)DataContext;
            vm.RefreshDataOnly();

            if (vm.PlantingYear == "ALL")
            {
                YearInReviewLabel.Content = "Overall Vision";
;            }
            else
            {
                YearInReviewLabel.Content = "Year In Review: " + vm.PlantingYear;
            }
            
            SuccessRate.Content = "Planting Success Rate: " +  vm.PlantingSuccessPercentage.ToString("N2") + "%";
            
        }
        catch (Exception exception)
        {
            Serilog.Log.Error(exception, "Unexpected error");
        }
    }
}