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
using HarfBuzzSharp;
using Avalonia.Controls;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView.Avalonia;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using LiveChartsCore.Defaults;
using Avalonia.Media.Imaging;
using Avalonia.Controls.ApplicationLifetimes;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using LiveChartsCore.Drawing;

//https://github.com/AvaloniaUI/Avalonia/discussions/9927
//https://www.youtube.com/watch?v=9PWX89Sooac

namespace cost_crunchers.ViewModels;

public partial class ReadPageViewModel : ViewModelBase
{
    /// <summary> A function used for the DeleteSelectedItem and EditSelectedItem functions to make sure
    /// they are allowed to execute based on whether ItemsSelected is true or false. </summary>
    /// <returns>The value of ItemsSelected.</returns>
    private bool CanSubmit() => ItemsSelected;

    /// <summary> A function that automatically executes when an object in the ListBox that
    /// SelectedStoredItem is bound to. It will make controls related to manipulating objects
    /// in the listbox visible, save the equivalent Item object in the equivalantItems slot,
    /// and load its values into the input boxes in the edit section. </summary>
    /// <param name="value">The new ItemDisplayable object to save to SelectedStoredItem</param>
    partial void OnSelectedStoredItemChanged(ItemDisplayable? value)
    {
        ItemsSelected = true; //This will let funtions know that an item has been selected and that they can execute.
        SelectedStoredItem = value; //Sets the variable

        //Goes through each item in ItemsDisplayabletoDisplay and compares it to what is selected
        //(SelectedStoredItem). If there is a match, then the index of the match is taken, and the
        //Item of the same index in ItemsDisplayable is loaded into equivalentItem. The goal is to have
        //an equivalent match between the ItemDisplayable SelectedStoreedItem and the Item equivalentItem.
        
        if(value == null) {return;}
        
        //Find the equivalent Item object by matching IDs
        foreach (var item in ItemsToDisplay)
        {
            if(value.ID == item.UniqueIdentifier)
            {
                equivalentItem = item;
                break;
            }
        }

        if(equivalentItem == null) {Console.WriteLine("Matching Item for the ItemDisplayable selected not found!"); return;}

        //Load data from that item into input textboxes for editing
        NameInput = equivalentItem.Name;
        PriceTypeInput = equivalentItem.PriceType;
        PurchaseLocationInput = equivalentItem.PurchaseStore;
        if (equivalentItem.Category != null) SupergroupChoice = GetGroupFromCategory(equivalentItem.Category);
        CategoryInput = equivalentItem.Category;
        TestImageSource = value.Image;
        ServingsPerUnitInput = equivalentItem.ServingsPerUnit.ToString();
        ServingSizeInput = equivalentItem.ServingSize.ToString();
        ServingSizeUnitInput = equivalentItem.ServingSizeUnit;
        CaloriesInput = equivalentItem.Calories.ToString();
        TotalFatInput = equivalentItem.TotalFat.ToString();
        SaturatedFatInput = equivalentItem.SaturatedFat.ToString();
        TransFatInput = equivalentItem.TransFat.ToString();
        CholesterolInput = equivalentItem.Cholesterol.ToString();
        SodiumInput = equivalentItem.Sodium.ToString();
        TotalCarbohydratesInput = equivalentItem.TotalCarbohydrates.ToString();
        DietaryFiberInput = equivalentItem.DietaryFiber.ToString();
        TotalSugarsInput = equivalentItem.TotalSugars.ToString();
        AddedSugarsInput = equivalentItem.AddedSugars.ToString();
        ProteinInput = equivalentItem.Protein.ToString();
        VitaminDInput = equivalentItem.VitaminD.ToString();
        CalciumInput = equivalentItem.Calcium.ToString();
        IronInput = equivalentItem.Iron.ToString();
        PotassiumInput = equivalentItem.Potassium.ToString();
    }

    /// <summary> A function that automaticaclly executes when an object in the ListBox that
    /// SelectedPricePoint is bound to. It will make controls for manipulating price points
    /// visible and load in data from that price point into input boxes for editing. </summary>
    /// <param name="value"></param>
    partial void OnSelectedPricePointChanged(Item? value)
    {
        PricePointSelected = true;
        SelectedPricePoint = value;

        if(value == null) {return;}

        //Load data from that price point into boxes for viewing and editing
        PriceInput = value.Price.ToString();
        PriceTypeInput = value.PriceType;
        if(value.PurchaseDate != null) PurchaseDateTimeInput = value.PurchaseDate.Value.DateTime;
    }
   
    private void ClearAllInputs()
    {
        NameInput = null;
        PriceInput = null;
        PriceTypeInput = null;
        PurchaseDateTimeInput = null;
        PurchaseLocationInput = null;
        TestImageSource = null;
        imageName = null;
        SupergroupChoice = null;
        CategoryChoice = null;
        SelectedItem = null;
        CategoryInput = null;
        SelectedStoredItem = null;
        SelectedPricePoint = null;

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
        ItemsSelected = false;
        PricePointSelected = false;
    }

    /// <summary> A bound function that will delete the equivalent item object of whatever
    /// was selected from the ListBox that SelectedStoredItem is bound to. Deletes it from
    /// the csv file where items are stored.</summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private void DeleteSelectedItem()
    {
        if (equivalentItem == null) {DisplayError("notSelected","item","deleting"); return;}

        //Check to make sure the file exists
        if (File.Exists(ITEMS_FILE))
        {
            List<Item> toWrite = new() {};

            //First, copy all items from items.csv except for those that are a match to the
            //selected item ID, which will also delete price points
            using(StreamReader reader = new(ITEMS_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();

                foreach (var record in records)
                {
                    if (record.UniqueIdentifier != equivalentItem.UniqueIdentifier)
                    {
                        toWrite.Add(record);
                    }
                }
            }

            //Rewrite that list, effectively erasing the selected item from memory
            using(FileStream stream = new(ITEMS_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(toWrite);
            }

            //Read and display the new list not including the deleted item
            ReadItems();
        }
        else
        {
            DisplayError("fileNotFound", "items", ITEMS_FILE);
        }
    }

    /// <summary> A bound function that will replace the equivalent item object of whatever
    /// was selected from the ListBox that SelectedStoredItem is bound to with a new, edited
    /// object, where edits are provided by the user in controls. Replaces it in the csv
    /// file where items are stored.</summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private void EditSelectedItem()
    {
        //Make sure an object is actually selected first
        if (equivalentItem == null) {DisplayError("notSelected","item","editing"); return;}

        //Compile all fields that need an input and check that they aren't empty
        List<string?> check = new List<string?> {NameInput, PurchaseLocationInput, SupergroupChoice, CategoryInput};

        if(!CheckForAllNonEmptyStrings(check)) {DisplayError("emptyString","item information",null);return;}
  
        //Makes sure the new item name is unique before trying to save a name to another conflicting name
        if (!CheckForItemUniqueness(NameInput, PurchaseLocationInput, equivalentItem.UniqueIdentifier))
        {
            DisplayError("notUnique","item",NameInput + " at " + PurchaseLocationInput);
            return;
        }

        List<string?> nutritionInputs = new List<string?>
        {
            ServingsPerUnitInput, ServingSizeInput, CaloriesInput,
            TotalFatInput, SaturatedFatInput, TransFatInput,
            CholesterolInput, SodiumInput, TotalCarbohydratesInput,
            DietaryFiberInput, TotalSugarsInput, AddedSugarsInput,
            ProteinInput, VitaminDInput, CalciumInput,
            IronInput, PotassiumInput
        };

        //Check to make sure if all nutrition info is filled in right if editing
        if(!CheckForAllNonEmptyStrings(nutritionInputs) && AddingNutritionalInfo == true)
        {
            DisplayError("emptyString","nutrition info",null);
        }

        List<double> nutritionAsDoubles = new List<double> {};

        //Check to make sure all are acceptable numeric values
        if(!ConvertStringsToDoubles(nutritionInputs, ref nutritionAsDoubles) && AddingNutritionalInfo == true)
        {
            DisplayError("doubleParseError","nutrition info",FindUnsuccessfulParse(nutritionInputs, nutritionAsDoubles));
            return;
        }

        if(File.Exists(ITEMS_FILE))
        {
            List<Item> toWrite = new() {};

            using(StreamReader reader = new(ITEMS_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();

                //Check each item from items.csv. If a match with selected item, write new item with
                //provided edits. Otherwise, the original item is saved to the list to write
                foreach (var record in records)
                {
                    //If there is a match in ID, prepare a new item with edits made to write in
                    //place of the match. This will edit all price points of an item
                    if(record.UniqueIdentifier == equivalentItem.UniqueIdentifier)
                    {
                        Item toAdd;
                        //This is not null when an image has been uploaded in the editing section
                        //Will save new image if one has been uploaded
                        if (imageName != null && imageName != "")
                        {
                            toAdd = new Item(record.UniqueIdentifier, NameInput, record.Price,
                                                record.PriceType, record.PurchaseDate, PurchaseLocationInput,
                                                CategoryInput, imageName);
                        }
                        //Otherwise, the link to the image already stored in the item is used
                        else
                        {
                            toAdd = new Item(record.UniqueIdentifier, NameInput, record.Price,
                                                record.PriceType, record.PurchaseDate, PurchaseLocationInput,
                                                CategoryInput, record.ImageLink);
                        }

                        //Writes new nutritional info to the item to write if edits were made here
                        if(AddingNutritionalInfo)
                        {
                            toAdd.LoadNutrition(nutritionAsDoubles[0], nutritionAsDoubles[1], nutritionAsDoubles[2],
                                    nutritionAsDoubles[3], nutritionAsDoubles[4], nutritionAsDoubles[5],
                                    nutritionAsDoubles[6], nutritionAsDoubles[7], nutritionAsDoubles[8],
                                    nutritionAsDoubles[9], nutritionAsDoubles[10], nutritionAsDoubles[11],
                                    nutritionAsDoubles[12], nutritionAsDoubles[13], nutritionAsDoubles[14],
                                    nutritionAsDoubles[15], nutritionAsDoubles[16], ServingSizeUnitInput);
                        }
                        else
                        {
                            toAdd.LoadNutrition(record);
                        }

                        toWrite.Add(toAdd);
                    }
                    else
                    {
                        toWrite.Add(record);
                    }
                }
            }

            //Writes the new list, effectively replacing the original item with the edited one
            using(FileStream stream = new(ITEMS_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(toWrite);
            }

            ClearAllInputs(); //Clear inputs to make it clear an edit was made
            ReadItems(); //Load new list
        }
        else
        {
            DisplayError("fileNotFound","items",ITEMS_FILE);
        }        
    }

    /// <summary> A bound function that loads the ListBox in the axaml with items from items.csv by
    /// calling ReadItems. This function is nothing more than a middle man for the axaml and ReadItems </summary>
    [RelayCommand]
    private void ReadItemsOnClick()
    {
        ReadItems();
    }

    /// <summary> A bound function that deletes the Item object selected from the ListBox that
    /// SelectedPricePoint is bound to. Deletes from the csv where items are stored. </summary>
    [RelayCommand]
    private void DeleteSelectedPricePoint()
    {
        if (SelectedPricePoint == null) {DisplayError("notSelected","price point","deleting"); return;}

        if (File.Exists(ITEMS_FILE))
        {
            List<Item> toWrite = new();

            //Writes all items except any that are an exact match to the selected price point
            using(StreamReader reader = new(ITEMS_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();

                foreach (var record in records)
                {
                    if(!record.CheckForEquality(SelectedPricePoint))
                    {
                        toWrite.Add(record);
                    }
                }
            }

            //Rewrites the copied list without the matching price point, effectively deleting it from storage
            using(FileStream stream = new(ITEMS_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(toWrite);
            }

            ReadPricePoints();
        }
        else
        {
            DisplayError("fileNotFound","price points",ITEMS_FILE);
        }
    }

    /// <summary> A bound function that edits the Item object selected from the ListBox that
    /// SelectedPricePoint is bound to with user inputs. Replaces from the csv where items are stored.</summary>
    [RelayCommand]
    private void EditSelectedPricePoint()
    {
        if (SelectedPricePoint == null) {DisplayError("notSelected","price point","editing"); return;}

        double priceAsDouble;

        if (PriceInput == null || PriceInput == "") {DisplayError("emptyString", "price", null); return;}
        if (PurchaseDateTimeInput == null) {DisplayError("emptyString","purchase date",null); return;}

        if (!TryParse2(PriceInput, out priceAsDouble)) {DisplayError("doubleParseError","price",PriceInput); return;}

        if (SelectedPricePoint.Price == priceAsDouble && SelectedPricePoint.PurchaseDate == PurchaseDateTimeInput) {return;}

        foreach (var pp in PricePoints)
        {
            if(pp.Price == priceAsDouble && pp.PurchaseDate == PurchaseDateTimeInput)
            {
                DisplayError("notUnique","price point",pp.Price + " on " + pp.PurchaseDate);
                return;
            }
        }

        if (File.Exists(ITEMS_FILE))
        {
            List<Item> toWrite = new();

            //Reads all items while replacing a match with new info from edit
            using(StreamReader reader = new(ITEMS_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();

                foreach (var record in records)
                {
                    if (record.CheckForEquality(SelectedPricePoint))
                    {
                        Item toAdd = record;
                        toAdd.Price = priceAsDouble;
                        toAdd.PurchaseDate = PurchaseDateTimeInput;

                        toWrite.Add(toAdd);
                    }
                    else
                    {
                        toWrite.Add(record);
                    }
                }
            }

            //Writes what was read, replacing original price point with edited
            using(FileStream stream = new(ITEMS_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(toWrite);
            }

            ClearAllInputs();
            ReadPricePoints();
        }
        else
        {
            DisplayError("fileNotFound","price points",ITEMS_FILE);
        }
    }

    /// <summary> A bound function that collects all items from items.csv and saves them in
    /// a collection for displaying. Only items with the most recent price point are displayed,
    /// and items that fail user-input filters will not be displayed. Only reads from items.csv
    /// and does not edit. </summary>
    private void ReadItems()
    {
        if(File.Exists(ITEMS_FILE))
        {
            //The reader and csv are created to pull data from items.csv
            using (StreamReader reader = new StreamReader(ITEMS_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>(); //Container of all Item objects from items.csv

                ItemsToEdit = false; //Makes buttons for deleting and editing invisible
                ItemsSelected = false; //Since no function is now selected, functions that could
                //previously execute due to an item being selected are now inactive
                ItemsToDisplay.Clear(); //Clears collecctions so that duplicates are not added
                ItemsDisplayableToDisplay.Clear();
                
                //Function will save items with unique IDs, checking against what's already in the list.
                //If there is an ID match, the most recently-added item is saved, displaying most up-to-date price info.
                foreach (var record in records)
                {
                    bool unique = true;//Items are assumed unique until proven otherwise

                    //Check to see if an item with the record's ID has already been added
                    //comparing with every item already saved
                    for (int i = 0; i < ItemsToDisplay.Count; i++)
                    {
                        if (record.UniqueIdentifier == ItemsToDisplay[i].UniqueIdentifier)
                        {
                            //If so, check to see which has the more recent purchase date, and the
                            //most recent one is saved
                            if (record.PurchaseDate > ItemsToDisplay[i].PurchaseDate)
                            {
                                ItemsToDisplay[i] = record;
                            }
                            unique = false;
                            break;
                        }
                    }

                    if (!unique) {continue;} // If a match in ID was found, continues to next item early

                    //If an item fails any of the filter, it will not be added to the list of items to display
                    if(NameFilter != null && NameFilter != "")
                    {
                        if(record.Name == null) {continue;}
                        if(!record.Name.ToLower().Contains(NameFilter.ToLower()))
                        {
                            continue;
                        }
                    }
                    if(StoreFilter != null && StoreFilter != "")
                    {
                        if(record.PurchaseStore == null) {continue;}
                        if(record.PurchaseStore != StoreFilter)
                        {
                            continue;
                        }
                    }
                    if(CategoryFilter != null && CategoryFilter != "")
                    {
                        if(record.Category == null) {continue;}
                        if(record.Category != CategoryFilter)
                        {
                            continue;
                        }
                    }
                    else if (SupergroupFilter != null && SupergroupFilter != "")
                    {
                        ObservableCollection<string> categoriesInGroup = new() {};
                        GetCategoriesInSupergroup(SupergroupFilter, categoriesInGroup);

                        bool itemInGroup = false;

                        foreach (var category in categoriesInGroup)
                        {
                            if(category == record.Category)
                            {
                                itemInGroup = true;
                            }
                        }

                        if (!itemInGroup)
                        {
                            continue;
                        }
                    }

                    ItemsToEdit = true;
                    ItemsToDisplay.Add(record);
                }
                //A function that creates an ItemDisplayable for each item in ItemsToDisplay
                //and adds it to ItemsDisplayableToDisplay
                foreach (Item record in ItemsToDisplay)
                {
                    ItemDisplayable toAdd = new ItemDisplayable(record); //Creating ItemDisplayable from passed Item
                    ItemsDisplayableToDisplay.Add(toAdd);
                }

                SortItems();

                ItemsSelected = false;
            }
        }
        else
        {
            DisplayError("fileNotFound","items",ITEMS_FILE);
        }
    }

    /// <summary> A function that, when an item is selected in the "view price points" section,
    /// displays all item information as well as the price points. Also renders all the price point
    /// data in a graph that is displayed.</summary>
    private void ReadPricePoints()
    {
        if (SelectedItem != null)
        {
            SelectedItemDisplayable = new ItemDisplayable(SelectedItem);

            if (File.Exists(ITEMS_FILE))
            {
                PricePoints.Clear(); //Makes sure duplicates aren't added

                //Adds items to the collection if there is a match in ID with the selected
                //item, making sure all price points are added
                using(StreamReader reader = new(ITEMS_FILE))
                using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
                {
                    var records = csv.GetRecords<Item>();

                    foreach (var record in records)
                    {
                        if (record.UniqueIdentifier == SelectedItem.UniqueIdentifier)
                        {
                            PricePoints.Add(record);
                        }
                    }
                }

                //A little lazy, just displays by latest added to earliest
                //Will display in reverse chronological order unless user is
                //adding price points from earlier in time, which is very possible
                List<Item> reverseOrder = new();

                for(int i = PricePoints.Count - 1; i >= 0; i--)
                {
                    reverseOrder.Add(PricePoints[i]);
                }

                PricePoints.Clear(); //Clears list for adding in reverse order
                PricePointData.Clear(); //This is where points to be displayed on a graph are stored

                //Adds each price point back and also adds points to the collection which the graph will display
                foreach(var record in reverseOrder)
                {
                    PricePoints.Add(record);

                    if(record.PurchaseDate == null) {continue;}
                    //The points displayed on the graph are DateTimePoint objects, and have to be made before they are added
                    PricePointData.Add(new DateTimePoint(
                        new DateTime(record.PurchaseDate.Value.Year, 
                                     record.PurchaseDate.Value.Month,
                                     record.PurchaseDate.Value.Day), 
                        record.Price));
                }

                Series.Clear(); //Clears out the previous data series so a new one can be displayed

                //Make it look better with these links later
                //https://livecharts.dev/docs/avalonia/2.2.0/CartesianChart.Line%20Series%20properties
                //https://livecharts.dev/docs/avalonia/2.0.0-rc2/samples.axes.dateTimeScaled
                Series.Add(new LineSeries<DateTimePoint>
                {
                    Values = PricePointData,
                    Fill = new SolidColorPaint(new SKColor(102,109,242,128)),
                    Stroke = new SolidColorPaint(new SKColor(74,83,247), 4),
                    GeometryFill = new SolidColorPaint(new SKColor(74,83,247)),
                    GeometryStroke = new SolidColorPaint(new SKColor(54,63,207), 4),
                    LineSmoothness = 0
                });
            }
            else
            {
                DisplayError("fileNotFound","price points",ITEMS_FILE);
            }
        }
    }

    /// <summary>
    /// Brings up a Dialog box where you can choose an image. The image chosen will be
    /// saved into the "images" folder in the local context, and is also saved into the
    /// TestImageSource variable as a bitmap, which can be used for other purposes
    /// </summary>
    /// <returns></returns>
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

    /// <summary> Internal variable for trackign the name of the image loaded for displaying
    /// and writing to csv files for images linked to items</summary>
    private string? imageName;

    /// <summary> A function that sorts all items to be displayed. How they are sorted
    /// depends on the input for "ChoiceOfSorting". </summary>
    private void SortItems()
    {
        //For more details, see equivalent sorting methods in InputPageViewModel.cs
        if (ItemsDisplayableToDisplay.Count <= 0) {return;}

        if (ChoiceOfSorting == "Name (A-Z)" || ChoiceOfSorting == "Name (Z-A)")
        {
            ObservableCollection<string> namesubstore = new() {};

            foreach (var item in ItemsDisplayableToDisplay)
            {
                namesubstore.Add(item.Name + " sub " + item.PurchaseStore);
            }

            AlphabetizeStringsAndUpdate(namesubstore);

            if (ChoiceOfSorting == "Name (Z-A)")
            {
                ObservableCollection<string> reverseOrder = new() {};

                for (int i = namesubstore.Count - 1; i >= 0; i--)
                {
                    reverseOrder.Add(namesubstore[i]);
                }

                namesubstore = reverseOrder;
            }

            ObservableCollection<ItemDisplayable> sortedList = new() {};

            foreach(var record in namesubstore)
            {
                foreach (var item in ItemsDisplayableToDisplay)
                {
                    if (item.Name + " sub " + item.PurchaseStore == record)
                    {
                        sortedList.Add(item);
                        break;
                    }
                }
            }

            ItemsDisplayableToDisplay.Clear();

            foreach (var item in sortedList)
            {
                ItemsDisplayableToDisplay.Add(item);
            }
        }
    
        if (ChoiceOfSorting == "Price (highest to lowest)" || ChoiceOfSorting == "Price (lowest to highest)")
        {
            List<double> values = new() {};

            foreach (var item in ItemsDisplayableToDisplay)
            {
                values.Add(item.Price);
            }

            values = SortByNumberValue(values);

            if (ChoiceOfSorting == "Price (highest to lowest)")
            {
                List<double> reverseOrder = new() {};

                for (int i = values.Count - 1; i >= 0; i--)
                {
                    reverseOrder.Add(values[i]);
                }

                values = reverseOrder;
            }

            ObservableCollection<ItemDisplayable> sortedList = new() {};

            foreach(var record in values)
            {
                List<ItemDisplayable> samePrice = new() {};

                for (int i = 0; i < ItemsDisplayableToDisplay.Count; i++)
                {
                    if (ItemsDisplayableToDisplay[i].Price == record)
                    {
                        samePrice.Add(ItemsDisplayableToDisplay[i]);

                        ItemsDisplayableToDisplay.Remove(ItemsDisplayableToDisplay[i]);

                        i--;
                    }
                }

                ObservableCollection<string> samePriceNames = new();

                foreach (var item in samePrice)
                {
                    if (item.Name!=null) samePriceNames.Add(item.Name);
                } 

                AlphabetizeStringsAndUpdate(samePriceNames);

                foreach (var name in samePriceNames)
                {
                    foreach(var item in samePrice)
                    {
                        if (item.Name == name)
                        {
                            sortedList.Add(item);
                            break;
                        }
                    }
                }
            }

            ItemsDisplayableToDisplay.Clear();

            foreach (var item in sortedList)
            {
                ItemsDisplayableToDisplay.Add(item);
            }
        }
    
        if (ChoiceOfSorting == "Date of purchase (oldest first)" || ChoiceOfSorting == "Date of purchase (newest first)")
        {
            List<DateTimeOffset> values = new() {};

            foreach (var item in ItemsDisplayableToDisplay)
            {
                if (item.PurchaseDate != null) values.Add(item.PurchaseDate.Value);
            }

            values = SortByDateValue(values);

            if (ChoiceOfSorting == "Date of purchase (newest first)")
            {
                List<DateTimeOffset> reverseOrder = new() {};

                for (int i = values.Count - 1; i >= 0; i--)
                {
                    reverseOrder.Add(values[i]);
                }

                values = reverseOrder;
            }

            ObservableCollection<ItemDisplayable> sortedList = new() {};

            foreach(var record in values)
            {
                List<ItemDisplayable> samePrice = new() {};

                for (int i = 0; i < ItemsDisplayableToDisplay.Count; i++)
                {
                    if (ItemsDisplayableToDisplay[i].PurchaseDate == record)
                    {
                        samePrice.Add(ItemsDisplayableToDisplay[i]);

                        ItemsDisplayableToDisplay.Remove(ItemsDisplayableToDisplay[i]);

                        i--;
                    }
                }

                ObservableCollection<string> samePriceNames = new();

                foreach (var item in samePrice)
                {
                    if (item.Name!=null) samePriceNames.Add(item.Name);
                } 

                AlphabetizeStringsAndUpdate(samePriceNames);

                foreach (var name in samePriceNames)
                {
                    foreach(var item in samePrice)
                    {
                        if (item.Name == name)
                        {
                            sortedList.Add(item);
                            break;
                        }
                    }
                }
            }

            ItemsDisplayableToDisplay.Clear();

            foreach (var item in sortedList)
            {
                ItemsDisplayableToDisplay.Add(item);
            }
        }
    
        if (ChoiceOfSorting == "Store (A-Z)")
        {
            ObservableCollection<string> storesubname = new() {};

            foreach (var item in ItemsDisplayableToDisplay)
            {
                storesubname.Add(item.PurchaseStore + " sub " + item.Name);
            }

            AlphabetizeStringsAndUpdate(storesubname);

            ObservableCollection<ItemDisplayable> sortedList = new() {};

            foreach(var record in storesubname)
            {
                foreach (var item in ItemsDisplayableToDisplay)
                {
                    if (item.PurchaseStore + " sub " + item.Name == record)
                    {
                        sortedList.Add(item);
                        break;
                    }
                }
            }

            ItemsDisplayableToDisplay.Clear();

            foreach (var item in sortedList)
            {
                ItemsDisplayableToDisplay.Add(item);
            }
        }
    
        if (ChoiceOfSorting == "Category (A-Z)")
        {
            ObservableCollection<string> categorysubname = new() {};

            foreach (var item in ItemsDisplayableToDisplay)
            {
                categorysubname.Add(item.Category + " sub " + item.Name);
            }

            AlphabetizeStringsAndUpdate(categorysubname);

            ObservableCollection<ItemDisplayable> sortedList = new() {};

            foreach(var record in categorysubname)
            {
                foreach (var item in ItemsDisplayableToDisplay)
                {
                    if (item.Category + " sub " + item.Name == record)
                    {
                        sortedList.Add(item);
                        break;
                    }
                }
            }

            ItemsDisplayableToDisplay.Clear();

            foreach (var item in sortedList)
            {
                ItemsDisplayableToDisplay.Add(item);
            }
        }
    }

    /// <summary> Internal variable managed by InputChoice </summary>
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
            if(SetProperty(ref _inputChoice, value) && value != null)
            {
                ItemsToDisplay.Clear();
                ItemsDisplayableToDisplay.Clear();
                Supergroups.Clear();

                ViewingUniqueItem = false;
                ViewingPricePoints = false;

                SupergroupChosen = false;
                
                if (value == "View items")
                {
                    ViewingUniqueItem = true;

                    GetStoresAsStringList(StoreNames);
                    StoreNames.Add("");
                    GetSupergroups(Supergroups);
                    AlphabetizeStringsAndUpdate(Supergroups);
                    Supergroups.Add("");
                }
                if (value == "View price points of an item")
                {
                    ViewingPricePoints = true;

                    MakingSelection = true;

                    Supergroup2Chosen = false;
                    CategoryChosen = false;
                    UniqueItemChosen = false;

                    GetSupergroups(Supergroups);
                    AlphabetizeStringsAndUpdate(Supergroups);
                }
            }
        }
    }

    /// <summary> Internal variable managed by Supergroup Filter </summary>
    private string? _supergroupFilter;

    /// <summary> For use with a combobox for choosing which items should be included in
    /// the display based on their group. When the value of SupergroupChoice is set, it changes variables so
    /// the combobox for choosing categories is visible and loaded with data. </summary>
    public string? SupergroupFilter
    {
        get => _supergroupFilter;
        set
        {
            if(SetProperty(ref _supergroupFilter, value) && value != null)
            {
                if(value != "")
                {
                    SupergroupChosen = true;

                    GetCategoriesInSupergroup(value, Categories);   
                }
                else
                {
                    SupergroupChosen = false;

                    Categories.Clear();
                }
            }
        }
    }

    /// <summary> An internal variable managed by ChoiceOfSorting </summary>
    private string? _choiceOfSorting;

    /// <summary> For use in a combobox for choosing how displayed items should be sorted. If
    /// items are already displayed, it will call SortItems() (how this function sorts
    /// depends on the value of this function). Otherwise, the value is just set. </summary>
    public string? ChoiceOfSorting
    {
        get => _choiceOfSorting;
        set
        {
            if (SetProperty(ref _choiceOfSorting, value) && value != null)
            {
                ItemsSelected = false;

                if (ItemsDisplayableToDisplay.Count > 0 && value == "Last entered")
                {
                    if(ChoiceOfSorting == "Last entered")
                    {
                        List<ItemDisplayable> reverseOrder = new() {};

                        for (int i = ItemsDisplayableToDisplay.Count - 1; i >= 0; i--)
                        {
                            reverseOrder.Add(ItemsDisplayableToDisplay[i]);
                        }

                        ItemsDisplayableToDisplay.Clear();

                        foreach (var record in reverseOrder)
                        {
                            ItemsDisplayableToDisplay.Add(record);
                        }
                    }
                }
                else
                {
                    SortItems();
                }
            }
        }
    }

    /// <summary> An internal variable managed by SupergroupChoice</summary>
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
                Supergroup2Chosen = true;

                CategoryChosen = false;
                UniqueItemChosen = false;

                CategoryInput = null;

                GetCategoriesInSupergroup(value, Categories);
                AlphabetizeStringsAndUpdate(Categories);
            }
        }
    }
    
    /// <summary> An internal variable managed by CategoryChoice </summary>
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

                GetUniqueItemsInCategory(value, ItemsToDisplay);

                UniqueItemNames.Clear();

                foreach(var record in ItemsToDisplay)
                {
                    UniqueItemNames.Add(record.Name + " (" + record.PurchaseStore + ")");
                }

                AlphabetizeStringsAndUpdate(UniqueItemNames);
            }
        }
    }
 
    /// <summary> Internal variable managed by SelectedItemIndex </summary>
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
                PricePoints.Clear();

                UniqueItemChosen = true;
                PricePointSelected = false;

                string itemNameToFind = UniqueItemNames[value];

                foreach (var record in ItemsToDisplay)
                {
                    if (itemNameToFind == record.Name + " (" + record.PurchaseStore + ")")
                    {
                        SelectedItem = record;
                        break;
                    }
                }

                ReadPricePoints();
            }
        }
    }

    /// <summary> The collection of series bound to a graph which displays price point
    /// information in the "viewing price points" section. Only has one item at a time
    /// usually.</summary>
    public List<ISeries> Series {get;set;} = new();

    /// <summary> Used by graph that displays price point info for deciding how price
    /// details should display. </summary>
    public Axis[] XAxes { get; set; } =
    {
        new DateTimeAxis(TimeSpan.FromDays(1), date => date.ToString("d"))
        {
            LabelsRotation = -45,
            Padding = new Padding(1)
        }
    };

    public Axis[] YAxes { get; set; } =
    {
        new Axis
        {
            Labeler = value => value.ToString("C2")
        }
    };

    /// <summary> Used by graph that displays price point info for deciding how
    /// the graph should look.</summary>
    public DrawMarginFrame DrawMarginFrame => new()
    {
        Fill = new SolidColorPaint(new SKColor(240, 240, 255)),
        Stroke = new SolidColorPaint(new SKColor(0, 0, 0), 1)
    };
 
    /// <summary> A collection of ItemDisplayable objects. Is a clone of ItemsToDisplay but with
    /// each Item replaced with an equivalent ItemDisplayable object. This collection is bound to
    /// a ListBox and can have objects in it selected, which are saved in SelectedStoredItem, and
    /// the equivalent Item in ItemsToDisplay is saved in the variable equivalentItem. </summary>
    public ObservableCollection<ItemDisplayable> ItemsDisplayableToDisplay { get; } = new() {};

    /// <summary> A collection of Items loaded from items.csv that are meant to be displayed.
    /// A collection with equivalent ItemDisplayable objects (ItemsDisplayableToDisplay) is the
    /// one that is acutally bound to a ListBox, however selections made in ItemsDisplayableToDisplay
    /// will result in equivalentItem being loaded with the equivalent Item in this collection. </summary>
    public ObservableCollection<Item> ItemsToDisplay { get; } = new() {};

    /// <summary> A collection which contains the price points of a unique item and displays
    /// them in a ListBox in the "view price points" section. </summary>
    public ObservableCollection<Item> PricePoints { get; } = new() {};

    /// <summary> A collection of DateTimePoint objects for use in a series for displaying
    /// in a graph. Should mirror the objects in PricePoints, containing when and where they
    /// were purchsed. </summary>
    public ObservableCollection<DateTimePoint> PricePointData { get; } = new();
    
    /// <summary> Bound to the top combobox for choosing which sections to display. Bound
    /// to the same combobox that InputChoicie is./summary>
    public ObservableCollection<string> InputChoices { get; } = new()
    {
        "View items",
        "View price points of an item"
    };

    /// <summary> Contains all the different choices for sorting. Bound to the same
    /// combobox that ChoiceOfSorting is. </summary>
    public ObservableCollection<string> SortingMethods { get; } = new()
    {
        "Last entered",
        "Name (A-Z)",
        "Name (Z-A)",
        "Price (highest to lowest)",
        "Price (lowest to highest)",
        "Date of purchase (newest first)",
        "Date of purchase (oldest first)",
        "Store (A-Z)",
        "Category (A-Z)"
    };

    /// <summary> List of supergroup names to display in a combobox. </summary>
    public ObservableCollection<string> Supergroups { get; } = new() {};

    /// <summary> List of category names to display in a combobox.</summary>
    public ObservableCollection<string> Categories { get; } = new() {};

    /// <summary> List of store names to display in a combobox. </summary>
    public ObservableCollection<string> StoreNames { get; } = new() {};

    /// <summary> List of unique item names to display in a combobox. Usually
    /// bound to the same combobox that SelectedItemIndex is. </summary>
    public ObservableCollection<string> UniqueItemNames { get; } = new() {};

    /// <summary> A holder for any imgages uploaded (See SaveImage) </summary>
    [ObservableProperty]
    private Bitmap? _testImageSource;

    /// <summary> Bound to the ListBox that pulls data from ItemsDisplayableToDisplay. When a new
    /// item is selected, OnSelectedStoredItemChanges is called, which sets the value of this variable
    /// with whatever was selected in the ListBox, along with some other changes. </summary>
    [ObservableProperty]
    public ItemDisplayable? _selectedStoredItem;

    /// <summary> For use when viewing price points. Data is called from it for loading
    /// information about the selected item (price points, image, nutritional info, etc.) </summary>
    [ObservableProperty]
    public ItemDisplayable? _selectedItemDisplayable;

    /// <summary> For use when viewing price points. When an item is selected after choosing
    /// the group and category, the chosen item is saved here and a ItemDisplayable version is
    /// and and saved to SelectedItemDisplayable, which is used for displaying data. </summary>
    [ObservableProperty]
    public Item? _selectedItem;

    /// <summary> For use in a combobox that PricePoints is bound to. Can be manipulated
    /// by controls once a non-null value for it is set. </summary>
    [ObservableProperty]
    public Item? _selectedPricePoint;

    /// <summary> The equivalent Item object of SelectedStoredItem. When SelectedStoredItem is
    /// selected from the ItemsDisplayableToDisplay collection, the Item of the same index in
    /// ItemsToDisplay is loaded here and used for editing and deleting in the csv. </summary>
    private Item? equivalentItem;

    /// <summary> The bound variable to the TextBox which allows you to filter items by name when
    /// reading them from items.csv </summary>
    [ObservableProperty]
    private string? _nameFilter;

    /// <summary> Bound variable to combobox for choosing only to display items from a certain
    /// store.</summary>
    [ObservableProperty]
    private string? _storeFilter;

    /// <summary> Bouund variable to combobox for choosing only to display items within a certain
    /// category.</summary>
    [ObservableProperty]
    private string? _categoryFilter;

    /// <summary> A variable that corresponds with whether or not an ItemDisplayable has been
    /// selected in ListBox in the axaml. When an ItemsDisplayable is selected, this variable is
    /// set to true, which also notifies the functions DeleteSelectedItem and EditSelectedItem
    /// that they are allowed to edit via the CanSubmit function, which just returns the value of
    /// this variable. When items are re-read from items.csv, this is set to false, which also
    /// notifies the relevant functions. </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedItemCommand), nameof(EditSelectedItemCommand))]
    private bool _itemsSelected;

    /// <summary> Decides whether or not controls for editing items in the ListBox are visible, with
    /// true meaning they are visible. Is only true when objects are loaded into ItemsDisplayable. </summary>
    [ObservableProperty]
    private bool _itemsToEdit;

    /// <summary> Decides whether or not the input controls for editing a new item are visible, with
    /// true meaning they are visible. </summary>
    [ObservableProperty]
    private bool _currentlyEditing = false;

    /// <summary> Displays controls when true for choosing category filter once a group filter is set. </summary>
    [ObservableProperty]
    private bool _supergroupChosen = false;

    /// <summary> Controls whether or not images display when displaying items. </summary>
    [ObservableProperty]
    private bool _displayImages = true;

    /// <summary> Displays controls when true for choosing a category for selecting an item. </summary>
    [ObservableProperty]
    private bool _supergroup2Chosen = false;

    /// <summary> Controls whether or not controls for displaying nutrition inputs are visible
    /// and if editing nutrition info. </summary>
    [ObservableProperty]
    private bool _addingNutritionalInfo = false;

    /// <summary> Controls whether or not controls for choosing an item to display price point
    /// info for is visible.</summary>
    [ObservableProperty]
    private bool _makingSelection = false;

    /// <summary> When true, displays controls for choosing an item in the chosen category.</summary>
    [ObservableProperty]
    private bool _categoryChosen = false;

    /// <summary> When true, makes controls for displaying item info visible.</summary>
    [ObservableProperty]
    private bool _uniqueItemChosen = false;

    /// <summary> When true, makes controls for editing and deleting price points, as well
    /// as the input boxes for such, visible. </summary>
    [ObservableProperty]
    private bool _pricePointSelected = false;

    /// <summary> When true, makes controls for viewing all items in a ListBox visible. </summary>
    [ObservableProperty]
    private bool _viewingUniqueItem = false;

    /// <summary> I have no idea what this is for.</summary>
    [ObservableProperty]
    private bool _viewingPricePoints = false;
}