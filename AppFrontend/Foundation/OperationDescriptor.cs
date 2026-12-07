using System.Collections.ObjectModel;
using AppFrontend.ViewModels.Components;

namespace AppFrontend.Foundation;


public interface IOperationDescriptor {
    public string Name { get; }

    public void OnSelection(ObservableCollection<InputFieldViewModel> inputFields);

    public void OnSubmit(Dictionary<String, String> inputValues);
}

public class FixedOperationDescriptor : IOperationDescriptor {
    
    public string Name { get; init; }
    
    public List<string> InputNames { get; init; } = new();

    public Action<Dictionary<String, String>> Execute { get; init; }

    
    public void OnSelection(ObservableCollection<InputFieldViewModel> inputFields) {
        
        foreach (var inputName in this.InputNames) {
            inputFields.Add(
                new InputFieldViewModel(inputName)
            );
        }
    }

    public void OnSubmit(Dictionary<String, String> inputValues) {
        
        this.Execute(inputValues);
    }

}