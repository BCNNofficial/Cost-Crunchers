using System.ComponentModel;
using System.Dynamic;
using System.Runtime.CompilerServices;
using cost_crunchers.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using Avalonia.Media;
using Avalonia;
using Avalonia.Controls;

namespace cost_crunchers.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    /// <summary> Controls whether or not Pane in Splitview (the sidebar) is open or not, with true
    /// meaning it is open. Open by default when loading the program.</summary>
    [ObservableProperty]
    private bool _isPaneOpen = true;

    /// <summary>
    /// An object variable to hold the class which contains all the variables and methods used in a page.
    /// So whatever is loaded for this variable is essentially the page it is in for the Content part of Splitview.
    /// </summary>
    [ObservableProperty]
    private ViewModelBase _currentPage = new HomePageViewModel();

    /// <summary> The selected item in the Pane part of Splitview. Holds label and icon data
    /// used to determine which page is currently selected and should be loaded in the Pane.</summary>
    [ObservableProperty]
    private ListItemTemplate? _selectedListItem;

    /// <summary>
    /// This is an existing method that we are overwriting. We are overwriting it because the original
    /// method is called every time a different item is selected in the Pane view of SplitView, and
    /// we want to trigger this code instead when an item is changed
    /// </summary>
    /// <param name="value">The new ListItemTemplate selected from the sidebar.</param>
    partial void OnSelectedListItemChanged(ListItemTemplate? value)
    {
        if (value is null) return;
        var instance = Activator.CreateInstance(value.ModelType);
        if (instance is null) return;
        CurrentPage = (ViewModelBase)instance;
        //essentially, uses the variable ModelType to determine which page we should be on and
        //loads that into our CurrentPage variable for determinin what to load into content
    }

    /// <summary> This is VERY IMPORTANT. Our list of objects that appear in the Pane end of Splitview. If we
    /// add a new page to our program, we need to add another object in our list. </summary>
    public ObservableCollection<ListItemTemplate> Items { get; } = new()
    {
        new ListItemTemplate(typeof(HomePageViewModel), "HomeRegular"),
        new ListItemTemplate(typeof(InputPageViewModel), "DataBarVerticalAddRegular"),
        new ListItemTemplate(typeof(ReadPageViewModel), "EditRegular"),
        new ListItemTemplate(typeof(RecipePageViewModel), "BookRegular"),
        new ListItemTemplate(typeof(TrackingPageViewModel), "CalendarRegular")
    };

    /// <summary>
    /// Used to trigger the Pane in Splitview to open or collapse. Bound to a button in the sidebar.
    /// </summary>
    [RelayCommand]
    public void TriggerPane ()
    {
        IsPaneOpen = !IsPaneOpen;
    }
}

/// <summary>
/// Below is a class used for generating options in the Pane view of Splitview
/// </summary>
public class ListItemTemplate
{
    /// <summary>
    /// Constructor which sets the variables.
    /// </summary>
    /// <param name="type">The class type of the ViewModel being loaded (e.g., MainViewModel, ReadPageViewModel).</param>
    /// <param name="iconKey">A string linking to preloaded StreamGeometries, which are used to make icons appear next to the names in the sidebar.</param>
    public ListItemTemplate (Type type, string iconKey)
    {
        ModelType = type;
        Label = type.Name.Replace("PageViewModel", "");
        //Takes the name of the class and removes "PageViewModel, which gives the name we want to display"

        Application.Current!.TryFindResource(iconKey, out var res);
        ListItemIcon = (StreamGeometry)res!;
        //For loading the StreamGeometry for the icon we want to render
    }

    /// <summary> What will appear in the Pane of Splitview, page name </summary>
    public string Label { get; }
    /// <summary> The type of the object (in other words, the class blueprint is loaded here). </summary>
    public Type ModelType { get; }
    /// <summary> Data for the icon that will be rendered to represent the page of the program. </summary>
    public StreamGeometry ListItemIcon { get; }
}
