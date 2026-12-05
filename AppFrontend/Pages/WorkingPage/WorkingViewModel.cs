using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows.Input;
using AppBackend;
using AppFrontend.Foundation;
using AppFrontend.Pages;
using AppFrontend.Pages.LocationsDisplayPage;
using AppFrontend.Pages.LocationsRemovePage;
using AppFrontend.ViewModels.Components;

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

                return this._model.DoGenerateRandomData(count);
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

                if (result == false) {
                    throw new InvalidOperationException("Insertion failed");
                }

                return result;
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Find Location",
            InputNames = ["lat", "lon"],
            Execute = (inputs) => {
                var coordinates = new GeoCoordinates(
                    double.Parse(inputs["lat"], CultureInfo.InvariantCulture),
                    double.Parse(inputs["lon"], CultureInfo.InvariantCulture)
                );
                

                var result = this._model.DoGetLocations(coordinates);


                this._navigation.CurrentViewModel = new LocationsDisplayViewModel(
                    this._navigation, this._model, result
                );
                
                return true;
            }
        });

        List<string> circleSearch = ["centre_lat", "centre_lon", "radius_in_metres"];
        
        IEnumerable<Location> HandleCircle(Dictionary<String, String> inputs) {
            var coordinates = new GeoCoordinates(
                double.Parse(inputs["centre_lat"], CultureInfo.InvariantCulture),
                double.Parse(inputs["centre_lon"], CultureInfo.InvariantCulture)
            );

            var radius = double.Parse(inputs["radius_in_metres"], CultureInfo.InvariantCulture);

            return this._model.DoGetLocationsInCircle(coordinates, radius);
        }
        
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Find Locations in Circle",
            InputNames = circleSearch,
            Execute = (inputs) => {

                var result = HandleCircle(inputs);


                this._navigation.CurrentViewModel = new LocationsDisplayViewModel(
                    this._navigation, this._model, result
                );
                
                return true;
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Edit Information of Location",
            InputNames = circleSearch,
            Execute = (inputs) => {

                var result = HandleCircle(inputs);


                this._navigation.CurrentViewModel = new LocationsUpdateNonCoordsViewModel(
                    this._navigation, this._model, result
                );
                
                return true;
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Edit Coordinates of Location",
            InputNames = circleSearch,
            Execute = (inputs) => {

                var result = HandleCircle(inputs);


                this._navigation.CurrentViewModel = new LocationsUpdateCoordsViewModel(
                    this._navigation, this._model, result
                );
                
                return true;
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Find Location by Text In name",
            InputNames = ["north_lat", "south_lat", "east_lon", "west_lon", "searched_text"],
            Execute = (inputs) => {
                
                var southWest = new GeoCoordinates(
                    latitude:  double.Parse(inputs["south_lat"], CultureInfo.InvariantCulture),
                    longitude:  double.Parse(inputs["west_lon"], CultureInfo.InvariantCulture)
                );
                var northEast = new GeoCoordinates(
                    latitude:  double.Parse(inputs["north_lat"], CultureInfo.InvariantCulture),
                    longitude:  double.Parse(inputs["east_lon"], CultureInfo.InvariantCulture)
                );

                var result = this._model.DoGetLocationsWithStringInName(
                    southWest, northEast, inputs["searched_text"]
                );
                
                this._navigation.CurrentViewModel = new LocationsUpdateCoordsViewModel(
                    this._navigation, this._model, result
                );
                
                return true;
            }
        });
        
        this.Operations.Add(new FixedOperationDescriptor {
            Name = "Remove Location",
            InputNames = circleSearch,
            Execute = (inputs) => {

                var result = HandleCircle(inputs);


                this._navigation.CurrentViewModel = new LocationsRemoveViewModel(
                    this._navigation, this._model, result
                );
                
                return true;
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
        try
        {
            var descriptor = this.Operations[this._selectedOperationIndex];

            var inputValues = new Dictionary<String, String>();
            foreach (var oneInputFieldViewModel in this.InputFields) {
                inputValues[oneInputFieldViewModel.Name] = oneInputFieldViewModel.Value;
            }

            var result = descriptor.OnSubmit(inputValues);

            this._navigation.StatusDisplay = "Operation performed successfully.";

        }
        catch (Exception exc) {
            
            this._navigation.StatusDisplay = $"Operation failed with exception: {exc}";
        }
    }
}