using System.Collections.ObjectModel;
using System.Windows.Input;
using AppFrontend.Foundation;

namespace AppFrontend.Pages.BlocksDisplayPage;

public class BlocksDisplayViewModel {
    public INavigationInterface Navigation { get; init; }

    public ObservableCollection<String> BlockInfosDisplays { get; }

    public ICommand BackCommand { get; }
    
    public BlocksDisplayViewModel(INavigationInterface navigation, IEnumerable<String> blockInfos) {
        this.Navigation = navigation;
        this.BlockInfosDisplays = new ObservableCollection<String>(blockInfos);
        
        this.BackCommand = new RelayCommand(
            navigation.NavigateToMainWorkingView, () => true
        );
    }
}