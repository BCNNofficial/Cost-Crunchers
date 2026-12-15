using CommunityToolkit.Mvvm.Input;
using cost_crunchers.ViewModels;

namespace cost_crunchers.ViewModels;

public partial class HomePageViewModel : ViewModelBase
{
    [RelayCommand]
    private void ExampleError()
    {
        DisplayError("custom","This is an example of an error box that will appear if inputs aren't filled out as they need to be.",null);
    }
}