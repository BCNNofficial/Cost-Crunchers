using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsvHelper;
using CsvHelper.Configuration.Attributes;
using CsvHelper.Configuration;
using cost_crunchers.ViewModels;
using System.IO;
using System.Globalization;
using System.Collections.ObjectModel;
using Avalonia.Rendering.Composition;
using Avalonia.Data;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Media.Imaging;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using Microsoft.VisualBasic;
using Tmds.DBus.Protocol;
using System.Security.Cryptography.X509Certificates;

namespace cost_crunchers.ViewModels;

//use this for when you implement uploading images https://docs.avaloniaui.net/docs/services/file-dialogs

public partial class InputPageViewModel : ViewModelBase
{
    /// <summary> Auxiliary function for letting edit/delete functions
    /// associated with the Category lists that they can execute (based on
    /// whether or not CategorySelected is true. Only true if an object
    /// is selected from the ListBox)</summary>
    /// <returns>If a Category object is selected from the associated ListBox</returns>
    private bool CanSubmitCategory() => CategorySelected;

    /// <summary> Auxiliary function for letting edit/delete functions
    /// associated with the Store lists that they can execute (based on
    /// whether or not StoreSelected is true. Only true if an object
    /// is selected from the ListBox)</summary>
    /// <returns>If a Store object is selected from the associated ListBox</returns>
    private bool CanSubmitStore() => StoreSelected;

    /// <summary> Called every time a category is selected from the ListBox
    /// to which Categories is attached. Sets the SelectedCategory variable
    /// and sets CategorySelected to true, allowing some controls related to
    /// manipulating objects in the ListBox to become visisble. </summary>
    /// <param name="value">The Category object selected from the ListBox</param>
    partial void OnSelectedCategoryChanged(Category? value)
    {
        SelectedCategory = value;
        CategorySelected = true;
    }

    /// <summary> Called every time a Store object is selected from the ListBox to
    /// which the StoresSaved collection is attached. Saves the selected object
    /// to the SelectedStore variable and sets StoreSelected to true, making controls
    /// related to maniuplating objects in the ListBox visisble.</summary>
    /// <param name="value"></param>
    partial void OnSelectedStoreChanged(Store? value)
    {
        SelectedStore = value;
        StoreSelected = true;
    }

    private void ClearAllInputs()
    {
        NameInput = null;
        PriceInput = null;
        PriceTypeInput = null;
        PurchaseDateTimeInput = null;
        PurchaseLocationInput = null;
        TestImageSource = null;
        SupergroupChoice = null;
        CategoryChoice = null;
        SelectedItem = null;
        SelectedCategory = null;
        SelectedStore = null;
        StoreNameInput = null;
        Street1Input = null;
        Street2Input = null;
        CityInput = null;
        StateInput = null;
        ZipCodeInput = null;
        CategoryInput = null;
        SupergroupInput = null;

        ServingsPerUnitInput = null;
        ServingSizeInput = null;
        ServingSizeUnitInput = null;
        CaloriesInput = null;
        TotalFatInput = null;
        SaturatedFatInput = null;
        TransFatInput = null;
        CholesterolInput = null;
        SodiumInput = null;
        TotalCarbohydratesInput = null;
        DietaryFiberInput = null;
        TotalSugarsInput = null;
        AddedSugarsInput = null;
        ProteinInput = null;
        VitaminDInput = null;
        CalciumInput = null;
        IronInput = null;
        PotassiumInput = null;

        SupergroupChosen = false;
        CategoryChosen = false;
        UniqueItemChosen = false;
        AddingNutritionalInfo = false;
        StoreSelected = false;
        CategorySelected = false;
    }

    /// <summary>
    /// A dummy function for testing to see if a command binding for a button control is working.
    /// </summary>
    [RelayCommand]
    private void ContentsToConsole()
    {
        Console.WriteLine("ContentsToConsole() executed");
    }

    /// <summary>
    /// Checks to make sure data bound to controls is valid before using that data to make
    /// an Item object, which is passed to WriteNewItem so it can be written to items.csv.
    /// </summary>
    [RelayCommand]
    private void PrepareNewItem()
    {
        if(ServingSizeUnitInput == null || ServingSizeUnitInput == "") {DisplayError("emptyString","serving size unit", null); return;}

        List<string?> check = new List<string?> {NameInput, PriceInput, PriceTypeInput, PurchaseDateTimeInput.ToString(), PurchaseLocationInput, SupergroupChoice, CategoryInput};

        if(!CheckForAllNonEmptyStrings(check)) {DisplayError("emptyString","New Item", null);return;}

        #pragma warning disable CS8604 // Possible null reference argument.
        if (!CheckForItemUniqueness(NameInput, PurchaseLocationInput, null)) {DisplayError("notUnique", "new item", NameInput + " at " + PurchaseLocationInput);return;}
        #pragma warning restore CS8604 // Possible null reference argument.

        //A placeholder double which will hold the price value parsed from a string
        double priceDouble = 0.0;

        //If the parse from PriceInput to priceDouble is successful, the code in the if statement executes
        if(TryParse2(PriceInput, out priceDouble))
        {
            //The value in latestID will be used as the ID for the new item. Is 1 by default for the case
            //in which this is the first item being added to items.csv, or if items.csv doesn't exist yet
            int latestID = 1;
            //Check to make sure items.csv exists. Otherwise, program would crash when attempting to read.
            //Code in the statement is responsible for getting the largest ID from all items in items.csv
            //to ensure the ID for this new item is unique. Does mean if the most recent item isn't deleted,
            //then certain ID values will become unusuable
            if (File.Exists(ITEMS_FILE))
            {
                using (StreamReader reader = new StreamReader(ITEMS_FILE))
                using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
                {
                    //records hold all the entries in items.csv
                    var records = csv.GetRecords<Item>();

                    //goes through each item in items.csv and, if larger than latestID, saves that value plus one
                    foreach (var record in records)
                    {
                        if (record.UniqueIdentifier >= latestID)
                        {
                            latestID = record.UniqueIdentifier + 1;
                        } 
                    }
                }
            }

            //Creates new Item object with data bound to controls
            Item itemToWrite = new Item(latestID, NameInput, priceDouble, PriceTypeInput, PurchaseDateTimeInput, PurchaseLocationInput, CategoryInput, imageName);

            Console.WriteLine("Adding nutritional info: " + AddingNutritionalInfo);

            //only tries to add nutritional info if the box to add it is checked
            if (AddingNutritionalInfo)
            {
                List<string?> nutritionInputs = new List<string?>
                {
                    ServingsPerUnitInput, ServingSizeInput, CaloriesInput,
                    TotalFatInput, SaturatedFatInput, TransFatInput,
                    CholesterolInput, SodiumInput, TotalCarbohydratesInput,
                    DietaryFiberInput, TotalSugarsInput, AddedSugarsInput,
                    ProteinInput, VitaminDInput, CalciumInput,
                    IronInput, PotassiumInput
                };

                if(!CheckForAllNonEmptyStrings(nutritionInputs)) {DisplayError("emptyString","nutrition info",null); return;}

                List<double> nutritionAsDoubles = new List<double> {};

                //Tries to convert each value to a double. If it fails then function ends before
                //adding Item due to incomplete nutrition info.
                if(!ConvertStringsToDoubles(nutritionInputs, ref nutritionAsDoubles))
                {
                    Console.WriteLine("nutriton not filled out all the way right");
                    DisplayError("doubleParseError", "nutrition facts", FindUnsuccessfulParse(nutritionInputs, nutritionAsDoubles));
                    return;
                }
                else
                {
                    //Adds in all the nutritional info. Will adds nulls if no data is present for each bound value
                    itemToWrite.LoadNutrition(nutritionAsDoubles[0], nutritionAsDoubles[1], nutritionAsDoubles[2],
                                            nutritionAsDoubles[3], nutritionAsDoubles[4], nutritionAsDoubles[5],
                                            nutritionAsDoubles[6], nutritionAsDoubles[7], nutritionAsDoubles[8],
                                            nutritionAsDoubles[9], nutritionAsDoubles[10], nutritionAsDoubles[11],
                                            nutritionAsDoubles[12], nutritionAsDoubles[13], nutritionAsDoubles[14],
                                            nutritionAsDoubles[15], nutritionAsDoubles[16], ServingSizeUnitInput);
                }
            }
            else
            {
                List<string?> nutritionInputs = new List<string?>
                {
                    ServingsPerUnitInput, ServingSizeInput
                };

                if(!CheckForAllNonEmptyStrings(nutritionInputs)) {DisplayError("emptyString","servings info",null); return;}

                List<double> nutritionAsDoubles = new List<double> {};

                //Tries to convert each value to a double. If it fails then function ends before
                //adding Item due to incomplete nutrition info.
                if(!ConvertStringsToDoubles(nutritionInputs, ref nutritionAsDoubles))
                {
                    Console.WriteLine("nutriton not filled out all the way right");
                    DisplayError("doubleParseError", "nutrition facts", FindUnsuccessfulParse(nutritionInputs, nutritionAsDoubles));
                    return;
                }
                else
                {
                    //Adds in all the nutritional info. Will adds nulls if no data is present for each bound value
                    itemToWrite.LoadNutrition(nutritionAsDoubles[0], nutritionAsDoubles[1], 0,
                                            0, 0, 0,
                                            0, 0, 0,
                                            0, 0, 0,
                                            0, 0, 0,
                                            0, 0, ServingSizeUnitInput);
                }
            }
            //Passes object made above to function which will write to items.csv
            WriteNewItem(itemToWrite);
        }
        else
        {
            DisplayError("doubleParseError", "price", PriceInput);
        }
    }

    /// <summary>
    /// Checks to make sure price and date info is valid, and that a unique item has been selected
    /// from the ComboBox option on the AddingNewPricePoint section before creating a new Item,
    /// which has the same data as the chosen unique item but with new price and date info, and
    /// passes WriteNewItem so it can be written to .csv. If this item has the most recent date
    /// out of other items with the same ID, then this will now be the reference for the ID.
    /// </summary>
    [RelayCommand]
    private void PrepareNewPricePoint()
    {
        /*if (1) The UniqueItems collection is empty, (2) no index is selected, or (3) no object
        is loaded into the SelectedItem list, function kicks out early.*/
        if(UniqueItems.Count() <= 0 || SelectedItemIndex < 0 || SelectedItem == null)
        {
            DisplayError("notSelected", "item", "adding price points to.");
            return;
        }

        if (PriceInput == null || PriceInput == "") {DisplayError("emptyString","price input", null); return;}
        if (PurchaseDateTimeInput == null) {DisplayError("emptyString","purchase date",null); return;}

        //Where the double version of the price is saved if successfully parsed from PriceInput
        double priceDouble = 0.0;

        //Attempts a parse of the string in PriceInput. Error if doesn't parse.
        if(TryParse2(PriceInput, out priceDouble))
        {
            //Loads all the data from the selected item, but repalces new price and purchase date info
            //for the new price
            Item itemToWrite = new Item(SelectedItem.UniqueIdentifier,
                                        SelectedItem.Name,
                                        priceDouble, PriceTypeInput, PurchaseDateTimeInput,
                                        SelectedItem.PurchaseStore,
                                        SelectedItem.Category,
                                        SelectedItem.ImageLink);
            //also copies all the same price info
            itemToWrite.LoadNutrition(SelectedItem);
            WriteNewItem(itemToWrite);
        }
        else
        {
            DisplayError("doubleParseError", "price", PriceInput);
        }
    }

    //https://www.youtube.com/watch?v=9PWX89Sooac
    /// <summary>
    /// Takes an Item object and writes it to items.csv, either appending the Item as its
    /// latest entry or creates the items.csv file with a header if it doesn't exist yet
    /// </summary>
    /// <param name="itemToWrite">The Item object which will be written/appended to items.csv</param>
    private void WriteNewItem(Item itemToWrite)
    {
        //Used for setting culture info for instances of CsvWriter
        CsvConfiguration config = new(CultureInfo.InvariantCulture);

        //Checks to make sure items.csv exists in the local context. If so, the CsvWriter
        //goes to the next available line and writes the Item
        if(File.Exists(ITEMS_FILE))
        {
            using (FileStream stream = File.Open(ITEMS_FILE, FileMode.Append))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, config))
            {
                csv.NextRecord(); //Done to avoid overwriting records, but sometimes results in blank rows in items.csv
                csv.WriteRecord(itemToWrite); //method that writes the passed Item
            }
        }
        //If items.csv does not exist in the same folder as the executable, then the passed Item is put into
        //a collection, and the entire collection is written, which creates the items.csv file with a header
        //and one entry, being the passed Item
        else
        {
            using (FileStream stream = File.Open(ITEMS_FILE, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, config))
            {
                //Collection of Item object with only the passed Item as a member
                ObservableCollection<Item> newWrite = new()
                {
                    itemToWrite
                };
                //Writing above collection, which creates the file with header and entries
                csv.WriteRecords(newWrite);
            }
        }
        ClearAllInputs();
    }

    /// <summary>
    /// Creates a Store object with values from variables bound to controls and passes
    /// it to WriteNewStore
    /// </summary>
    [RelayCommand]
    private void PrepareNewStore()
    {
        //Where all necessary values for creating a store object are stored
        List<string?> check = new List<string?> {StoreNameInput};

        //ends early if not everything included above is filled in
        if(!CheckForAllNonEmptyStrings(check)) {DisplayError("emptyString", "store name", null); return;}

        //Checks to make sure a store with a duplicate name isn't being added
        if(File.Exists(STORES_FILE))
        {
            using(StreamReader reader = new(STORES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Store>();

                //Compares the input with the names of each store
                foreach(var record in records)
                {
                    //Compares names only
                    if (CityInput == null || CityInput == "")
                    {
                        if(record.Name == StoreNameInput)
                        {
                            DisplayError("notUnique", "store", record.Name);
                            return;
                        }
                    }
                    //If a city is included, since the city name is included in the name saved, it is used in the check too
                    else
                    {
                        if(record.Name == StoreNameInput + " " + CityInput)
                        {
                            DisplayError("notUnique", "store", record.Name);
                            return;
                        }
                    }
                }
            }
        }

        //If there is an input for the city input, it is included in the Store object's name on creation
        if(CityInput != null && CityInput != "")
        {
            Store storeToWrite = new Store(StoreNameInput + " " + CityInput, Street1Input, Street2Input, CityInput, StateInput, ZipCodeInput);
            WriteNewStore(storeToWrite);
        }
        else 
        {
            Store storeToWrite = new Store(StoreNameInput, Street1Input, Street2Input, CityInput, StateInput, ZipCodeInput);
            WriteNewStore(storeToWrite);
        }

        LoadStores();
    }

    /// <summary> Changes the class member values of the selected store object from
    /// the ListBox that holds all loaded stores. Can only be executed if a Store
    /// object is selected from the listbox. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmitStore))]
    private void EditStore()
    {
        if (SelectedStore == null) {DisplayError("notSelected","store","editing"); return;}

        Store toEdit = SelectedStore;

        string nameOfStore;//This actually gets written as the store name

        string newStoreName;//mostly an auxiliary variable
        string? newStreet1;
        string? newStreet2;
        string? newCity;
        string? newState;
        string? newZipCode;

        bool storeNameAlreadyAppended = false;

        /*For each value to be saved in the Store object, if it is left empty,
        then the saved value is identical to the value in the objec to be edited,
        resulting in no edit performed.*/
        if (Street1Input == null || Street1Input == "")
        {
            newStreet1 = toEdit.Street1;
        }
        else
        {
            newStreet1 = Street1Input;
        }
        if (Street2Input == null || Street2Input == "")
        {
            newStreet2 = toEdit.Street2;
        }
        else
        {
            newStreet2 = Street2Input;
        }
        if (CityInput == null || CityInput == "")
        {
            newCity = toEdit.City;
        }
        else
        {
            newCity = CityInput;
        }
        if (StateInput == null || StateInput == "")
        {
            newState = toEdit.State;
        }
        else
        {
            newState = StateInput;
        }
        if (ZipCodeInput == null || ZipCodeInput == "")
        {
            newZipCode = toEdit.ZipCode;
        }
        else
        {
            newZipCode = ZipCodeInput;
        }

        /*First step of getting the store name is to decide what it should be based on
        inputs added and if there is a city name or not that is different*/
        if (StoreNameInput == null || StoreNameInput == "")
        {
            //If somehow there is no name input and the store being edited has no name, an error is thrown
            if(toEdit.Name == null || toEdit.Name == "")
            {
                DisplayError("emptyString","store name", null);
                return;
            }
            //if there is no name input but a name already exists in the store to be edited
            //This code is mostly to make a change if only the city name is being changed and not
            //the store name
            else
            {
                //If no city name, the new store name is saved, with city name (if there is one) to be appended later
                if (CityInput == null || CityInput == "")
                {
                    newStoreName = toEdit.Name;
                }
                /*The code below executes if there is a new city name but the store name is the same.
                Deletes the old city name saved in the Store object and replaces it with the new city input.
                Marker to indicate the city name is already appended so it isn't done again later*/
                else
                {
                    newStoreName = toEdit.Name.Replace(" " + toEdit.City, "") + " " + CityInput; 
                    storeNameAlreadyAppended = true;
                }
            }
        }
        else //If there is a store name input
        {
            newStoreName = StoreNameInput;
        }

        //The part where we save the name that will be used in overwriting the store item
        if (newCity == null || newCity == "")
        {
            nameOfStore = newStoreName;//Save name input without city to use
        }
        else
        {
            //Adds city name to store
            if(!storeNameAlreadyAppended)
            {
                nameOfStore = newStoreName + " " + CityInput;
            }
            //Code below executes if replacing city name but store name was unchanged
            else
            {
                nameOfStore = newStoreName;
            }
        }

        if(File.Exists(STORES_FILE))
        {
            //Checks to make sure the name is not already taken
            using(StreamReader reader = new(STORES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Store>();

                foreach (var record in records)
                {
                    /*Specifically the check is to make sure the edited name is
                    different from a store that isn't the item being edited. This
                    keeps from triggering a false positive just because the store
                    name isn't being edited while other info is being edited.*/
                    if(record.Name == nameOfStore && record.Name != toEdit.Name)
                    {
                        Console.WriteLine("Cannot edit to a name already in use!");
                        return;
                    }
                }
            }
            StoreObjects.Clear();
            //Adds in Stores one by one from stores.csv, replacing the match with the store
            //being edited with a new store containing the edits
            using(StreamReader reader = new(STORES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Store>();

                foreach (var record in records)
                {
                    if (record.CheckForEquality(toEdit))
                    {
                        StoreObjects.Add(new Store(nameOfStore, newStreet1, newStreet2, newCity, newState, newZipCode));
                    }
                    else
                    {
                        StoreObjects.Add(record);
                    }
                }
            }
            //Overwrites data in stores.csv with new collection containing the edit
            using(FileStream stream = new(STORES_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter reader = new(stream))
            using(CsvWriter csv = new(reader, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(StoreObjects);
            }

            LoadStores();
        }
        else
        {
            DisplayError("fileNotFound", "stores",STORES_FILE);
        }
    }

    /// <summary> Deletes the Store object selected from the ListBox from stores.csv.
    /// Can only be executed if a store is selected. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmitStore))]    
    private void DeleteStore()
    {
        //Makes sure a store is actually selected
        if (SelectedStore == null) {DisplayError("notSelected", "store", "deleting"); return;}

        Store toDelete = SelectedStore;

        //Makes sure the file is where we expect it to be
        if (File.Exists(STORES_FILE))
        {
            StoreObjects.Clear();

            //Makes a new collection of Store objects minus any match with the selected store
            using(StreamReader reader = new(STORES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Store>();

                foreach (var record in records)
                {
                    if(!record.CheckForEquality(toDelete))
                    {
                        StoreObjects.Add(record);
                    }
                }
            }

            //Rewrites that collection, effectively deleting the selected store from storage
            using(FileStream stream = new(STORES_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(StoreObjects);
            }

            LoadStores();
        }
        else
        {
            DisplayError("fileNotFound", "stores", STORES_FILE);
        }
    }

    /// <summary> Calls all Store objects from stores.csv and puts them into
    /// a collection that is displayed to a ListBox </summary>
    private void LoadStores()
    {
        StoreSelected = false;

        StoreObjects.Clear(); //Makes sure the collection to display is empty to avoid duplicates

        if(File.Exists(STORES_FILE))
        {
            //The below is used for sorting alphabetically (by store name then city)
            ObservableCollection<string> storesubcity = new ObservableCollection<string> {};

            using(StreamReader reader = new(STORES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var pulls = csv.GetRecords<Store>();

                //Since data from the csv is deleted after calling once, but we will need to
                //call it more than once, we make a clone and use that
                List<Store> records = new List<Store> {};

                foreach(var pull in pulls)
                {
                    records.Add(pull);
                }

                foreach(var record in records)
                {
                    storesubcity.Add(record.Name + " sub " + record.City);
                }

                //Alphabetizes all stores by store name, then by city name if same store names
                AlphabetizeStringsAndUpdate(storesubcity);

                /*Combs through all the store objects loaded and matches with the next
                string in the alphabetized format before adding the store. Essentailly, each
                string in storesubcity (which is now alphabetized) corresponds with a store
                object, and now we can match them up in the right order.*/
                foreach(var store in storesubcity)
                {
                    foreach(var record in records)
                    {
                        if (record.Name + " sub " + record.City == store)
                        {
                            StoreObjects.Add(record);
                            break;
                        }
                    }
                }
            }
        }
        else
        {
            Console.WriteLine("Cannot find " + STORES_FILE + " to load stores");
        }
    }

    /// <summary>
    /// Takes in a Store object and writes it to stores.csv, either appending it or creating
    /// a new stores.csv file with a header and the passed Store as an entry
    /// </summary>
    /// <param name="storeToWrite">The Store object which will be written to stores.csv</param>
    private void WriteNewStore(Store storeToWrite)
    {
        //Culture info that is passed to the CsvWriter
        CsvConfiguration config = new(CultureInfo.InvariantCulture);

        //Checks to make sure stores.csv actually exists in the local context. If so, it
        //goes to the next record and writes the passed Store object
        if(File.Exists(STORES_FILE))
        {
            using (FileStream stream = new(STORES_FILE, FileMode.Append))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, config))
            {
                csv.NextRecord();
                csv.WriteRecord(storeToWrite);
            }
        }
        //Otherwise, it creates a collection with the passed Store and writes the
        //entire collection, creating the stores.csv file with header and entry in the process
        else
        {
            using (FileStream stream = new(STORES_FILE, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, config))
            {
                List<Store> toWrite = new() {storeToWrite};

                csv.WriteRecords(toWrite);
            }
        }
        ClearAllInputs();
        LoadStores();
    }

    /// <summary>
    /// Createse a Category object using values from variables bound to controls and passes
    /// it to WriteNewCategory so it can be written to categories.csv
    /// </summary>
    [RelayCommand]
    private void PrepareNewCategory ()
    {
        //Check to make sure required fields are filled out
        List<string?> entries = new List<string?> {CategoryInput, SupergroupInput};
        if (!CheckForAllNonEmptyStrings(entries)) {DisplayError("emptyString","category inputs", null);return;}

        //Chcek to make sure the category name is unique
        if(File.Exists(CATEGORIES_FILE))
        {
            using(StreamReader reader = new(CATEGORIES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Category>();

                foreach(var record in records)
                {
                    if(record.Name == CategoryInput)
                    {
                        DisplayError("notUnique","category",record.Name);
                        return;
                    }
                }
            }
        }

        //Creates the new object and passes it on to the write function
        Category categoryToWrite = new Category(CategoryInput, SupergroupInput);
        WriteNewCategory(categoryToWrite);
    }

    /// <summary> Changes the class member values of the category selected from the
    /// ListBox. Can only execute if a category is selected. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmitCategory))]
    private void EditCategory ()
    {
        if(SelectedCategory == null) {DisplayError("notSelected","category","editing"); return;}

        Category toEdit = SelectedCategory;

        string newCategory;
        string newSupergroup;

        string? oldCategory = toEdit.Name;
        string? oldSupergroup = toEdit.Supergroup;

        if (CategoryInput == null && SupergroupInput == null)
        {
            Console.WriteLine("Put in at least a new group name or category name to edit!");
            return;
        }

        if (CategoryInput == null || CategoryInput == "")
        {
            if(toEdit.Name == null) {DisplayError("emptyString","category name",null); return;}
            newCategory = toEdit.Name;
        }
        else
        {
            newCategory = CategoryInput;
        }
        if (SupergroupInput == null || SupergroupInput == "")
        {
            if(toEdit.Supergroup == null) {DisplayError("emptyString","group name",null); return;}
            newSupergroup = toEdit.Supergroup;
        }
        else
        {
            newSupergroup = SupergroupInput;
        }

        if(File.Exists(CATEGORIES_FILE))
        {
            //Check to make sure the category name isn't taken, as it must be unique
            using(StreamReader reader = new(CATEGORIES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Category>();

                foreach (var record in records)
                {
                    if (record.Name != toEdit.Name && newCategory == record.Name)
                    {
                        DisplayError("notUnique","category",record.Name);
                        return;
                    }
                }
            }
            
            //Makes a new copy of all Category items in categories.csv, replacing the
            //item to edit with the changes added by the user
            using(StreamReader reader = new(CATEGORIES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Category>();

                CategoryObjects.Clear();

                foreach (var record in records)
                {
                    if(record.CheckForEquality(toEdit))
                    {
                        CategoryObjects.Add(new Category(newCategory, newSupergroup));
                    }
                    else
                    {
                        CategoryObjects.Add(record);
                    }
                }
            }

            //Writes that new collection, effectively removing the old object in place of the edited object
            using(FileStream stream = new(CATEGORIES_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(CategoryObjects);
            }

            SelectedCategory = null;

            LoadCategories();
        }
        else
        {
            DisplayError("fileNotFound", "categories",CATEGORIES_FILE);
            return;
        }

        if(oldCategory == newCategory) {return;} //No need to change category names of items if the category name didn't change

        //If the category name was changed, then the category string in every item with that category
        //name needs to be changed too, or else it will be unfindable
        if(File.Exists(ITEMS_FILE))
        {
            List<Item> items = new List<Item> {};

            using(StreamReader reader = new(ITEMS_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();

                foreach(var record in records)
                {
                    //If there is a match in category, an edited item with the new category name is added
                    if (record.Category == oldCategory)
                    {
                        Item edit = record;
                        edit.Category = newCategory;
                        items.Add(edit);
                    }
                    else
                    {
                        items.Add(record);
                    }
                }
            }

            //The new collection with the changed category names is written
            using(FileStream stream = new(ITEMS_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(items);
            }
        }
        else
        {
            Console.WriteLine("Cannot find " + ITEMS_FILE + " to edit category of existing items!");
        }
    }

    /// <summary> Removes the Category object selected from the ListBox from categories.csv.
    /// Can only be executed if a category from the ListBox is selected. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmitCategory))]
    private void DeleteCategory ()
    {
        //Makes sure a category is actually selected
        if(SelectedCategory == null) {DisplayError("notSelected","category","deleting"); return;}

        Category toDelete = SelectedCategory;

        //Makes sure the file where categories are is where we expect it to be.
        if(File.Exists(CATEGORIES_FILE))
        {
            //Gets a new list of categories with the selected not included
            using(StreamReader reader = new(CATEGORIES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Category>();

                CategoryObjects.Clear();

                foreach (var record in records)
                {
                    if (!record.CheckForEquality(toDelete))
                    {
                        CategoryObjects.Add(record);
                    }
                }
            }

            //Writes our new collection, effectively erasing the selected category
            using(FileStream stream = new(CATEGORIES_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(CategoryObjects);
            }

            SelectedCategory = null;

            LoadCategories();
        }
        else
        {
            DisplayError("fileNotFound","categories",CATEGORIES_FILE);
        }
    }

    /// <summary> Calls all Category objects from categories.csv and puts them into
    /// a collection that is displayed to a ListBox </summary>
    private void LoadCategories ()
    {
        GetSupergroups(Supergroups);
        AlphabetizeStringsAndUpdate(Supergroups);

        CategorySelected = false;

        if (File.Exists(CATEGORIES_FILE))
        {
            //See equivalent in LoadStores, except we sort by group, then category
            CategoryObjects.Clear();

            using(StreamReader reader = new(CATEGORIES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var pulls = csv.GetRecords<Category>();

                ObservableCollection<Category> records = new ObservableCollection<Category> {};

                foreach (var pull in pulls)
                {
                    records.Add(pull);
                }

                ObservableCollection<string> groupsubcategory = new ObservableCollection<string> {};

                foreach (var record in records)
                {
                    groupsubcategory.Add(record.Supergroup + " sub " + record.Name);
                }

                AlphabetizeStringsAndUpdate(groupsubcategory);

                foreach (var item in groupsubcategory)
                {
                    foreach (var record in records)
                    {
                        if (record.Supergroup + " sub " + record.Name == item)
                        {
                            CategoryObjects.Add(record);
                            break;
                        }
                    }
                }
            }
        }
        else
        {
            Console.WriteLine("Category file cannot be found!");
        }
    }

    /// <summary>
    /// Takes in a Category object and writes it to categories.csv, either by appending it or
    /// creating a new categories.csv object with header and passed Category as an entry
    /// </summary>
    /// <param name="categoryToWrite">Category object to be written to categories.csv</param>
    private void WriteNewCategory (Category categoryToWrite)
    {
        //Culture info used by CsvWriter
        CsvConfiguration config = new(CultureInfo.InvariantCulture);

        //Checks to make sure categories.csv exists. If so, it appends the passed Category to it
        if(File.Exists(CATEGORIES_FILE))
        {
            using (FileStream stream = new(CATEGORIES_FILE, FileMode.Append))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, config))
            {
                csv.NextRecord();
                csv.WriteRecord(categoryToWrite);
            }
        }
        //Otherwise, it creates a new categories.csv file with header and creates container
        //with the passed Category as its only member and writes that to the created file
        else
        {
            using (FileStream stream = new(CATEGORIES_FILE, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, config))
            {
                List<Category> toWrite = new() {categoryToWrite};

                csv.WriteRecords(toWrite);
            }
        }

        ClearAllInputs();
        LoadCategories();
    }

    /// <summary>
    /// Brings up a Dialog box where you can choose an image. The image chosen will be
    /// saved into the "images" folder in the local context, and is also saved into the
    /// TestImageSource variable as a bitmap, which can be used for other purposes
    /// </summary>
    /// <returns></returns>
    // The code for the dialog box and pulling the image was taken from:
    // https://docs.avaloniaui.net/docs/how-to/image-how-to
    [RelayCommand]
    private async Task SaveImage()
    {
        //I think this is just figuring out where everything is on the screen so it can display
        //the popup box on top of everything
        var topLevel = TopLevel.GetTopLevel(App.Current?.ApplicationLifetime
                        is IClassicDesktopStyleApplicationLifetime desktop ? desktop.MainWindow : null);
        if (topLevel is null) return;

        //This creates a variable which holds multiple file objects, and its loaded with whatever
        //is picked from the dialog box
        var files = await topLevel.StorageProvider.OpenFilePickerAsync(
            new Avalonia.Platform.Storage.FilePickerOpenOptions
            {
                Title = "Select an image NOW",
                //The below makes sure that only images can be picked
                FileTypeFilter = new[] { FilePickerFileTypes.ImageAll }
            }
        );

        //Only executes the below code if a file was acutally chosen from the dialog popup box
        if(files.Count > 0)
        {
            //gets the first file chosen to actually do anything with. Waits for some reason?
            await using var stream = await files[0].OpenReadAsync();
            //Loads whatever was chosen into the TestImageSource Bitmap variable. May crash if
            //a file is chosen that falls within FilePickerFileTypes.ImageAll but that the
            //Bitmap constructor has no idea what to do with (even if it is a stream)
            TestImageSource = new Bitmap(stream);

            //If data is enterd into the bound NameInput variable, then it will create an image
            //In the "images" folder using data from NameInput
            if(NameInput != null)
            {
                //Makes sure an image doesn't already exist with the same name as the data in NameInput
                if(!Path.Exists(Path.Combine(ITEM_IMAGES_FOLDER, NameInput+".bmp")))
                {
                    imageName = NameInput+".bmp";
                }
                //If so, it'll keep trying new names with larger numbers appended onto the end until
                //it finds a unique name
                else
                {
                    bool nameFound = false;
                    int attempt = 0;
                    //The loop continues until a unique name for the bitmap image is found
                    while (!nameFound)
                    {
                        attempt++;
                        if (!Path.Exists(Path.Combine(ITEM_IMAGES_FOLDER, NameInput+attempt+".bmp")))
                        {
                            nameFound = true;
                        }
                    }
                    imageName = NameInput+attempt+".bmp";
                }
            }
            //Otherwise, the file will be named "unnamed" with its iteration
            else
            {
                bool nameFound = false;
                int attempt = 0;
                //Loop continues until a unique name is found for 
                while (!nameFound)
                {
                    attempt++;
                    if (!Path.Exists(Path.Combine(ITEM_IMAGES_FOLDER, "unnamed"+attempt+".bmp")))
                    {
                        nameFound = true;
                    }
                }
                imageName = "unnamed"+attempt+".bmp";
            }

            //Checks to make sure that the folder where its trying to save the image exists
            //If not, it creates the folder
            string filePath = Path.Combine(ITEM_IMAGES_FOLDER, imageName);
            if (Path.Exists(filePath))
            {
                TestImageSource.Save(filePath, PngBitmapEncoderOptions.Default); //I don't know why it has suuch an issue with this but ig I should fix it at some point

            }
            else
            {
                string newFolder = Path.Combine(ITEM_IMAGES_FOLDER);
                Directory.CreateDirectory(newFolder); //method to create the folder
                TestImageSource.Save(filePath, PngBitmapEncoderOptions.Default);
            }
        }
    }

    /// <summary> An internal variable used both for setting the name of images when savings them to
    /// the image folder as well as providing an image name when writing items to csv so they can be
    /// recalled later. </summary>
    private string? imageName;

    /// <summary> Private variable, which is managed by the public InputChoice </summary>
    private string? _inputChoice;

    /// <summary>
    /// Public accessible variable for _inputChoice. When set function is called, depending
    /// on the value it is set to, different functions are executed which prepare different
    /// sections of the InputPageView. Used in a ComboBox for the page which allows the user
    /// to select what they would like to do on the page. Bound as SelectedItem in combobox.
    /// </summary>
    public string? InputChoice
    {
        get => _inputChoice;
        set
        {
            //Set function only executes if SetProperty actually sets the value and if the new value isn't null 
            if (SetProperty(ref _inputChoice, value) && value != null)
            {
                //Sets all the controls for visibility of the different sections to be invisible
                //so multiple sections don't display with a new selection
                AddingNewItem = false;
                AddingNewPricePoint = false;
                AddingNewCategory = false;
                AddingNewStore = false;

                SupergroupChosen = false;
                CategoryChosen = false;
                UniqueItemChosen = false;
                //Executes if "Add new item" is selected for the page input
                //Section for adding a new unique item
                if (value == "Add new item")
                {
                    //Sets this section of controls to be visible
                    AddingNewItem = true;

                    //Fills the StoresSaved collection with all saved stores from stores.csv so they can
                    //be accessed when creating a new item
                    //Saves name from Store object specifically
                    GetStoresAsStringList(StoresSaved);

                    GetSupergroups(Supergroups);
                    AlphabetizeStringsAndUpdate(Supergroups);
                }
                //Section for adding price point to a selected unique item
                if (value == "Add new price point to existing item")
                {
                    //Makes relevant StackPanel of controls visible
                    AddingNewPricePoint = true;

                    GetSupergroups(Supergroups);
                    AlphabetizeStringsAndUpdate(Supergroups);
                }
                //Section for displaying controls for adding a new category
                if (value == "Add or manage item categories")
                {
                    AddingNewCategory = true;

                    LoadCategories();

                    CategorySelected = false;
                }
                //Section for displaying controls for adding a new store
                if (value == "Add or manage stores")
                {
                    AddingNewStore = true;

                    LoadStores();

                    StoreSelected = false;
                }
            }
        }
    }

    /// <summary> Private variable that is managed by SupergroupChoice </summary>
    private string? _supergroupChocie;

    /// <summary> For use with a combobox for choosing the group of an item (either finding
    /// an item or choosing the group of a new item). When the value of SupergroupChoice is set, it changes variables so
    /// the combobox for choosing categories is visible and loaded with data. </summary>
    public string? SupergroupChoice
    {
        get => _supergroupChocie;
        set
        {
            if(SetProperty(ref _supergroupChocie, value) && value != null)
            {
                SupergroupChosen = true;

                CategoryChosen = false;

                UniqueItemChosen = false;

                CategoryInput = null;

                GetCategoriesInSupergroup(value, Categories);
                AlphabetizeStringsAndUpdate(Categories);
            }
        }
    }
    
    /// <summary> Private variable that is managed by CategoryChoice </summary>
    private string? _categoryChocie;

    /// <summary> For use with a combobox for choosing the category of an item (either finding
    /// an item or choosing the category of a new item). When the value of CategoryChoice is set,
    /// it changes variables so controls for choosing an item are visible.</summary>
    public string? CategoryChoice
    {
        get => _categoryChocie;
        set
        {
            if (SetProperty(ref _categoryChocie, value) && value != null)
            {
                CategoryChosen = true;

                UniqueItemChosen = false;

                SelectedItemIndex = -1;

                GetUniqueItemsInCategory(value, UniqueItems);

                UniqueItemNames.Clear();

                foreach(var record in UniqueItems)
                {
                    UniqueItemNames.Add(record.Name + " (" + record.PurchaseStore + ")");
                }

                AlphabetizeStringsAndUpdate(UniqueItemNames);
            }
        }
    }

    /// <summary> Private variable that is managed by SelectedItemIndex </summary>
    private int _selectedItemIndex = -1;

    /// <summary> For use with a combobox for choosing a unique item for various purposes.
    /// When the value of SelectedItemIndex is set, the equivalent item in the list of unique
    /// items loaded for the chosen category is saved for use in other functions, and other
    /// controls are made visisble as necessary.</summary>
    public int SelectedItemIndex
    {
        get => _selectedItemIndex;
        set
        {
            if(SetProperty(ref _selectedItemIndex, value) && value >= 0)
            {
                UniqueItemChosen = true;

                string itemNameToFind = UniqueItemNames[value];

                //For finding the equivalent object compared to the selected name from the combobox
                foreach (var record in UniqueItems)
                {
                    if (itemNameToFind == record.Name + " (" + record.PurchaseStore + ")")
                    {
                        SelectedItem = record;
                        break;
                    }
                }

                if (SelectedItem != null) {PriceTypeInput = SelectedItem.PriceType;}
            }
        }
    }

    /// <summary> Designated to hold a collection of all items in items.csv without
    /// items with duplicate IDs. Empty when view is started but filled when choosing to
    /// add new price points in the InputPageView window. </summary>
    public ObservableCollection<Item> UniqueItems { get; } = new() { };

    /// <summary> To hold Category objects for display in a ListBox</summary>
    public ObservableCollection<Category> CategoryObjects { get; } = new() { };

    /// <summary> To hold Store objects for display in a ListBox </summary>
    public ObservableCollection<Store> StoreObjects { get; } = new() { };
    
    /// <summary> Options that display in the top combobox when this view loads.
    /// Corresponds directly with what data is loaded InputChoice's set function
    /// is called. Bound as option choices in combobox. </summary>
    public ObservableCollection<string> InputChoices { get; } = new()
    {
        "Add new item",
        "Add new price point to existing item",
        "Add or manage item categories",
        "Add or manage stores"
    };

    /// <summary> Mirrors the UniqueItems collection of Items, but has the
    /// names and stores of items only to be bound to a combobox. </summary>
    public ObservableCollection<string> UniqueItemNames { get; } = new() { };

    /// <summary> Collection of store names, which are loaded from stores.csv
    /// when the option is chosen to add a new (unique) item. Bound to combobox.</summary>
    public ObservableCollection<string> StoresSaved { get; } = new() { }; 

    /// <summary> Collection of (unique) group names, loaded from categories.csv.
    /// For use in a combobox, usually with SupergroupChoice. </summary>
    public ObservableCollection<string> Supergroups { get; set; } = new() { }; 

    /// <summary> Collection of  category names, which are loaded from categories.csv
    /// when the option is chosen to add a new (unique item). Bound to combobox</summary>
    public ObservableCollection<string> Categories { get; set; } = new() { };

    /// <summary> A holder for any imgages uploaded (See SaveImage) </summary>
    [ObservableProperty]
    private Bitmap? _testImageSource;

    /// <summary> Selected item for adding price points to. </summary>
    [ObservableProperty]
    private Item? _selectedItem;

    /// <summary> Selected Category object (bound to ListBox) for editing and deleting. </summary>
    [ObservableProperty]
    private Category? _selectedCategory;

    /// <summary> Selected Store object (bound to ListBox) for editing and deleting. </summary>
    [ObservableProperty]
    private Store? _selectedStore;

    /// <summary> Bound variable for input of supergroup of an item. </summary>
    [ObservableProperty]
    private string? _supergroupInput;

    /// <summary> Bound variable for input of a new store name. </summary>
    [ObservableProperty]
    private string? _storeNameInput;

    /// <summary> Bound variable for input of the first line of a street name for a new store. </summary>
    [ObservableProperty]
    private string? _street1Input;

    /// <summary> Bound variable for input of the second line off a street name for a new store. </summary>
    [ObservableProperty]
    private string? _street2Input;

    /// <summary> Bound variable for input of the city name of a new store. </summary>
    [ObservableProperty]
    private string? _cityInput;

    /// <summary> Bound variable for input of the state of a new store. </summary>
    [ObservableProperty]
    private string? _stateInput;

    /// <summary> Bound variable for the zip code of a new store. </summary>
    [ObservableProperty]
    private string? _zipCodeInput;

    [ObservableProperty]
    private int _nutritionBoxHeight = 0;

    /// <summary> For indicating whether or not a Category object is selected from the
    /// ListBox and whether or not associated commands can be executed. </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCategoryCommand), nameof(DeleteCategoryCommand))]
    private bool _categorySelected = false;

    /// <summary> For indicating whether or not a Store object is selected from the
    /// ListBox and whether or not associated commands can be executed. </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditStoreCommand), nameof(DeleteStoreCommand))]
    private bool _storeSelected = false;

    /// <summary> Controls whether the StackPanel containing controls for adding a new price point to
    /// an existing item is visible or not. True means it will be visible. </summary>
    [ObservableProperty]
    private bool _addingNewPricePoint = false;

    /// <summary> Controls whether the StackPanel containing controls for adding a new category is
    /// visible or not. True means it will be visible. </summary>
    [ObservableProperty]
    private bool _addingNewCategory = false;

    /// <summary> Controls whether the StackPanel containing controls for adding a new store is
    /// visible or not. True means it will be visible. </summary>
    [ObservableProperty]
    private bool _addingNewStore = false;

    /// <summary> Controls whether the StackPanel containing controls for adding a new unique item
    /// is visible or not. True means it will be visible. </summary>
    [ObservableProperty]
    private bool _addingNewItem = false;

    /// <summary> Variable for determining if the controls for nutrition inputs should be visible
    /// and attempts to save nutrition info to items should be done. </summary>
    [ObservableProperty]
    private bool _addingNutritionalInfo = false;

    /// <summary> True if a group is chosen from an associated combobox, allows the next
    /// category combobox to be visible. </summary>
    [ObservableProperty]
    private bool _supergroupChosen = false;

    /// <summary> True if a category is chosen from an associated combobox. May become false
    /// if the group is changed. Allows for controls for choosing items to become visible. </summary>
    [ObservableProperty]
    private bool _categoryChosen = false;

    /// <summary> True if an item from a comobox collection of items is chosen. May become false
    /// if group or category is changed. Allows for controls dependent on an item being selected
    /// to be visible. </summary>
    [ObservableProperty]
    private bool _uniqueItemChosen = false;
}