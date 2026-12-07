using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using AppBackend;
using AppFrontend.Foundation;
using AppFrontend.Pages;
using AppFrontend.Pages.LocationsDisplayPage;
using AppFrontend.ViewModels.Components;

using AppBackend.External;
using AppFrontend.Pages.BlocksDisplayPage;


namespace AppFrontend.ViewModels;

public class WorkingViewModel {
    private readonly INavigationInterface _navigation;
    private readonly Model _model;

    public ObservableCollection<IOperationDescriptor> Operations { get; } = new();
    public ObservableCollection<InputFieldViewModel> InputFields { get; } = new();
    
    public ICommand SubmitCommand { get; }

    
    
    private int _selectedOperationIndex = 0;
    public int SelectedOperationIndex {
        get => this._selectedOperationIndex;
        set {
            this._selectedOperationIndex = value;
            this._UpdateInputFields();
        }
    }
    
    public WorkingViewModel(INavigationInterface navigation, Model model) {
        this._navigation = navigation;
        this._model = model;
        this._InitializeOperations();
        this.SubmitCommand = new RelayCommand(this._Submit, () => true);

        this.SelectedOperationIndex = 0;
    }


    private void _InitializeOperations() {
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Generate Random Data",
            InputNames = [ "location_count" ],
            Execute = (inputs) => {

                var count = int.Parse(inputs["location_count"]);


                this._navigation.HandleBoolResult(
                    this._model.DoGenerateRandomData(count),
                    "Insertion during random generation failed"
                );
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Clear All",
            InputNames = [],
            Execute = (_) => {
                this._model.DoClear();
                
                this._navigation.HandleBoolResult(true, "Never happens");
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Load Data From File",
            InputNames = [],
            Execute = (_) => this._model.DoLoadDataFromFile()
        });

        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Dump Data Into File",
            InputNames = [],
            Execute = (_) => this._model.DoDumpDataIntoFile()
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Print Blocks - HashFile by Id",
            InputNames = [],
            Execute = (_) => {
                var result = this._model.DoGetIdentifierHashFileInfo();
                
                this._navigation.CurrentViewModel = new BlocksDisplayViewModel(
                    this._navigation, result
                );
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Print Blocks - HashFile by Coordinates",
            InputNames = [],
            Execute = (_) => {
                var result = this._model.DoGetCoordHashFileInfo();

                this._navigation.CurrentViewModel = new BlocksDisplayViewModel(
                    this._navigation, result
                );
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Create Location",
            InputNames = ["lat", "lon", "name", "description_optional", "address_optional"],
            Execute = (inputs) => {
                
                var coordinates = new GeoCoordinates(
                    double.Parse(inputs["lat"], CultureInfo.InvariantCulture),
                    double.Parse(inputs["lon"], CultureInfo.InvariantCulture)
                );
                
                var result = this._model.DoCreateLocation(
                    coordinates: coordinates,
                    name: inputs["name"],
                    address: inputs["address_optional"],
                    description: inputs["description_optional"]
                );

                this._navigation.HandleEnumResult(result, DoCreateResult.Success);
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Find Location By Coordinates",
            InputNames = ["lat", "lon"],
            Execute = (inputs) => {
                var coordinates = new GeoCoordinates(
                    double.Parse(inputs["lat"], CultureInfo.InvariantCulture),
                    double.Parse(inputs["lon"], CultureInfo.InvariantCulture)
                );
                

                var result = this._model.DoGetLocationsByCoordinates(coordinates);


                this._navigation.CurrentViewModel = new LocationsDisplayViewModel(
                    this._navigation, this._model, result
                );
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Find Location By Identifier",
            InputNames = ["id"],
            Execute = (inputs) => {
                var locationId = long.Parse(inputs["id"]);
                
                var result = this._model.DoGetLocationsByIdentifier(locationId);

                this._navigation.CurrentViewModel = new LocationsDisplayViewModel(
                    this._navigation, this._model, result
                );
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Edit Information of Location",
            InputNames = ["lat", "lon"],
            Execute = (inputs) => {
                var coordinates = new GeoCoordinates(
                    double.Parse(inputs["lat"], CultureInfo.InvariantCulture),
                    double.Parse(inputs["lon"], CultureInfo.InvariantCulture)
                );
                

                var result = this._model.DoGetLocationsByCoordinates(coordinates);


                this._navigation.CurrentViewModel = new LocationsUpdateInformationViewModel(
                    this._navigation, this._model, result
                );
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Remove Location By Identifier",
            InputNames = ["id"],
            Execute = (inputs) => {
                var locationId = long.Parse(inputs["id"]);
                
                this._navigation.HandleBoolResult(
                    this._model.DoRemoveLocationByIdentifier(locationId),
                    $"location with id {locationId} doesn't exist"
                );
            }
        });
    }
    
    private void _UpdateInputFields() {
        this.InputFields.Clear();
        var descriptor = this.Operations[this.SelectedOperationIndex];
        descriptor.OnSelection(this.InputFields);

        this._navigation.StatusDisplay = $"Operation Picked: '{descriptor.Name}'";
    }

    private void _Submit() {
        try {
            var descriptor = this.Operations[this._selectedOperationIndex];

            var inputValues = new Dictionary<String, String>();
            foreach (var oneInputFieldViewModel in this.InputFields) {
                inputValues[oneInputFieldViewModel.Name] = oneInputFieldViewModel.Value;
            }

            descriptor.OnSubmit(inputValues);

            //this._navigation.StatusDisplay = "Operation performed successfully.";

        }
        catch (Exception exc) {
            
            this._navigation.StatusDisplay = $"Failure caused by exception: {exc}";
        }
    }
}