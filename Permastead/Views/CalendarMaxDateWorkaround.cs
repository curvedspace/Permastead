using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Permastead.Views;

/// <summary>
/// Keeps calendars from crashing on December 9999, the month of the "no end date" default
/// (<see cref="DateTime.MaxValue"/>). Avalonia computes week numbers for every month it draws, even when
/// they are hidden, and for that month the calculation runs past the last date .NET supports and throws.
/// </summary>
public static class CalendarMaxDateWorkaround
{
    /// <summary>
    /// Applies the workaround to every calendar in the app. Call once at startup.
    /// </summary>
    public static void Register()
    {
        // The first draw happens while the template is being applied, before the week number labels can be
        // removed, so a picker must not open on that month. Today is also a more useful place to start
        // choosing an end date. Only the displayed month changes; the selected date is left alone.
        CalendarDatePicker.DisplayDateProperty.Changed.AddClassHandler<CalendarDatePicker>((picker, _) =>
        {
            if (!picker.IsDropDownOpen && IsLastSupportedMonth(picker.DisplayDate))
                picker.SetCurrentValue(CalendarDatePicker.DisplayDateProperty, DateTime.Today);
        });

        // The app never shows week numbers. Without the labels Avalonia skips the calculation, so the user
        // can still reach December 9999 from within an open calendar.
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<CalendarItem>((_, e) =>
            e.NameScope.Find<Grid>("PART_ElementWeekNumberLabels")?.Children.Clear());
    }

    private static bool IsLastSupportedMonth(DateTime date) =>
        date.Year == DateTime.MaxValue.Year && date.Month == DateTime.MaxValue.Month;
}
