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
using Avalonia.Diagnostics;
using Avalonia.Controls.Primitives;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView.Avalonia;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;
using LiveChartsCore.Defaults;
using LiveChartsCore.Drawing;

namespace cost_crunchers.ViewModels;

public partial class TrackingPageViewModel : ViewModelBase
{
    /// <summary> A function used for the EditAccount and DeleteAccount functions to make sure
    /// they are allowed to execute based on the value of ItemSelected. </summary>
    /// <returns>The value of ItemSelected</returns>
    private bool CanSubmit() => ItemSelected;

    /// <summary> A function used for the DeleteEntry functions to make sure they
    /// are allowed to execute based on the value of EntrySelected. </summary>
    /// <returns>The value of EntrySelected</returns>
    private bool CanSubmitEntry() => EntrySelected;
   
    /// <summary> An overridden function that triggers when the value of Account changes as a
    /// bound selected item in a ListBox. Will not only assign the value of Account, but will
    /// set the ItemSelected to true, indicating for other functions that a value to edit or
    /// delete has been selected. </summary>
    /// <param name="value">The selected NutritionFacts object</param>
    partial void OnAccountChanged(NutritionFacts? value)
    {
        ItemSelected = true;
        Account = value;

        if(value == null) {return;}

        NewAccountName = value.Name;
        CaloriesInput = value.Calories.ToString();
        TotalFatInput = value.TotalFat.ToString();
        SaturatedFatInput = value.SaturatedFat.ToString();
        TransFatInput = value.TransFat.ToString();
        CholesterolInput = value.Cholesterol.ToString();
        SodiumInput = value.Sodium.ToString();
        TotalCarbohydratesInput = value.TotalCarbohydrates.ToString();
        DietaryFiberInput = value.DietaryFiber.ToString();
        TotalSugarsInput = value.TotalSugars.ToString();
        AddedSugarsInput = value.AddedSugars.ToString();
        ProteinInput = value.Protein.ToString();
        VitaminDInput = value.VitaminD.ToString();
        CalciumInput = value.Calcium.ToString();
        IronInput = value.Iron.ToString();
        PotassiumInput = value.Potassium.ToString();
    }

    /// <summary> A function that executes automatically when the ListBox that SelectedRecipe
    /// is bound to has an object chosen. Sets the value of SelectedRecipe and makes the
    /// controls for adding that recipe to the daily tracker visible. </summary>
    /// <param name="value">The object selected from the ListBox SelectedRecipe is bound to.</param>
    partial void OnSelectedRecipeChanged(Recipe? value)
    {
        SelectedRecipe = value;
        ItemSelectionMade = true;
    }

    /// <summary> A function that executes automatically when the ListBox that SelectedEntry
    /// is bound to has an object chosen. Sets the value of SelectedEntry and makes the
    /// controls for deleting entries in that ListBox visible. </summary>
    /// <param name="value">The object selected from the ListBox SelectedEntry is bound to.</param>
    partial void OnSelectedEntryChanged(PlanningEntry? value)
    {
        SelectedEntry = value;
        EntrySelected = true;
    }

    /// <summary> Sets all variables bound to inputs for adding nutrition info to null. </summary>
    [RelayCommand]
    private void ClearNutritionInputs()
    {
        NewAccountName = null;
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
    }
    
    /// <summary> A bound function that replaces a NutritionFacts object with a different,
    /// edited object based on user inputs. The function can only trigger if an object is
    /// selected from the ListOfAccounts collection (if ItemSelected is ture). 
    /// If an account is selected, then it will
    /// read from accounts.csv, replacing the selected account with the edited version, and
    /// rewrite to accounts.csv to execute the edit. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private void EditAccount()
    {
        DisplayInformation("You cannot change the name of an account once it is created, as the account name is tied to files saved in the program");
        //Checks to make sure this code isn't running if no object is loaded into Account. Aborts if the case
        if (Account == null)
        {
            DisplayError("notSelected","account","editing");
            return;
        }

        ItemSelected = false; //Makes it so another item must be selected before another
        //edit or delete can be performed
        List<string?> nutritionData = new List<string?>
        {
            CaloriesInput, TotalFatInput,
            SaturatedFatInput, TransFatInput, CholesterolInput,
            SodiumInput, TotalCarbohydratesInput, DietaryFiberInput,
            TotalSugarsInput, AddedSugarsInput, ProteinInput,
            VitaminDInput, CalciumInput, IronInput, PotassiumInput
        };

        if(!CheckForAllNonEmptyStrings(nutritionData)) {DisplayError("emptyString", "nutrition inputs", null); return;}

        List <double> nutritionAsDoubles = new List<double> {};

        if(!ConvertStringsToDoubles(nutritionData, ref nutritionAsDoubles))
        {
            DisplayError("doubleParseError","nutrition inputs",FindUnsuccessfulParse(nutritionData,nutritionAsDoubles));
            return;
        }

        //Creates new NutritionFacts object to write over the one being edited
        NutritionFacts toWrite = new(Account.Name, nutritionAsDoubles[0], nutritionAsDoubles[1], 
                                        nutritionAsDoubles[2], nutritionAsDoubles[3], nutritionAsDoubles[4],
                                        nutritionAsDoubles[5], nutritionAsDoubles[6], nutritionAsDoubles[7],
                                        nutritionAsDoubles[8], nutritionAsDoubles[9], nutritionAsDoubles[10],
                                        nutritionAsDoubles[11], nutritionAsDoubles[12], nutritionAsDoubles[13], nutritionAsDoubles[14]);

        //Auxiliary variable for detecting which account we want to replace with the one we just made
        NutritionFacts SelectedAccount = Account;

        ListOfAccounts.Clear(); //Clear collections so there aren't duplicates
        ListOfAccountNames.Clear();

        if(File.Exists(ACCOUNT_FILE))
        {
            //Reads all NutritionFacts objects from accounts.csv and makes a new list, replacing the original with the edited
            using (StreamReader reader = new(ACCOUNT_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<NutritionFacts>(); //Where all the NutritionFact objects from accounts.cscv are stored

                /*Goes through each object read from accounts.csv and either adds it to a new collection
                as is or adds our edited version if it detects a match with with the one we are editing,
                effective replacing it once we write the new collection back to accounts.csv*/
                foreach (var record in records)
                {
                    //Adds newly created edited account if it detects a match with the selected account
                    if (record.CheckForEquality(SelectedAccount))
                    {
                        ListOfAccounts.Add(toWrite);
                        ListOfAccountNames.Add(toWrite.Name);
                    }
                    //Otherwise, adds the account so it can be written again to accounts.csv and not lost
                    else
                    {
                        ListOfAccounts.Add(record);
                        ListOfAccountNames.Add(record.Name);
                    }
                }
            }

            //Writes the newly-created list back to accounts.csv, executing the replacement
            using (FileStream stream = new(ACCOUNT_FILE, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(ListOfAccounts);
            }
        }
        else
        {
            DisplayError("fileNotFound","accounts",ACCOUNT_FILE);
        }
    }

    /// <summary> A bound function that deletes a NutritionFacts object from the accounts.csv
    /// file. The function can only trigger if an object is selected from the ListOfAccoutns
    /// collection (if ItemSelected is true). If an account is selected, it will read all
    /// objects from accounts.csv and rewrite, excluding matches from accounts.csv, effectively
    /// deleting it from the file. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private void DeleteAccount()
    {
        //Aborts early if the code somehow managees to run without an account selected
        if (Account == null)
        {
            DisplayError("notSelected","account","deleting");
            return;
        }

        ItemSelected = false; //Since the selected item will be deleted, no item will be selected after

        NutritionFacts SelectedAccount = Account; //Auxiliary variable for detecting the selected account in accounts.csv

        ListOfAccounts.Clear(); //Clears collections so duplicates aren't added
        ListOfAccountNames.Clear();

        if(File.Exists(ACCOUNT_FILE))
        {
            //Reads all objects in accounts.csv into a collection, excluding matches with the selected account
            using (StreamReader reader = new(ACCOUNT_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<NutritionFacts>();//Where all NutritionFacts objects in accounts.csv are read to

                /*Adds each item from accounts.csv into a collection, but skips entries if there is a 
                match with the selected item, effectively deleting it when the collection is re-written
                to accounts.csv*/
                foreach (var record in records)
                {
                    //Compares current entry to the selected item. If not a match, added to collections
                    if (!record.CheckForEquality(SelectedAccount))
                    {
                        ListOfAccounts.Add(record);
                        ListOfAccountNames.Add(record.Name);
                    }
                }
            }

            //The collection, minus matches with what was selected, overwrites accounts.csv, effectively
            //deleting the selected object
            using (FileStream stream = new(ACCOUNT_FILE, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(ListOfAccounts);
            }
        }
        else
        {
            DisplayError("fileNotFound","accounts",ACCOUNT_FILE);
        }
    }

    /// <summary> A bound function that creates a new account (NutritionFacts object) and adds
    /// it to the accounts.csv file so it can be selected whem making planning entries for days.
    /// It takes in user inputs to make a new object, adds it to a collection, and writes the
    /// entire collection to accounts.csv. </summary>
    [RelayCommand]
    private void CreateNewAccount()
    {
        if(NewAccountName == null || NewAccountName == "") {DisplayError("emptyString","account name",null);return;}

        if(!CheckForValidFileName(NewAccountName)) {DisplayError("custom","Your account name cannot contain characters that would make for an invalid file name!",null); return;}
        
        /*Since account names must be unique, reads the names of all NutritionFacts objects
        from accounts.csv and compares the entered name with each, aborting early if a name
        is already taken and letting the user know to choose a new name.*/
        //Checks to make sure the file exists. If not, then the entered name must be unique
        if(File.Exists(ACCOUNT_FILE))
        {
            //reads from accounts.csv
            using (StreamReader reader = new(ACCOUNT_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<NutritionFacts>();//Collection of all objects in accounts.csv
                //Compares name of each object with entered name, and aborts function if a match is found
                foreach (var record in records)
                {
                    if (record.Name == NewAccountName)
                    {
                        DisplayError("notUnique","account",record.Name);
                        return;
                    }
                }
            }
        }

        //Assuming the name is unique, checks to make sure all sections are added       
        List<string?> nutritionData = new List<string?>
        {
            CaloriesInput, TotalFatInput,
            SaturatedFatInput, TransFatInput, CholesterolInput,
            SodiumInput, TotalCarbohydratesInput, DietaryFiberInput,
            TotalSugarsInput, AddedSugarsInput, ProteinInput,
            VitaminDInput, CalciumInput, IronInput, PotassiumInput
        };

        if(!CheckForAllNonEmptyStrings(nutritionData)) {DisplayError("emptyString","nutrition info", null); return;}

        List <double> nutritionAsDoubles = new List<double> {};

        if(!ConvertStringsToDoubles(nutritionData, ref nutritionAsDoubles))
        {
            DisplayError("doubleParseError","nutrition data",FindUnsuccessfulParse(nutritionData,nutritionAsDoubles));
            return;
        }

        //Creates new NutritionFacts object to write over the one being edited
        NutritionFacts toWrite = new(NewAccountName, nutritionAsDoubles[0], nutritionAsDoubles[1], 
                                        nutritionAsDoubles[2], nutritionAsDoubles[3], nutritionAsDoubles[4],
                                        nutritionAsDoubles[5], nutritionAsDoubles[6], nutritionAsDoubles[7],
                                        nutritionAsDoubles[8], nutritionAsDoubles[9], nutritionAsDoubles[10],
                                        nutritionAsDoubles[11], nutritionAsDoubles[12], nutritionAsDoubles[13], nutritionAsDoubles[14]);

        //Adds the newly-creates account and its name to collections for writing to accounts.csv
        ListOfAccounts.Add(toWrite); 
        ListOfAccountNames.Add(toWrite.Name);

        using (FileStream stream = new(ACCOUNT_FILE, FileMode.Create, FileAccess.Write))
        using (StreamWriter writer = new(stream))
        using (CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
        {
            //Collection overwrites contents, with the new object being added in
            csv.WriteRecords(ListOfAccounts);
        }
    }

    /// <summary> A bound function that saves entry data into relevant csv files. After it makes
    /// sure all necessary data is entered, it creates the entry and adds the data to a collection,
    /// which is passed to the DayBlueprint constructor, which will create or overwrite the csv
    /// file with new info. For more details, see the DayBlueprint constructors. </summary>
    [RelayCommand]
    private void AddEntry()
    {
        if (Account == null) {DisplayError("notSelected","account","adding entries"); return;}
        if (SingleDayChoice == null) {DisplayError("notSelected","day","adding entries"); return;}
        if (ServingsConsumedInput == null || ServingsConsumedInput == "") {DisplayError("emptyString", "servings consumed", null); return;}

        //Combines date and time to create a single value to hold when the entry was consumed
        //Used in creating the PlanningEntry object
        var entryTime = SingleDayChoice.Value + TimeOfConsumptionInput;

        if (entryTime == null) {DisplayError("notSelected","time of consumption","adding an entry"); return;}

        double servingsAsDouble;

        if(!TryParse2(ServingsConsumedInput, out servingsAsDouble)) {DisplayError("doubleParseError","servings consumed",ServingsConsumedInput); return;}

        //Creates the entry from user inputs
        PlanningEntry toAdd;

        if(IsRecipeInput)
        {
            if(SelectedRecipe == null) {DisplayError("notSelected","recipe","adding an entry"); return;}
            if(SelectedRecipe.Name == null) {SelectedRecipe.Name = "";}
            toAdd = new(IsRecipeInput, SelectedRecipe.Name, SelectedRecipe.Name, entryTime.Value, servingsAsDouble);
        }
        else
        {
            if(SelectedItem == null) {DisplayError("notSelected","item","adding an entry"); return;}
            if(SelectedItem.Name == null) {SelectedItem.Name = "";}
            toAdd = new(IsRecipeInput, SelectedItem.UniqueIdentifier.ToString(), SelectedItem.Name, entryTime.Value, servingsAsDouble);
        }

        EntriesForSelectedDay.Add(toAdd);//adds object to the newly made collection

        /*Each time an entry is added, a new blueprint for the current day is created with the
        current list of entries, either creating a brand new day with associated list or over-
        writing the previous day and blueprint file*/
        //For more info, see this constructor for DayBlueprint
        new DayBlueprint(entryTime.Value, EntriesForSelectedDay, Account.Name);
        LoadNewDay(entryTime);//Once info is created, re-loads the day into the window
        EntrySelected = false;
    }

    /// <summary> A bound function that removes an entry from the collection of displayed entries
    /// as well as from the csv file where entries are stored for the chosen day. Can only execute
    /// if EntrySelected is true. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmitEntry))]
    private void DeleteEntry()
    {
        if (SelectedEntry == null) {DisplayError("notSelected","entry","deleting"); return;}
        if (SingleDayChoice == null) {DisplayError("notSelected","day","deleting an entry"); return;}
        if (Account == null) {DisplayError("notSelected","account","deleting an entry"); return;}

        List<PlanningEntry> newList = new();

        //Puts all entries currently loaded into a new list, excluding any that's a match
        //with the selected entry
        foreach(var record in EntriesForSelectedDay)
        {
            if(!record.CheckForEquality(SelectedEntry))
            {
                newList.Add(record);
            }
        }

        EntriesForSelectedDay.Clear();//Clears to avoid duplicates

        //Adds them all back
        foreach(var record in newList)
        {
            EntriesForSelectedDay.Add(record);
        }

        //Rewrites to the csv by creating a new dayblueprint, erasing the selected entry from memory
        new DayBlueprint(SingleDayChoice.Value, EntriesForSelectedDay, Account.Name);
        LoadNewDay(SingleDayChoice);
        EntrySelected = false;
    }

    /// <summary> Based on the account and range of data the user has selected, as well as
    /// whether or not to ignore empty days, the program will give a summary of what was
    /// consumed and its price/nutrition info over that span of time. </summary>
    [RelayCommand]
    private void LoadMultipleDays()
    {
        //Make sure the things that need to be loaded are loaded
        if(Account == null) {DisplayError("notSelected","account","loading multiple days"); return;}
        if(StartingDayChoice == null || EndingDayChoice == null) {DisplayError("notSelected","date range","loading data"); return;}
        if(StartingDayChoice >= EndingDayChoice) {DisplayError("custom","End date must be at least one day after the start date!",null); return;}
    
        //Make display for info about day summary visible
        MultiDayLoaded = true;

        //Prepare object for nutrition summary
        NutritionForDay = new("day average");

        //Where we will collect the nutrition from all found days before averaging
        List<NutritionFacts> foundNutrition = new();

        //Clear points for graphing so only data for the current request is displayed
        GraphingData.Clear();

        //Clear entries so only entries in the current range are loaded and displayed
        EntriesForSelectedDay.Clear();

        bool first = true;

        //A loop that repeats for each day. Stores nutritional data, prepares points to be graphed,
        //and collects the entries for each day to be displayed.
        for(int i = 0; i <= (EndingDayChoice.Value - StartingDayChoice.Value).Days; i++)
        {
            //To be written to Graphing data, a list of list doubles. Each list represents data for a day
            List<double> dataForDay = new() {};

            //Prepares the double mentioned above to hold price of consumption for that day
            //and nutritional info
            for(int j = 0; j < 16; j++)
            {
                dataForDay.Add(0);
            }

            //Appends date information for making datetimepoints for graphing
            dataForDay.Add(StartingDayChoice.Value.AddDays(i).Year);
            dataForDay.Add(StartingDayChoice.Value.AddDays(i).Month);
            dataForDay.Add(StartingDayChoice.Value.AddDays(i).Day);

            //Gets the current day based on the iteration number of the loop
            DateTime currentDate = StartingDayChoice.Value.AddDays(i);

            //Creates the day with passed account and date, which will load any data there is for that day
            PlanningDay currentDay = new(Account.Name, currentDate);

            Console.WriteLine("Does day " + currentDate + "exist? " + currentDay.dayExists);

            //Below code only executes if data was retrieved for that day.
            if(currentDay.dayExists)
            {   
                //Load price info into the first slot 
                dataForDay[0] = currentDay.DayPrice;
                if(currentDay.DayNutrition != null)
                {
                    //If the first day, loads data for full summary as first day so we have
                    //something to start summing up data for
                    if(first)
                    {
                        //is this actually necessary?
                        NutritionForDay = currentDay.DayNutrition;
                        first = false;
                    }
                    //adds it to the list
                    foundNutrition.Add(currentDay.DayNutrition);

                    //Saves all the nutrition data into the double list for graphing
                    //in the order of how they display in the nutrition list
                    if(currentDay.DayNutrition.Calories != null) {dataForDay[1] = (double)currentDay.DayNutrition.Calories;} 
                    if(currentDay.DayNutrition.TotalFat != null) {dataForDay[2] = (double)currentDay.DayNutrition.TotalFat;} 
                    if(currentDay.DayNutrition.SaturatedFat != null) {dataForDay[3] = (double)currentDay.DayNutrition.SaturatedFat;}
                    if(currentDay.DayNutrition.TransFat != null) {dataForDay[4] = (double)currentDay.DayNutrition.TransFat;} 
                    if(currentDay.DayNutrition.Cholesterol != null) {dataForDay[5] = (double)currentDay.DayNutrition.Cholesterol;} 
                    if(currentDay.DayNutrition.Sodium != null) {dataForDay[6] = (double)currentDay.DayNutrition.Sodium;}
                    if(currentDay.DayNutrition.TotalCarbohydrates != null) {dataForDay[7] = (double)currentDay.DayNutrition.TotalCarbohydrates;}
                    if(currentDay.DayNutrition.DietaryFiber != null) {dataForDay[8] = (double)currentDay.DayNutrition.DietaryFiber;}
                    if(currentDay.DayNutrition.TotalSugars != null) {dataForDay[9] = (double)currentDay.DayNutrition.TotalSugars;}
                    if(currentDay.DayNutrition.AddedSugars != null) {dataForDay[10] = (double)currentDay.DayNutrition.AddedSugars;}
                    if(currentDay.DayNutrition.Protein != null) {dataForDay[11] = (double)currentDay.DayNutrition.Protein;}
                    if(currentDay.DayNutrition.VitaminD != null) {dataForDay[12] = (double)currentDay.DayNutrition.VitaminD;}
                    if(currentDay.DayNutrition.Calcium != null) {dataForDay[13] = (double)currentDay.DayNutrition.Calcium;}
                    if(currentDay.DayNutrition.Iron != null) {dataForDay[14] = (double)currentDay.DayNutrition.Iron;}
                    if(currentDay.DayNutrition.Potassium != null) {dataForDay[15] = (double)currentDay.DayNutrition.Potassium;}
                }
                //adds in each entry from that day for display
                foreach(var record in currentDay.Entries)
                {
                    EntriesForSelectedDay.Add(record);
                }
            }
            //If empty days aren't being displayed, continues to the next loop iteration before we
            //can add the list double to the graphing collection for display
            else if (ExcludeEmptyDays)
            {
                continue;
            }
            GraphingData.Add(dataForDay);
        }

        Console.WriteLine("This may days with nutrition were found: " + foundNutrition.Count);
        //If excluding nutrition for empty days, sums up and divides by the number of non-empty
        if (ExcludeEmptyDays)
        {
            NutritionForDay.AverageNutrition(foundNutrition, foundNutrition.Count);
        }
        //Otherwise, we sum and divide by the number of days covered
        else
        {
            NutritionForDay.AverageNutrition(foundNutrition, (EndingDayChoice.Value - StartingDayChoice.Value).Days + 1);
        }
        //Just to update Avalonia to display the new nutrition object
        NutritionFacts temp = new("temp");
        temp.AddNutrition(NutritionForDay, 1);
        NutritionForDay = temp;

        ComparisonNutrition = new(NutritionForDay, Account);

        //Sets the default data to display for the graph is the cost of consumption over the days
        DisplayChoice = null;
        DisplayChoice = "Cost of consumption";
    }

    /// <summary> A function which fills the screen with information about what was
    /// consumed that day, the nutritional intake, and cost of what was consumed. It does
    /// this by loading a blueprint and making a new PlanningDay object which is pulls data
    /// from into bound variables so the controls can display data. If loading a day without
    /// a blueprint (without any data), then the controls will not be filled and variables
    /// will be set so different controls display letting the user know that nothing has been
    /// entered for the day. </summary>
    /// <param name="date">The day (must contain correct year, month, and day)
    /// which will be loaded into the window, with all entry data.</param>
    private void LoadNewDay(DateTimeOffset? date)
    {
        //Aborts code early if a null date was passed or no account has been selected
        if(Account == null || date == null)
        {
            return;
        }
        EntriesForSelectedDay.Clear();//Clears any entries that may already be there
        ComparisonNutrition = new("empty");
        DataForChosenDate = true; //Sets these variables to true so other code knows what to do
        SingleDateChosen = true;
        SelectedDay = new(Account.Name, date.Value);//creates a new PlanningDay object with passed name and account
        /*Though the object itself exists, it may not contain any data if no blueprint for it exists
        (i.e. if no entries have been made on that day before). Checks first if there are entries or
        not before trying to pull them.*/
        if(SelectedDay.dayExists)
        {
            //Loads each PlanningEntry in the day into a bound collection so they can be displayed
            foreach (var record in SelectedDay.Entries)
            {
                EntriesForSelectedDay.Add(record);
            }

            //Loads data into program from day for use and display
            NutritionForDay = SelectedDay.DayNutrition;
            PriceForDay = SelectedDay.DayPrice;

            //Makes sure the day has any nutritional info
            if (NutritionForDay != null)
            {
                //Creates a new NutritionFacsts which compares consumption for the day compared to goals for the account
                ComparisonNutrition =  new NutritionFacts(NutritionForDay, Account);
            }
        }
        else
        {
            //A variable which will hide collections which now contain no data, and displays
            //controls letting the user know nothing has been entered for this day yet
            DataForChosenDate = false;
        }
    }

    /// <summary> A function used for collecting all loaded recipes so they can be displayed
    /// and chosen for adding entries. </summary>
    private void GetRecipesToDisplay()
    {
        if (File.Exists(RECIPES_FILE))
        {
            //Loads all the blueprints, makes them, then saves them to a
            //collection for displaying
            using(StreamReader reader = new(RECIPES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<RecipeBlueprint>();

                foreach (var record in records)
                {
                    BlueprintsToMake.Add(record);
                }

                foreach (var blueprint in BlueprintsToMake)
                {
                    Recipe toAdd = new Recipe(blueprint);
                    RecipesToDisplay.Add(toAdd);
                }
            }
        }
        else
        {
            DisplayError("fileNotFound","recipes",RECIPES_FILE);
        }
    }

    /// <summary> Private internal variable for SingleDayChoice. </summary>
    private DateTime? _singleDayChoice;

    /// <summary> A public variable that, when the set function is called,
    /// makes sure an associated account has been selected and uses the data
    /// to load a new day into the screen, passing the info to LoadNewDay. Tied
    /// to a combobox for selecting which day you want to view and add data for. </summary>
    public DateTime? SingleDayChoice
    {
        get => _singleDayChoice; //Default get function that yields the value of _singleDayChoice

        set
        {
            //Aborts early and does not set the value of _singleDayChoice if no account is selected
            if(Account == null)
            {
                Console.WriteLine("Select an account before choosing a date!");
                _singleDayChoice = null;//Also makes _singleDayChoice null
                return;
            }
            //Makes display of info invisible. Will become true again when LoadNewDay executes
            //assuming all user inputs were completed
            SingleDateChosen = false;
            if(SetProperty(ref _singleDayChoice, value) && value != null)
            {
                LoadNewDay(value);
                EntrySelected = false;
            }
        }
    } 

    /// <summary> Private internal variable for PurposeChocie </summary>
    private string? _purposeChoice;

    /// <summary> A public variable tied to a combobox for selecting what
    /// the user wants to do in the Tracking section. When the set function
    /// is called, it will load in all accounts for selection, set all sections
    /// to be invisible by default, and will only make certain sections true
    /// depending on the selection. </summary>
    public string? PurposeChoice
    {
        get => _purposeChoice; //default get function

        //Executes different blocks of code depending on what it is set to
        set
        {
            //makes sure _purposeChocie is set successfully and isn't set to a null value
            if(SetProperty(ref _purposeChoice, value) && value != null)
            {
                ItemAddChoiceMade = false;
                MultiDayLoaded = false;
                //Clears account list info so the most up-to-date accounts can be called in
                //case there is anythign left in here
                ListOfAccounts.Clear();
                ListOfAccountNames.Clear();

                //Makes sure the file exists before trying to read from it
                if(File.Exists(ACCOUNT_FILE))
                {
                    //Pulls all NutritionFacts objeccts into a file and adds them to bound collections for display
                    using(StreamReader reader = new(ACCOUNT_FILE))
                    using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
                    {
                        var records = csv.GetRecords<NutritionFacts>();

                        foreach (var record in records)
                        {
                            //The names are added to a separate collection so it can be displayed
                            //in a combobox
                            ListOfAccounts.Add(record);
                            ListOfAccountNames.Add(record.Name);
                        }
                    }
                }

                //TODO: More troubleshooting to see if any variables need to be made null first
                //De-activating all other sections so only the intended sections can be displayed later
                ItemSelected = false;
                AccountChosen = false;
                SelectedAccountIndex = -1;
                SingleDateChosen = false;
                ViewingSingleDay = false;
                ViewingTimeRange = false;
                AddingAccount = false;
                DataForChosenDate = true; //???
                //Makes certain variable true depending on what the value was set to,
                //which will make different controls visible.
                if (value == "View single day")
                {
                    ViewingSingleDay = true;
                }
                else if (value == "Analysis for time range")
                {
                    ViewingTimeRange = true;
                }
                else if (value == "Manage accounts")
                {
                    AddingAccount = true;
                }
            }
        }
    }

    /// <summary> An internal variable managed by ItemAddChoice </summary>
    private string? _itemAddChoice;

    /// <summary> Bound to a combobox and used for choosing whether to add
    /// and item or a recipe for a new entry. Clears out all settings for
    /// both when the value is set and either prepares the controls for choosing
    /// a recipe or an item. </summary>
    public string? ItemAddChoice
    {
        get => _itemAddChoice;
        set
        {
            if(SetProperty(ref _itemAddChoice, value) && value != null)
            {
                //reset everything for new display
                ItemAddChoiceMade = true;
                ItemSelectionMade = false;
                Supergroups.Clear();
                Categories.Clear();
                UniqueItems.Clear();
                UniqueItemNames.Clear();
                BlueprintsToMake.Clear();
                RecipesToDisplay.Clear();
                SelectedItem = null;
                SelectedRecipe = null;
                //Loads recipes and makes ListBox where they are displayed visible
                if (value == "Add recipe")
                {
                    GetRecipesToDisplay();
                    IsRecipeInput = true;
                }
                //Makes only the group selection visible and loads the groups
                if (value == "Add individual item")
                {
                    IsRecipeInput = false;
                    SupergroupChosen = false;
                    SupergroupChoice = null;
                    CategoryChosen = false;
                    GetSupergroups(Supergroups);
                    AlphabetizeStringsAndUpdate(Supergroups);
                    ItemSelectionMade = false;
                }
            }
        }
    }

    /// <summary> Internal variable managed by SupergroupChoice </summary>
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

                ItemSelectionMade = false;

                CategoryInput = null;

                GetCategoriesInSupergroup(value, Categories);
                AlphabetizeStringsAndUpdate(Categories);
            }
        }
    }
    
    /// <summary> Internal variable managed by CategoryChoice </summary>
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

                ItemSelectionMade = false;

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

    /// <summary> Internal variable managed by DisplayChoice </summary>
    private string? _displayChoice;

    /// <summary> Bound to a combobox for choosing what data to display in the
    /// multi-day view section. Depending on the choice, it will display price
    /// or different nutrition info from whatever is saved in GraphingData by
    /// creating DateTimePoints and putting it into a series. </summary>
    public string? DisplayChoice
    {
        get => _displayChoice;
        set
        {
            if(SetProperty(ref _displayChoice, value) && value != null)
            {
                //Clear out all graph stuff so it can be loaded with the newest data
                DaySummaryData.Clear();
                Series.Clear();
                YAxes.Clear();

                if(value == "Cost of consumption")
                {
                    YAxes.Add(new Axis
                    {
                        Labeler = value => value.ToString("C2")
                    });
                }
                else
                {
                    YAxes.Add(new Axis {});
                }

                //Will load DaySummaryData (DateTimePoints of data from days loaded into
                //graphing data) from a specific column of GraphingData depending on the
                //input, which will load different data to display at specific dates
                if(value == "Cost of consumption")
                {
                    foreach (var record in GraphingData)
                    {
                        //Index 16, 17, and 18 holds year, month, and date
                        //The following data is the value to graph (index 0 is cost info)
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[0]
                        ));
                    }
                }
                else if (value == "Calories")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[1]
                        ));
                    }
                }
                else if (value == "Total fat")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[2]
                        ));
                    }
                }
                else if (value == "Saturated fat")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[3]
                        ));
                    }
                }
                else if (value == "Trans fat")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[4]
                        ));
                    }
                }
                else if (value == "Cholesterol")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[5]
                        ));
                    }
                }
                else if (value == "Sodium")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[6]
                        ));
                    }
                }
                else if (value == "Total carbohydrates")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[7]
                        ));
                    }
                }
                else if (value == "Dietary fiber")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[8]
                        ));
                    }
                }
                else if (value == "Total sugars")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[9]
                        ));
                    }
                }
                else if (value == "Added sugars")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[10]
                        ));
                    }
                }
                else if (value == "Protein")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[11]
                        ));
                    }
                }
                else if (value == "Vitamin D")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[12]
                        ));
                    }
                }
                else if (value == "Calcium")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[13]
                        ));
                    }
                }
                else if (value == "Iron")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[14]
                        ));
                    }
                }
                else if (value == "Potassium")
                {
                    foreach (var record in GraphingData)
                    {
                        DaySummaryData.Add(new DateTimePoint(
                            new DateTime((int)record[16], (int)record[17], (int)record[18]),
                            record[15]
                        ));
                    }
                }

                //Assuming data was loaded, the series to graph is created with all the
                //datetimepoints we just made 
                if (DaySummaryData.Count > 0)
                {
                    Series.Add(new LineSeries<DateTimePoint>
                    {
                        Values = DaySummaryData,
                        Fill = new SolidColorPaint(new SKColor(102,109,242,128)),
                        Stroke = new SolidColorPaint(new SKColor(74,83,247), 4),
                        GeometryFill = new SolidColorPaint(new SKColor(74,83,247)),
                        GeometryStroke = new SolidColorPaint(new SKColor(54,63,207), 4),
                        LineSmoothness = 0
                    });
                }
            }
        }
    }

    /// <summary> Internal variable for SelectedItemIndex </summary>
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
                ItemSelectionMade = true;

                string itemNameToFind = UniqueItemNames[value];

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


    /// <summary> Internal variable for SelectedAccountIndex </summary>
    private int _selectedAccountIndex = -1;

    /// <summary> A public variable tied to the selected index of a combobox
    /// for choosing which account to load data from. When the set function is
    /// called, it makes sure the index is valid and loads an account for use
    /// in loading the day. </summary>
    public int SelectedAccountIndex
    {
        get => _selectedAccountIndex; //default get function
        set
        {
            //Checks to make sure the value is set correctly and that the set value is larger than or equal to 0
            if (SetProperty(ref _selectedAccountIndex, value) && value >= 0)
            {
                //If so, then an account must have been chosen, so the next section is displayed
                //and the account is loaded into a variable for reference later
                AccountChosen = true;
                MultiDayLoaded = false;
                Account = ListOfAccounts[_selectedAccountIndex];
            } 
        }
    }

    /// <summary> Where data as a series to be displayed in a graph is saved.
    /// See DisplayChoice for where the data is loaded and grpah settings </summary>
    public List<ISeries> Series {get;set;} = new();

    /// <summary> Setting for the x axis display of the graph on the multi-day summary. </summary>
    public List<Axis> XAxes { get; set; } = new()
    {
        new DateTimeAxis(TimeSpan.FromDays(1), date => date.ToString("d"))
        {
            LabelsRotation = -45,
            Padding = new Padding(1)
        }
    };

    public List<Axis> YAxes { get; set; } = new()
    {
        
    };

    /// <summary> Settings for rendering/visuals of the graph on the multi-day summary. </summary>
    public DrawMarginFrame DrawMarginFrame => new()
    {
        Fill = new SolidColorPaint(new SKColor(240, 240, 255)),
        Stroke = new SolidColorPaint(new SKColor(0, 0, 0), 1)
    };

    /// <summary> See LoadMultipleDays for how the data is loaded. Contains
    /// all graphable information for each day, which is chosen in DisplayChoice
    /// for graphing.</summary>
    public List<List<double>> GraphingData {get;} = new() {};

    /// <summary> A collection of PlanningEntry objects that is either filled with content
    /// when a day is loaded or has objects added into it when making new entries. The
    /// contents are displayed in a ListBox where entries can be edited and deleted. Any
    /// time changes are made to the collection, it is rewritten into the csv. </summary>
    public ObservableCollection<PlanningEntry> EntriesForSelectedDay {get;} = new() { };

    /// <summary> Holds all recipes loaded from recipes.csv for selection when choosing
    /// a recipe to add for an entry. </summary>
    public ObservableCollection<Recipe> RecipesToDisplay {get;} = new() { };

    
    /// <summary> Auxiliary collection for loading blueprints from recipes.csv and creating
    /// them to be stored in RecipesToDisplay </summary>
    public ObservableCollection<RecipeBlueprint> BlueprintsToMake {get;} = new() { };

    /// <summary> Items for selection when choosing an item to add for an entry. See
    /// SelectedItemIndex for how this is loaded.</summary>
    public ObservableCollection<Item> UniqueItems {get;} = new() {};

    /// <summary> A collection of NutritionFacts objects loaded from accounts.csv. Changes
    /// made to this collection result in the collection overwriting into accounts.csv.
    /// Used for selecting accounts for use in loading and making entries for days. </summary>
    public ObservableCollection<NutritionFacts> ListOfAccounts {get;} = new() { };

    public ObservableCollection<DateTimePoint> DaySummaryData {get;} = new() { };

    /// <summary> A collection of strings which is tied to a combobox for selecting which
    /// sections of the page to load. These are the possible values that PurposeChoice
    /// can be. </summary>
    public ObservableCollection<string> PurposeChoices {get;} = new()
    {
        "View single day",
        "Analysis for time range",
        "Manage accounts"
    };

    /// <summary> For choosing from a combobox whether to add a recipe or
    /// item for a single entry. </summary>
    public ObservableCollection<string> ItemAddChoices {get;} = new()
    {
        "Add recipe",
        "Add individual item"
    };

    /// <summary> For choosing what data to display for the graph on the
    /// multi-day summary. </summary>
    public ObservableCollection<string> DisplayChoices {get;} = new()
    {
        "Cost of consumption",
        "Calories",
        "Total fat",
        "Saturated fat",
        "Trans fat",
        "Cholesterol",
        "Sodium",
        "Total carbohydrates",
        "Dietary fiber",
        "Total sugars",
        "Added sugars",
        "Protein",
        "Vitamin D",
        "Calcium",
        "Iron",
        "Potassium"
    };

    /// <summary> Tied to a combobox for choosing which account to load for selecting a
    /// day or list of days. Choosing an item from the associated combobox will change
    /// SelectedAccountIndex, which will call its set function and load the associated
    /// account from ListOfAccounts into the Account variable. </summary>
    public ObservableCollection<string> ListOfAccountNames {get;} = new() { };

    /// <summary> Stores names of groups to display in a combobox. </summary>
    public ObservableCollection<string> Supergroups {get;} = new() {};

    /// <summary> Stores category names to display in a combobox. </summary>
    public ObservableCollection<string> Categories {get;} = new() {};

    /// <summary> Stores item names for display in a combobox.</summary>
    public ObservableCollection<string> UniqueItemNames {get;} = new() {};

    /// <summary> PlanningDay object. Where the current loaded day is. Set when LoadNewDay is called. Its
    /// internal variable of DayExists may be false, meaning it contains no other data. </summary>
    [ObservableProperty]
    private PlanningDay? _selectedDay;

    /// <summary> Recipe to be used in adding an entry.</summary>
    [ObservableProperty]
    private Recipe? _selectedRecipe;

    /// <summary> Selected PlanningEntry object, tied to a ListBox. </summary>
    [ObservableProperty]
    private PlanningEntry? _selectedEntry;

    /// <summary> Item to be used in adding an entry.</summary>
    [ObservableProperty]
    private Item? _selectedItem;

    /// <summary> NutritionFacts object associated with the account which will be used for
    /// loading day information and writing new informtion tied to an account for a day. </summary>
    [ObservableProperty]
    private NutritionFacts? _account;

    /// <summary> NutritionFacts object which contains the total nutrition intake for a day
    /// depending on the planning entries for the day. Displayed in a ItemBox along with its
    /// comparison to account goals when it is in DailyNutritionalDisplay </summary>
    [ObservableProperty]
    private NutritionFacts? _nutritionForDay;

    /// <summary> Used for calculating and displaying percentages of what was consumed
    /// compared to daily goals and limits for the account. </summary>
    [ObservableProperty]
    private NutritionFacts? _comparisonNutrition;

    /// <summary> The starting day from which average and total cost/nutritional info will be
    /// calculated when displaying data for multiple days. Inclusive. Bound input.</summary>
    [ObservableProperty]
    private DateTime? _startingDayChoice;

    /// <summary> The ending day to which average and total cost/nutritional info will be
    /// calculated when displaying data for multiple days. Inclusive. Bound input. </summary>
    [ObservableProperty]
    private DateTime? _endingDayChoice;

    /// <summary> A bound variable for the input of the time a planning entry was consumed. </summary>
    [ObservableProperty]
    private TimeSpan? _timeOfConsumptionInput;

    /// <summary> A bound variable for the input of the name of a recipe or ID of an item
    /// for adding a new plannign entry to a day. </summary>
    [ObservableProperty]
    private string? _nameOrIdInput;

    /// <summary> Variable bound to an input for adding the name of a new account. </summary>
    [ObservableProperty]
    private string? _newAccountName;

    /// <summary> A bound variable for the input of how many servings of an item or recipe were
    /// consumed when adding a new entry to a day. </summary>
    [ObservableProperty]
    private string? _servingsConsumedInput;

    /// <summary> Bound control for displaying the cost of items consumed for a single day. </summary>
    [ObservableProperty]
    private double _priceForDay;

    /// <summary> Variable which controls whether the EditAccount and DeleteAccount functions
    /// can be executed via the CanSubmit function. Should be false by default and only true
    /// if an account from the ListBox tied to ListOfAccounts is selected for editing and
    /// deleting. </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditAccountCommand), nameof(DeleteAccountCommand))]
    private bool _itemSelected;

    /// <summary> Bound variable for controlling if controls for viewing a sinlge day are visible
    /// or not. True means they are visible. </summary>
    [ObservableProperty]
    private bool _viewingSingleDay;

    /// <summary> Bound variable for controlling if controls for viewing data for a span of days
    /// are visible or not. True means they are visible. </summary>
    [ObservableProperty]
    private bool _viewingTimeRange;

    /// <summary> Bound variable for controlling if controls for viewing, adding, editing, or
    /// deleting accounts are visible or not. True means they are visible. </summary>
    [ObservableProperty]
    private bool _addingAccount;

    /// <summary> Bound variable for controlling if choices after choosing an account when
    /// making an entry are visible or not. True means they are visible. Should enable choice
    /// for adding date or date range after. </summary>
    [ObservableProperty]
    private bool _accountChosen;

    /// <summary> Bound variable for controlling if choices after choosing a single date (when
    /// viewing only a sinlge day) are visible or not. True means they are visible. Should
    /// display entries for the day and nutritional intake (if data to display) and controls
    /// for adding new entries. </summary>
    [ObservableProperty]
    private bool _singleDateChosen;

    /// <summary> Bound variable for controlling if contols associated with data for a day
    /// should display (if true), or if text stating there is no data to display should 
    /// appear (if false). </summary>
    [ObservableProperty]
    private bool _dataForChosenDate = true;

    /// <summary> Variable bound to a checkbox for choosing if a new entry for a day is
    /// adding a recipe or a sinlge item. </summary>
    [ObservableProperty]
    private bool _isRecipeInput = false;

    /// <summary> Allows controls for choosing recipes/items for entries visible. </summary>
    [ObservableProperty] 
    private bool _itemAddChoiceMade = false;

    /// <summary> When true, makes category choosing combobox visible.</summary>
    [ObservableProperty]
    private bool _supergroupChosen = false;

    /// <summary> When true, makes items combobox visible. </summary>
    [ObservableProperty]
    private bool _categoryChosen = false;

    /// <summary> When true, makes controls for adding remainder of entry info visibe. </summary>
    [ObservableProperty]
    private bool _itemSelectionMade = false;

    /// <summary> Allows the function for deleting entries to become executable when true.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteEntryCommand))]
    private bool _entrySelected = false;

    /// <summary> Allows controls for reading a summary of a multi-day range to be visible. </summary>
    [ObservableProperty]
    private bool _multiDayLoaded = false;

    /// <summary> See LoadMultipleDays(). Controls whether or not data for empty days should
    /// be displayed in the multi-day summary. </summary>
    [ObservableProperty]
    private bool _excludeEmptyDays = false;
}