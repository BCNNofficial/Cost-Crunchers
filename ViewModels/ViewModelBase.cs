using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Rendering.Composition;
using Avalonia.Utilities;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsvHelper;
using CsvHelper.Configuration.Attributes;
using CsvHelper.Expressions;
using LiveChartsCore.Kernel;
using Microsoft.VisualBasic;

namespace cost_crunchers.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    /// <summary> Causes an error message to display. See below for what to pass
    /// to errorType in order to trigger certain error messages.
    /// <br/><br/>
    /// - fileNotFound, could not locate a csv file. errorSubType: the object
    /// you were trying to retrieve. errorItem: address of object.
    /// <br/>
    /// - doubleParseError, could not convert string to acceptable double.
    /// errorSubType: what the input was for. errorItem: the string that failed to parse.
    /// <br/>
    /// - notUnique, object name is not unique when it needs to be. errorSubType: The
    /// type of object for which the name is taken. errorItem: the non-unique name.
    /// <br/>
    /// - emptyString, string is empty when an input is required. errorSubType: the 
    /// field for which an empty input was not excepted. errorItem: null.
    /// <br/>
    /// - notSelected, an object which could not be null is null. errorSubType: the object
    /// that needed to not be null. errorItem: reason for not being able to be null.
    /// <br/>
    /// - custom, displays whatever is added for errorSubType. errorItem: null.
    /// </summary>
    protected void DisplayError(string errorType, string errorSubType, string? errorItem)
    {
        ErrorMessageIsVisisble = true;

        if (errorType == "fileNotFound")
        {
            ErrorMessageDisplay = "Could not find " + errorItem + " to retrive " + errorSubType
                + ". (1) Was the file moved, or the prorgram itself moved since opening? "
                + "(2) Have any " + errorSubType + " been created yet? If not, the csv file "
                + "may not exist yet, resulting in no data to call.";
        }
        else if (errorType == "doubleParseError")
        {
            ErrorMessageDisplay = "Could not convert \"" + errorItem + "\" to a number for your " + errorSubType
                + " input(s). (1) Make sure your input has no spaces unless it is a mixed number. "
                + "(2) If writing a fraction, make sure a forward slash (/) is used and there are "
                + "no spaces between the slash and the number (e.g. 1/2). (3) If writing a mixed "
                + "number, make sure there is only one space between the whole number and the "
                + "fraction (e.g. 2 1/2). (4) Make sure there are no letters or other non-number "
                + "characters.";
        }
        else if (errorType == "notUnique")
        {
            ErrorMessageDisplay = "There is already a " + errorSubType + " with name " + errorItem
                + ". Please choose a different name or change related conditions so the " + errorSubType
                + " is unique in name.";
        }
        else if (errorType == "emptyString")
        {
            ErrorMessageDisplay = "There is an empty input for your " + errorSubType + " input(s)."
                + " Make sure all sections are filled in unless otherwise specified.";
        }
        else if (errorType == "notSelected")
        {
            ErrorMessageDisplay = "The " + errorSubType + " is not selected for " + errorItem + ".";
        }
        else if (errorType == "custom")
        {
            ErrorMessageDisplay = errorSubType;
        }
    }

    [RelayCommand]
    protected void DismissError()
    {
        ErrorMessageIsVisisble = false;
        ErrorMessageDisplay = "";
    }

    [RelayCommand]
    protected void DisplayInformation(string infoType)
    {
        InfoMessageIsVisible = true;
        InfoMessageDisplay = infoType;

        if (infoType == "filename")
        {
            InfoMessageDisplay = "Input names cannot have the following charcters," + 
            " as the input name is used in creating files: < > : \" / \\ | ? *";
        }
    }

    [RelayCommand]
    protected void DismissInfo()
    {
        InfoMessageIsVisible = false;
        InfoMessageDisplay = "";
    }

    protected string? FindUnsuccessfulParse(List<string?> strings, List<double> doubles)
    {
        if(doubles.Count < strings.Count)
        {
            return strings[doubles.Count];
        }
        return null;
    }


    /// <summary> Static string containing the directory into the local context. </summary>
    public static string LOCAL_PATH = AppContext.BaseDirectory;

    /// <summary> Path to file where Item objects are stored. File name currently "items.csv". </summary>
    public static string ITEMS_FILE = Path.Combine(LOCAL_PATH, "items.csv");
    /// <summary> Path to file where Category objects are stored. File name currently "categories.csv". </summary>
    public static string CATEGORIES_FILE = Path.Combine(LOCAL_PATH, "categories.csv");
    /// <summary> Path to file where Store objects are stored. File name currently "stores.csv". </summary>
    public static string STORES_FILE = Path.Combine(LOCAL_PATH, "stores.csv");
    /// <summary> Path to file where RecipeBlueprint object are stored for creatign Recipe objects
    /// out of. File name currently "recipes.csv". </summary>
    public static string RECIPES_FILE = Path.Combine(LOCAL_PATH, "recipes.csv");
    /// <summary> Path to file name where DayBlueprint objects are stored for creating PlanningDay
    /// objects out of. File name currently "plannerentries.csv". </summary>
    public static string PLANNER_ENTRIES_FILE = Path.Combine(LOCAL_PATH, "plannerentries.csv");
    /// <summary> Path to file name where NutritionFacts objects associated with accounts for tracking
    /// consumption are stored. File name currently "accounts.csv". </summary>
    public static string ACCOUNT_FILE = Path.Combine(LOCAL_PATH, "accounts.csv");

    /// <summary> Directory where images for individual items are stored. Folder name currently
    /// "images". </summary>
    public static string ITEM_IMAGES_FOLDER = Path.Combine(LOCAL_PATH, "images");
    /// <summary> Directory where lists of ingredients in csv files associated with RecipeBlueprint
    /// objects are stored. Folder name currently "ingredientlists". </summary>
    public static string INGREDIENT_LISTS_FOLDER_NAME = "ingredientlists";
    /// <summary> Directory where lists of instructions in csv files associated with RecipeBlueprint
    /// objects are stored. Folder name currently "instructionlists". </summary>
    public static string INSTRUCTION_LISTS_FOLDER_NAME = "instructionlists";
    /// <summary> Directory where lists of entries in csv files associated with DayBlueprint
    /// objects are stored. Folder name currently "entries". </summary>
    public static string PLANNING_ENTRIES_FOLDER_NAME = "entries";

    /// <summary> Collection of strings which represent the different units that items, servings,
    /// ingredients, etc. can be measured in. </summary>
    public ObservableCollection<string> PriceTypes { get; } = new()
    {
        "tsp",
        "tbsp",
        "cup",
        "container",
        "ml",
        "liter",
        "oz",
        "lb",
        "grams",
        "serving"
    };

    /// <summary> A function that takes in an ObservableCollection of strings and returns
    /// a sorted version of that list, alphabetically according to the String.CompareTo
    /// method. Uses a QuickSort algorithm. Recursive. Note that if used to assign a sorted
    /// list to an ObservableColletion variable that will be displayed in axaml, Avalonia
    /// will not know that the ObservableCollection was updated and will not display the
    /// new data. If looking for an updated display, use AlphabetizeStringsAndUpdate. </summary>
    /// <param name="strings">Collection of strings to sort alphabetically.</param>
    /// <returns>Same list of strings, but rearranged alphabetically.</returns>
    protected ObservableCollection<string> AlphabetizeStrings (ObservableCollection<string> strings)
    {
        if (strings.Count <= 0)
        {
            //If an empty collection is given, an empty collection is returned.
            return new ObservableCollection<string> {};
        }
        if (strings.Count == 1)
        {
            //If collection consists of a single string, that string is returned
            return new ObservableCollection<string> {strings[0]};
        }
        if (strings.Count == 2)
        {
            //If strings are the same or the first comes before the second, returns a collection with the same order
            if (strings[0].CompareTo(strings[1]) == 0 || strings[0].CompareTo(strings[1]) < 0)
            {
                Console.WriteLine(strings[0] + " comes before (or is the same as) " + strings[1]);
                return new ObservableCollection<string> {strings[0], strings[1]};
            }
            //Otherwise, the order of the strings is swapped, making alphabetical order
            else
            {
                Console.WriteLine(strings[0] + " comes after " + strings[1]);
                return new ObservableCollection<string> {strings[1], strings[0]};
            }
        }

        /*Reaches this point if there are more than three strings in the passed collection.
        Sorts all the strings into three categories: comes before the first string, after
        the first string, or is the same as the first string.*/
        ObservableCollection<string> split = new ObservableCollection<string> {};
        ObservableCollection<string> lessThan = new ObservableCollection<string> {};
        ObservableCollection<string> greaterThan = new ObservableCollection<string> {};

        //All strings are sorted into the above categories relative to the first string in the collection
        Console.WriteLine(strings[0] + " is the split point.");

        //Puts each string in the appropriate category
        foreach (var record in strings)
        {
            if(strings[0].CompareTo(record) == 0)
            {
                Console.WriteLine(strings[0] + " and " + record + " are the same");
                split.Add(record);
            }
            else if(strings[0].CompareTo(record) > 0)
            {
                Console.WriteLine(record + " comes before " + strings[0]);
                lessThan.Add(record);
            }
            else
            {
                Console.WriteLine(record + " comes after " + strings[0]);
                greaterThan.Add(record);
            }
        }

        Console.WriteLine(" ");
        foreach (var record in lessThan)
        {
            Console.WriteLine("* " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in split)
        {
            Console.WriteLine("* " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in greaterThan)
        {
            Console.WriteLine("* " + record);
        }

        /*Passes the collection of strings that came before and after the first to this
        function, making it recursive. Keeps running instances of this function and
        splitting the original set into finer and finer components until it is 0-2 strings
        long, which are sorted then returned.*/
        Console.WriteLine("Sorting sublists...");
        lessThan = AlphabetizeStrings(lessThan); //Returns all strings that came before the split point, but sorted now
        greaterThan = AlphabetizeStrings(greaterThan); //Returns all strings that came after the split point, but sorted now

        Console.WriteLine(" ");
        foreach (var record in lessThan)
        {
            Console.WriteLine("** " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in split)
        {
            Console.WriteLine("** " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in greaterThan)
        {
            Console.WriteLine("** " + record);
        }

        /*Now adds first the sorted list of all that came before the split point, then all that
        were the same as the split point, then all that came after the split point. Should result
        in a sorted list, as each component was broken down further and sorted as necessary before
        being returned through they layers.*/
        ObservableCollection<string> finalList = new ObservableCollection<string> {};

        foreach(var record in lessThan)
        {
            finalList.Add(record);
        }
        foreach(var record in split)
        {
            finalList.Add(record);
        }
        foreach(var record in greaterThan)
        {
            finalList.Add(record);
        }

        foreach(var record in finalList)
        {
            Console.WriteLine("*** " + record);
        }

        return finalList;
    }
    
    /// <summary> A function that takes in a List of doubles and returns
    /// a sorted version of that list, from least to greatest.
    /// Uses a QuickSort algorithm. Recursive.</summary>
    /// <param name="strings">List of doubles to sort.</param>
    /// <returns>Same list of doubles, but sorted from least to greatest.</returns>
    protected List<double> SortByNumberValue (List<double> values)
    {
        //See AlphabetizeStrings for a step-by-step of how this function works
        if (values.Count <= 0)
        {
            return new List<double> {};
        }
        if (values.Count == 1)
        {
            return new List<double> {values[0]};
        }
        if (values.Count == 2)
        {
            if (values[0] == values[1] || values[0] < values[1])
            {
                Console.WriteLine(values[0] + " comes before (or is the same as) " + values[1]);
                return new List<double> {values[0], values[1]};
            }
            else
            {
                Console.WriteLine(values[0] + " comes after " + values[1]);
                return new List<double> {values[1], values[0]};
            }
        }

        List<double> split = new() {};
        List<double> lessThan = new() {};
        List<double> greaterThan = new() {};

        Console.WriteLine(values[0] + " is the split point.");

        foreach (var record in values)
        {
            if(values[0] == record)
            {
                Console.WriteLine(values[0] + " and " + record + " are the same");
                split.Add(record);
            }
            else if(values[0] > record)
            {
                Console.WriteLine(record + " comes before " + values[0]);
                lessThan.Add(record);
            }
            else
            {
                Console.WriteLine(record + " comes after " + values[0]);
                greaterThan.Add(record);
            }
        }

        Console.WriteLine(" ");
        foreach (var record in lessThan)
        {
            Console.WriteLine("* " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in split)
        {
            Console.WriteLine("* " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in greaterThan)
        {
            Console.WriteLine("* " + record);
        }

        Console.WriteLine("Sorting sublists...");
        lessThan = SortByNumberValue(lessThan);
        greaterThan = SortByNumberValue(greaterThan);

        Console.WriteLine(" ");
        foreach (var record in lessThan)
        {
            Console.WriteLine("** " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in split)
        {
            Console.WriteLine("** " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in greaterThan)
        {
            Console.WriteLine("** " + record);
        }

        List<double> finalList = new() {};

        foreach(var record in lessThan)
        {
            finalList.Add(record);
        }
        foreach(var record in split)
        {
            finalList.Add(record);
        }
        foreach(var record in greaterThan)
        {
            finalList.Add(record);
        }

        foreach(var record in finalList)
        {
            Console.WriteLine("*** " + record);
        }

        return finalList;
    }

    /// <summary> A function that takes in a List of DateTimeOffset variables and returns
    /// a sorted version of that list, from earliest to latest.
    /// Uses a QuickSort algorithm. Recursive.</summary>
    /// <param name="strings">List of DateTimeOffset variables to sort.</param>
    /// <returns>Same list of DateTimeOffset variables, but sorted from earliest to latest.</returns>
    protected List<DateTimeOffset> SortByDateValue (List<DateTimeOffset> values)
    {
        //See AlphabetizeStrings for a step-by-step of how this function works
        if (values.Count <= 0)
        {
            return new List<DateTimeOffset> {};
        }
        if (values.Count == 1)
        {
            return new List<DateTimeOffset> {values[0]};
        }
        if (values.Count == 2)
        {
            if (values[0] == values[1] || values[0] < values[1])
            {
                Console.WriteLine(values[0] + " comes before (or is the same as) " + values[1]);
                return new List<DateTimeOffset> {values[0], values[1]};
            }
            else
            {
                Console.WriteLine(values[0] + " comes after " + values[1]);
                return new List<DateTimeOffset> {values[1], values[0]};
            }
        }

        List<DateTimeOffset> split = new() {};
        List<DateTimeOffset> lessThan = new() {};
        List<DateTimeOffset> greaterThan = new() {};

        Console.WriteLine(values[0] + " is the split point.");

        foreach (var record in values)
        {
            if(values[0] == record)
            {
                Console.WriteLine(values[0] + " and " + record + " are the same");
                split.Add(record);
            }
            else if(values[0] > record)
            {
                Console.WriteLine(record + " comes before " + values[0]);
                lessThan.Add(record);
            }
            else
            {
                Console.WriteLine(record + " comes after " + values[0]);
                greaterThan.Add(record);
            }
        }

        Console.WriteLine(" ");
        foreach (var record in lessThan)
        {
            Console.WriteLine("* " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in split)
        {
            Console.WriteLine("* " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in greaterThan)
        {
            Console.WriteLine("* " + record);
        }

        Console.WriteLine("Sorting sublists...");
        lessThan = SortByDateValue(lessThan);
        greaterThan = SortByDateValue(greaterThan);

        Console.WriteLine(" ");
        foreach (var record in lessThan)
        {
            Console.WriteLine("** " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in split)
        {
            Console.WriteLine("** " + record);
        }
        Console.WriteLine(" ");
        foreach (var record in greaterThan)
        {
            Console.WriteLine("** " + record);
        }

        List<DateTimeOffset> finalList = new() {};

        foreach(var record in lessThan)
        {
            finalList.Add(record);
        }
        foreach(var record in split)
        {
            finalList.Add(record);
        }
        foreach(var record in greaterThan)
        {
            finalList.Add(record);
        }

        foreach(var record in finalList)
        {
            Console.WriteLine("*** " + record);
        }

        return finalList;
    }

    /// <summary> Returns an Item object with the unique identifier passed. Specifically
    /// it returns the object from items.csv with the most recent PurchaseDate value. </summary>
    /// <param name="ID">Unique identifier of Item with most recent purchase date to find.</param>
    /// <returns>The Item with the most recent purchase date that has a matching ID number.</returns>
    protected Item? GetMostRecentItem (int ID)
    {
        if(File.Exists(ITEMS_FILE))
        {
            Item? mostRecentItem = null;

            using(StreamReader reader = new(ITEMS_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();

                foreach(var record in records)
                {
                    if(record.UniqueIdentifier == ID)
                    {
                        if(mostRecentItem == null) {mostRecentItem = record;}
                        else if (record.PurchaseDate > mostRecentItem.PurchaseDate)
                        {
                            mostRecentItem = record;
                        }
                    }
                }
            }

            return mostRecentItem;
        }
        else
        {
            DisplayError("fileNotFound", "items", ITEMS_FILE);
            return null;
        }
    }

    /// <summary> Returns the group name of the passed category. Category
    /// names are unique, so it can only return one group. </summary>
    /// <param name="category">Category name to find group name it is contained within.</param>
    /// <returns>The name of the group that the category is contained in.</returns>
    protected string? GetGroupFromCategory (string category)
    {
        if (File.Exists(CATEGORIES_FILE))
        {
            using(StreamReader reader = new(CATEGORIES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Category>();

                foreach (var record in records)
                {
                    if(record.Name == category)
                    {
                        return record.Supergroup;
                    }
                }

                return null;
            }
        }
        else
        {
            DisplayError("fileNotFound", "categories", CATEGORIES_FILE);
            return null;
        }
    }
    
    //https://stackoverflow.com/questions/13903621/convert-a-text-fraction-to-a-decimal
    /// <summary>
    /// Takes in a string and writes the equivalent double value to what was passed for
    /// the out variable. Can accept decimal, fraction, or mixed number (no spaces except
    /// for one between the whole number and fraction for a mixed number).
    /// </summary>
    /// <param name="s">String to parse as a double.</param>
    /// <param name="d">The variable to which the double value will be saved.</param>
    /// <returns>True if parsing was successful. Fasle otherwise.</returns>
    protected bool TryParse2 (string? s, out double d)
    {
        if (s == null) {d = 0; return true;}
        if (Double.TryParse(s, out d))
        {
            return true;
        }

        string[] split = s.Split(new char[] {' ', '/'});

        if(split.Length == 2 || split.Length == 3)
        {
            int a, b;

            if (int.TryParse(split[0], out a) && int.TryParse(split[1], out b))
            {
                if(split.Length == 2)
                {
                    d = (double)a / b;
                    Console.WriteLine(d);
                    return true;
                }

                int c;

                if (int.TryParse(split[2], out c))
                {
                    d = a + (double)b/c;
                    Console.WriteLine(d);
                    return true;
                }
            }
        }

        Console.WriteLine("Invalid format for passed double");
        return false;
    }
    
    /// <summary>A function that takes in a reference to a double and changes its value
    /// based on what units it is already in and what units it will be converted into.
    /// The first passed string is the units the passed ref double is already in, and the
    /// second string is the units you plan to convert it into.</summary>
    /// <param name="unit1">The units to be converted from; the units of the ref double
    /// passed.</param>
    /// <param name="unit2">The units to convert to, or the units you want the ref double
    /// to be in.</param>
    /// <param name="unit1Amount">A reference to the variable whose value will be changed
    /// from a measurement using the units of unit1 to an equivalent amount using measurements
    /// from unit2. In other words, the input here will be converted into the desired units listed
    /// in the second string parameter.</param>
    /// <returns>True if a conversion was successful and the value of unit1Amount was
    /// altered. False if no available conversion between unit1 and unit2 could be found
    /// and unit1Amount remains unaltered.</returns>
    protected bool ConvertUnits (string unit1, string unit2, ref double unit1Amount)
    {
        Console.WriteLine("Converting " + unit1 + " to " + unit2 + " with " + unit1Amount + " passed");
        //If the units are the same, then there is no conversion to be made. Returns true
        //indicating that there was no error.
        if (unit1 == unit2)
        {
            return true;
        }
        //Options for converting lb into different weight measurements.
        if (unit1 == "lb")
        {
            if (unit2 == "oz")
            {
                unit1Amount *= 16.0;
                return true;
            }
            if (unit2 == "grams")
            {
                unit1Amount *= 453.592;
                return true;
            }
        }
        //Options for converting oz into different weight measurements.
        if (unit1 == "oz")
        {
            if (unit2 == "lb")
            {
                unit1Amount *= 1.0 / 16.0;
                return true;
            }
            if (unit2 == "grams")
            {
                unit1Amount *= 28.3495;
                return true;
            }
        }
        //Options for converting grams into different weight measurements
        if (unit1 == "grams")
        {
            if (unit2 == "lb")
            {
                unit1Amount *= 0.00220462;
                return true;
            }
            if (unit2 == "oz")
            {
                unit1Amount *= 0.0625;
                return true;
            }
        }
        //Options for convering ml into different volume measurements
        if (unit1 == "ml")
        {
            if (unit2 == "tsp")
            {
                unit1Amount *= 1.0 / 5.0;
                return true;
            }
            if (unit2 == "tbsp")
            {
                unit1Amount *= 1.0 / 15.0;
                return true;
            }
            if (unit2 == "cup")
            {
                unit1Amount *= 1.0 / 240.0;
                return true;
            }
            if (unit2 == "liter")
            {
                unit1Amount *= 1.0 / 1000.0;
                return true;
            }
        }
        //Options for converting tsp into different volume measurements
        if (unit1 == "tsp")
        {
            if (unit2 == "tbsp")
            {
                Console.WriteLine("tsp to tbsp");
                unit1Amount *= 1.0 / 3.0;
                return true;
            }
            if (unit2 == "cup")
            {
                unit1Amount *= 1.0 / 48.0;
                return true;
            }
            if (unit2 == "ml")
            {
                unit1Amount *= 5.0;
                return true;
            }
            if (unit2 == "liter")
            {
                unit1Amount *= 5.0 / 1000.0;
                return true;
            }
        }
        //Options for converting tbsp into different volume measurements.
        if (unit1 == "tbsp")
        {
            if (unit2 == "tsp")
            {
                unit1Amount *= 3.0;
                return true;
            }
            if (unit2 == "cup")
            {
                unit1Amount *= 1.0 / 16.0;
                return true;
            }
            if (unit2 == "ml")
            {
                unit1Amount *= 15.0;
                return true;
            }
            if (unit2 == "liter")
            {
                unit1Amount *= 15.0 / 1000.0;
                return true;
            }
        }
        //Options for converting cups into different volume measurements.
        if (unit1 == "cup")
        {
            if (unit2 == "tsp")
            {
                unit1Amount *= 48.0;
                return true;
            }
            if (unit2 == "tbsp")
            {
                unit1Amount *= 16.0;
                return true;
            }
            if (unit2 == "ml")
            {
                unit1Amount *= 240.0;
                return true;
            }
            if (unit2 == "liter")
            {
                unit1Amount *= 240.0 / 1000.0;
                return true;
            }
        }
        //Options for coverting liters into different volume measurements
        if (unit1 == "liter")
        {
            if (unit2 == "ml")
            {
                unit1Amount *= 1000.0;
                return true;
            }
            if (unit2 == "tsp")
            {
                unit1Amount *= 1000.0 / 5.0;
                return true;
            }
            if (unit2 == "tbsp")
            {
                unit1Amount *= 1000.0 / 15.0;
                return true;
            }
            if (unit2 == "cup")
            {
                unit1Amount *= 1000.0 / 240.0;
                return true;
            }
        }
        /*If the unit to be converted (unit1) didn't match with any programmed conversions,
        or didn't have any available conversions into the desired conversion (unit 2), then
        the code below is reached and the function returns false.*/
        return false;
    }

    /// <summary>
    /// Uses the TryParse2 function to convert a list of string values to a list of
    /// double values, which is saved to the list for which the reference was passed.
    /// Will abort once an unsuccessful conversion occurs.
    /// </summary>
    /// <param name="strings">The list of strings to parse as doubles.</param>
    /// <param name="doubles">A reference to the list where the parsed doubles will be saved.</param>
    /// <returns>True if all strings were successfully converted to doubles. False otherwise.</returns>
    protected bool ConvertStringsToDoubles (List<string?> strings, ref List<double> doubles)
    {
        doubles.Clear();
        foreach (var record in strings)
        {
            double currentDouble;
            //Applies TryParse2 on each. If a conversion is not successful, returns false early
            if(TryParse2(record, out currentDouble))
            {
                doubles.Add(currentDouble);
            }
            else
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Checks to make sure every object in the passed list of strings is
    /// not null or an empty string.</summary>
    /// <param name="strings">List of strings to check.</param>
    /// <returns>True if none of the strings are null or an empty string. False otherwise.</returns>
    protected bool CheckForAllNonEmptyStrings (List<string?> strings)
    {
        for(int i = 0; i < strings.Count; i++)
        {
            //Checks each strings and returns false early if equal to null or an empty string
            if (strings[i] == null || strings[i] == "")
            {
                return false;
            }
        }
        return true;
    }

    /// <summary> Checks to make sure an instance of an Item is adequately unique. If id
    /// is null, it makes sure two unique items do not share the same name and purchase
    /// location. If an id is provided, it checks to make sure, when editing an item,
    /// that it isn't edited to have the same name and purchase location as another item.</summary>
    /// <param name="name">The name of the new or edited item.</param>
    /// <param name="purchaseLocation">The purchase location of the new or edited item.</param>
    /// <param name="id">The id of the item being edited. Let this be null if using to check
    /// for unique name and store of a new item being created.</param>
    /// <returns>False if either there is another item with the same name and purchase store or
    /// if item is being edited to another item with the same name and store. True otherwise.</returns>
    protected bool CheckForItemUniqueness (string name, string purchaseLocation, int? id)
    {
        //Makes sure the file can be found first
        if(File.Exists(ITEMS_FILE))
        {
            using(StreamReader reader = new(ITEMS_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();

                foreach (var record in records)
                {
                    /*If ID is null, then only a match between the name and purchase location needs to be
                    found to return false, as is not unique. If ID is not null, then there additionally needs
                    to be a mismatch between the two Items with identical names and purchase locations.
                    This is because the only Items that should have the same name and purchase store are
                    those with the same ID.*/
                    if (record.Name == name && record.PurchaseStore == purchaseLocation && (record.UniqueIdentifier != id || id == null))
                    {
                        return false;
                    }
                }

                return true;
            }
        }
        else
        {
            return true;
        }
    }

    /// <summary> Checks to make sure a string does not contain charactes that would
    /// make for an invalid file name.</summary>
    /// <param name="s">The string to test</param>
    /// <returns>True if the string can be included in a file name without generating
    /// an error. False otherwise.</returns>
    protected bool CheckForValidFileName (string s)
    {
        if (s.Contains("<") || s.Contains(">"))
        {
            return false;
        }
        if (s.Contains(":") || s.Contains("|"))
        {
            return false;
        }
        if (s.Contains("/") || s.Contains("\\"))
        {
            return false;
        }
        if (s.Contains("?") || s.Contains("*"))
        {
            return false;
        }
        if (s.Contains("\""))
        {
            return false;
        } 

        return true;
    }
    
    /// <summary> Takes in an ObservableCollection of strings and rearranges them so they
    /// are in alphabetical order. Use this function if the ObservableCollection needs to
    /// be displayed in axaml after being sorted. Uses a QuickSort algorithm. </summary>
    /// <param name="strings">The strings to be sorted. Will make the change to the
    /// passed variable itself.</param>
    protected void AlphabetizeStringsAndUpdate (ObservableCollection<string> strings)
    {
        //Essentailly, writes all contents to a temporary collection, then adds items
        //back one at a time to guarantee Avalonia detects an update in the collection.
        ObservableCollection<string> temp = strings;
        temp = AlphabetizeStrings(temp);
        strings.Clear();
        foreach (var record in temp)
        {
            strings.Add(record);
        }
    }

    /// <summary> Takes in an ObservableCollection of strings and adds all existing
    /// supergroup names. Will overwrite if there is data in the ObservableCollection.
    /// Will yield data in first to last added. </summary>
    /// <param name="supergroups">Place to store supergroup names.</param>
    protected void GetSupergroups (ObservableCollection<string> supergroups)
    {
        if (File.Exists(CATEGORIES_FILE))
        {
            supergroups.Clear();//Makes sure the list is empty so clones aren't added

            using(StreamReader reader = new(CATEGORIES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Category>();

                foreach (var record in records)
                {
                    //Makes sure it doesn't attempt to add a null string
                    if (record.Supergroup == null) {Console.WriteLine(record.Name + " has no supergroup!"); continue;}

                    //If list is empty, then we don't need to worry about adding clones, so we add and skip to the next iteration of the loop
                    if (supergroups.Count <= 0) {supergroups.Add(record.Supergroup); continue;}

                    bool unique = true; //Each supergroup is assumed to be unique until proven otherwise

                    /*We need to check we haven't already added a supergrouop name. This is becase
                    categories are stored in categories.csv, and multiple categories have the same
                    group name, so if we just add the group name of each category, there will be lots
                    of duplicates, so we check the current group against what's already included and
                    designate if a group is not unique and shouldn't be added*/
                    foreach (var record2 in supergroups)
                    {
                        if (record.Supergroup == record2)
                        {
                            unique = false;
                            break;
                        }
                    }

                    //only adds if it wasn't already found in the collection
                    if (unique)
                    {
                        supergroups.Add(record.Supergroup);
                    }
                }
            } 
        }
        else
        {
            //DisplayError("fileNotFound", "Supergroups", CATEGORIES_FILE);
        }
    }
    
    /// <summary> Takes in a supergroup name and finds all the category names within
    /// that supergroup, storing them in the passed ObservableCollection of strings.
    /// Order given is whatever order they are found in. </summary>
    /// <param name="supergroup">The supergroup name to get all included categories.</param>
    /// <param name="categories">Where the category names will be stored.</param>
    protected void GetCategoriesInSupergroup (string supergroup, ObservableCollection<string> categories)
    {
        if (File.Exists(CATEGORIES_FILE))
        {
            categories.Clear();

            using(StreamReader reader = new(CATEGORIES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Category>();

                foreach (var record in records)
                {
                    //Just to make sure we don't try and call a null var and crash
                    if (record.Name == null) {Console.WriteLine("Category with no name found!"); continue;}
                    //If the category is inlcuded in the passed supergroup, the category name is added
                    if (record.Supergroup == supergroup)
                    {
                        categories.Add(record.Name);
                    }
                }
            }
        }
        else
        {
            DisplayError("fileNotFound", "Category", CATEGORIES_FILE);
        }
    }
    
    /// <summary>Takes in a category name and finds all items in that category, saving
    /// them to the passed ObservableCollection of item names. Order is whatever order
    /// they were found in.</summary>
    /// <param name="category">The category name to find all items in.</param>
    /// <param name="uniqueItems">The place to save all found items.</param>
    protected void GetUniqueItemsInCategory (string category, ObservableCollection<Item> uniqueItems)
    {
        if (File.Exists(ITEMS_FILE))
        {
            uniqueItems.Clear();//Makes sure collection of items is empty so clones aren't added

            using (StreamReader reader = new(ITEMS_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();

                //We will look at each item and make sure it is (1) in the passed category and
                //(2) hasn't been added yet
                foreach (var record in records)
                {
                    //first check is making sure the item is in the category
                    if(record.Category == category)
                    {
                        //If no items added yet, then there can be no duplicates
                        if (uniqueItems.Count <= 0) {uniqueItems.Add(record); continue;}

                        bool unique = true;

                        //Checks current item against all items already in the collection
                        for (int i = 0; i < uniqueItems.Count; i++)
                        {
                            if (record.UniqueIdentifier == uniqueItems[i].UniqueIdentifier)
                            {
                                /*If there is a match in ID, then the code checks to see which
                                one was added most recent and thus has the most recent info.
                                If the current one is more recent, it overwrites the previous.*/
                                if (record.PurchaseDate > uniqueItems[i].PurchaseDate)
                                {
                                    uniqueItems[i] = record;
                                }
                                unique = false;
                                break;
                            }
                        }

                        if (unique)
                        {
                            //Adds if in category and there were no items with matching ID already included
                            uniqueItems.Add(record); 
                        }
                    }
                }
            }
        }
        else
        {
            DisplayError("fileNotFound", "Item", ITEMS_FILE);
        }
    }

    /// <summary> Gets a list of all stores as strings that can be used in such things
    /// as a combobox, saving them to the passed ObservableCollection. </summary>
    /// <param name="stores">Where store names are saved.</param>
    protected void GetStoresAsStringList (ObservableCollection<string> stores)
    {
        if (File.Exists(STORES_FILE))
        {
            using (StreamReader reader = new StreamReader(STORES_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {                                
                var records = csv.GetRecords<Store>();//Pulls all objects from the csv (assuming they are Store) into collection

                stores.Clear();//Clears the StoresSaved collection so repeat entries aren't added
                foreach (var record in records)//Copies all read record to a collection bound in the axaml
                {
                    if(record.Name == null) {continue;}
                    stores.Add(record.Name);
                }

                AlphabetizeStringsAndUpdate(stores);                        
            }
        }
        else
        {
            //DisplayError("fileNotFound", "Stores", STORES_FILE);
        }
    }

    /// <summary> Bound variable to DateTimePicker control for choosing date of purchase. </summary>
    [ObservableProperty]
    private DateTime? _purchaseDateTimeInput;

    /// <summary> Bound variabel to control for choosing name of new item. </summary>
    [ObservableProperty]
    private string? _nameInput;

    /// <summary> Bound variable to control for choosing the price of a new item
    /// or price point. </summary>
    [ObservableProperty]
    private string? _priceInput;

    /// <summary> Bound variable to combobox control for choosing units for
    /// deciding the cost of the item relative to units. </summary>
    [ObservableProperty]
    private string? _priceTypeInput;

    /// <summary> Bouud variable to combobox for choosing what store an
    /// item was purchased at. Also bound to textbox for adding the name
    /// of a new store. </summary>
    [ObservableProperty]
    private string? _purchaseLocationInput;

    /// <summary> Bound variable to combobox for choosing what category
    /// an item falls into. </summary>
    [ObservableProperty]
    private string? _categoryInput;

    /// <summary> The units measuring the servings size. So if ServingSizeInput is 150, and this
    /// unit is grams, then the serving size is 150g per serving. </summary>
    [ObservableProperty]
    private string? _servingSizeUnitInput;

    /// <summary> Bound variable for input of servings per "unit", with the unit being whatever
    /// the price is measured in terms of (so if this variable is 20, and the item price is $7.50
    /// per pound, then there are 20 servings in a pound). </summary>
    [ObservableProperty]
    private string? _servingsPerUnitInput;

    /// <summary> Bound variable for the amount of units measuring a servings size. So if this
    /// unit it 150, and ServingSizeUnitInput is "g", then the serving size is 150g per serving. </summary>
    [ObservableProperty]
    private string? _servingSizeInput;

    /// <summary> Bound variable for input of the amount of calories in a serving of an item. </summary>
    [ObservableProperty]
    private string? _caloriesInput;

    /// <summary> Bound variable for the input of the total amount of fat in a serving of an item. </summary>
    [ObservableProperty]
    private string? _totalFatInput;

    /// <summary> Bound variable for the input of the amount of saturated fat in a serving of an item. </summary>
    [ObservableProperty]
    private string? _saturatedFatInput;

    /// <summary> Bound variable for the input of the amount of trans fat in a serving of an item. </summary>
    [ObservableProperty]
    private string? _transFatInput;

    /// <summary> Bound variable for the input of the amount of cholesterol in a serving of an item. </summary>
    [ObservableProperty]
    private string? _cholesterolInput;

    /// <summary> Bound variable for the input of the amount of sodium in a serving of an item. </summary>
    [ObservableProperty]
    private string? _sodiumInput;

    /// <summary> Bound variable for the input of the total amount of carbohydrates in a serving of an item. </summary>
    [ObservableProperty]
    private string? _totalCarbohydratesInput;

    /// <summary> Bound variable for the input of the amount of dietary fiber in a serving of an item. </summary>
    [ObservableProperty]
    private string? _dietaryFiberInput;

    /// <summary> Bound variable for the input of the total amount of sugar in a serving of an item.
    /// This is the only item that doesn't have a recommended amount for nutritional intake.</summary>
    [ObservableProperty]
    private string? _totalSugarsInput;

    /// <summary> Bound variable for the input of the total amount of added sugar in a serving of an item. </summary>
    [ObservableProperty]
    private string? _addedSugarsInput;

    /// <summary> Bound variable for the input of the total amount of protein in a serving of an item. </summary>
    [ObservableProperty]
    private string? _proteinInput;

    /// <summary> Bound variable for the input of the total amount of vitamin D in a serving of an item. </summary>
    [ObservableProperty]
    private string? _vitaminDInput;

    /// <summary> Bound variable for the input of the total amount of calcium in a serving of an item. </summary>
    [ObservableProperty]
    private string? _calciumInput;

    /// <summary> Bound variable for the input of the amount of iron in a serving of an item. </summary>
    [ObservableProperty]
    private string? _ironInput;

    /// <summary> Bound variable for the input of the amount of potassium in a serving of an item. </summary>
    [ObservableProperty]
    private string? _potassiumInput;

    [ObservableProperty]
    private string? _errorMessageDisplay;

    [ObservableProperty]
    private bool _errorMessageIsVisisble = false;

    [ObservableProperty]
    private string? _infoMessageDisplay;

    [ObservableProperty]
    private bool _infoMessageIsVisible = false;
}

/// <summary> An object that contains its name and the supergroup it is within. Can be
/// stored within csv files. </summary>
public class Category
{
    /// <summary> The name of the category. </summary>
    public string? Name { get; set;}
    /// <summary> The supergroup which this category belongs to. </summary>
    public string? Supergroup { get; set;}

    /// <summary> A constructor which sets the name and supergroup of the category. </summary>
    /// <param name="Name">The name of the group.</param>
    /// <param name="Supergroup">The supergroup which the category falls into.</param>
    public Category(string? Name, string? Supergroup)
    {
        this.Name = Name;
        this.Supergroup = Supergroup;
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality(Category comparison)
    {
        if (Name != comparison.Name)
        {
            return false;
        }
        if (Supergroup != comparison.Supergroup)
        {
            return false;
        }
        return true;
    }
}

/// <summary> An object that contains the name of a store and its address broken into
/// several different variables. Can be stored within csv files. </summary>
public class Store
{
    /// <summary> The name of the store. </summary>
    public string? Name { get; set;}

    /// <summary> The first line of the store's address. </summary>
    public string? Street1 { get; set;}

    /// <summary> The second line (if applicable) of the store's address. </summary>
    public string? Street2 { get; set;}

    /// <summary> The city of the store. </summary>
    public string? City { get; set;}

    /// <summary> The state (or equivalent) of the store. </summary>
    public string? State { get; set;}

    /// <summary> The zip code (or equivalent) of the store. </summary>
    public string? ZipCode {get; set;}

    /// <summary> A constructor which sets the class members of the object based on what
    /// is passed into the constructor. </summary>
    /// <param name="Name">The name of the store.</param>
    /// <param name="Street1">The first line of the store's address.</param>
    /// <param name="Street2">The second line (if applicable) of the store's address.</param>
    /// <param name="City">The city of the store.</param>
    /// <param name="State">The state (or equivalent) of the store.</param>
    /// <param name="ZipCode">The zip code (or equivalent) of the store.</param>
    public Store(string? Name, string? Street1, string? Street2, string? City, string? State, string? ZipCode)
    {
        this.Name = Name;
        this.Street1 = Street1;
        this.Street2 = Street2;
        this.City = City;
        this.State = State;
        this.ZipCode = ZipCode;
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality(Store comparison)
    {
        if (Name != comparison.Name)
        {
            return false; 
        }
        if (Street1 != comparison.Street1)
        {
            return false;
        }
        if (Street2 != comparison.Street2)
        {
            return false;
        }
        if (City != comparison.City)
        {
            return false;
        }
        if (State != comparison.State)
        {
            return false;
        }
        if (ZipCode != comparison.ZipCode)
        {
            return false;
        }
        return true;
    }
}

/// <summary> An object which contains the name, price information, date and location of
/// purchase, the category it falls into, an image link if one is provided, and nutritional
/// information. One of the building blocks for Recipe and PlanningDay objects for tracking
/// food cost and nutritional intake in various different situations. Can be stored within
/// csv files. </summary>
public class Item
{
    /// <summary> ID for the item. Will be different between items with distinct names,
    /// purchse stores, nutritional info, etc., and will be the same between price points
    /// for the same item (differ only in price and purchase date). </summary>
    public int UniqueIdentifier { get; set;}

    /// <summary> The name of the item. May be the same between unique items (items with
    /// different UniqueIdentifiers). </summary>
    public string? Name { get; set;}
    /// <summary> The price of the item. May differ between price points. </summary>
    public double Price { get; set;}
    /// <summary> The amount of unit for which the cost is relevant. For example, if
    /// the price of the item is "$1.50 per lb", the PriceType is lb. </summary>
    public string? PriceType { get; set;}
    /// <summary> The date of purchase. Will likely differ between price points. </summary>
    public DateTimeOffset? PurchaseDate { get; set;}
    /// <summary> The store from which the item was purchased. </summary>
    public string? PurchaseStore { get; set;}

    /// <summary> The name of the category the item falls into. </summary>
    public string? Category { get; set; }
    /// <summary> The file name of the image associated with the item. </summary>
    public string? ImageLink { get; set; }

    /// <summary> Nutritional servings per purchasable quantity (with that quantity
    /// given by the value of PriceType). Thus, if this value is 20 and PriceType is
    /// "container", there are 20 servings per container. </summary>
    public double? ServingsPerUnit { get; set;}
    /// <summary> The amount of a unit in each serving. The unit is given by ServingSize,
    /// so if ServingSize is 2 and ServingSizeUnit is "tsp", then one serving is 2 tsp. </summary>
    public double? ServingSize { get; set;}
    /// <summary> The unit in which servings are measured. The unit is given by ServingSize,
    /// so if ServingSize is 2 and ServingSizeUnit is "tsp", then one serving is 2 tsp. </summary>
    public string? ServingSizeUnit { get; set;}
    /// <summary> The number of calories per serving of the item. </summary>
    public double? Calories { get; set;}
    /// <summary> The amount of total fat (in grams) per serving of the item. </summary>
    public double? TotalFat { get; set;}
    /// <summary> The amount of saturated fat (in grams) per serving of the item. </summary>
    public double? SaturatedFat { get; set;}
    /// <summary> The amount of trans fat (in grams) per serving of the item. </summary>
    public double? TransFat { get; set;}
    /// <summary> The amount of cholesterol (in mg) per serving of the item. </summary>
    public double? Cholesterol { get; set;}
    /// <summary> The amount of sodium (in mg) per serving of the item. </summary>
    public double? Sodium { get; set;}
    /// <summary> The amount of total carbohydrates (in grams) per serving of the item. </summary>
    public double? TotalCarbohydrates { get; set;}
    /// <summary> The amount of dietary fiber (in grams) per serving of the item. </summary>
    public double? DietaryFiber { get; set;}
    /// <summary> The amount of total sugars (in grams) per serving of the item. </summary>
    public double? TotalSugars { get; set;}
    /// <summary> The amount of added sugars (in grams) per serving of the item. </summary>
    public double? AddedSugars { get; set;}
    /// <summary> The amount of protein (in grams) per serving of the item. </summary>
    public double? Protein { get; set;}
    /// <summary> The amount of vitamin D (in mcg) per serving of the item. </summary>
    public double? VitaminD { get; set;}
    /// <summary> The amount of calcium (in mg) per serving of the item. </summary>
    public double? Calcium { get; set;}
    /// <summary> The amount of iron (in mg) per serving of the item. </summary>
    public double? Iron { get; set;}
    /// <summary> The amount of potassium (in mg) per serving of the item. </summary>
    public double? Potassium { get; set;}

    /// <summary> A constructor meant to be used exclusively for reading from csv files
    /// for creating objects, but can be used to create a new Item while passing a variable
    /// for every single class member. </summary>
    public Item(int UniqueIdentifier, 
                string? Name, 
                double Price, 
                string? PriceType, 
                DateTimeOffset? PurchaseDate, 
                string? PurchaseStore, 
                string? Category, 
                string? ImageLink,
                double? ServingsPerUnit, double? ServingSize, double? Calories, 
                double? TotalFat, double? SaturatedFat, double? TransFat,
                double? Cholesterol, double? Sodium, double? TotalCarbohydrates,
                double? DietaryFiber, double? TotalSugars, double? AddedSugars,
                double? Protein, double? VitaminD, double? Calcium,
                double? Iron, double? Potassium, string? ServingSizeUnit)
    {
        this.UniqueIdentifier = UniqueIdentifier;
        this.Name = Name;
        this.Price = Price;
        this.PriceType = PriceType;
        this.PurchaseDate = PurchaseDate;
        this.PurchaseStore = PurchaseStore;
        this.Category = Category;
        this.ImageLink = ImageLink;

        this.ServingsPerUnit = ServingsPerUnit;
        this.ServingSize = ServingSize;
        this.Calories = Calories;
        this.TotalFat = TotalFat;
        this.SaturatedFat = SaturatedFat;
        this.TransFat = TransFat;
        this.Cholesterol = Cholesterol;
        this.Sodium = Sodium;
        this.TotalCarbohydrates = TotalCarbohydrates;
        this.DietaryFiber = DietaryFiber;
        this.TotalSugars = TotalSugars;
        this.AddedSugars = AddedSugars;
        this.Protein = Protein;
        this.VitaminD = VitaminD;
        this.Calcium = Calcium;
        this.Iron = Iron;
        this.Potassium = Potassium;

        this.ServingSizeUnit = ServingSizeUnit;
    }

    /// <summary> A constructor for creating an Item without any nutritional information,
    /// accepting an ID, name, price, units per price point, date of purchase, location
    /// of purchase, category of the item, and the image file name. </summary>
    /// <param name="UniqueIdentifier">ID for the item. Will be different between items with distinct names,
    /// purchse stores, nutritional info, etc., and will be the same between price points
    /// for the same item (differ only in price and purchase date).</param>
    /// <param name="Name">The name of the item. May be the same between unique items (items with
    /// different UniqueIdentifiers)</param>
    /// <param name="Price">The price of the item. May differ between price points.</param>
    /// <param name="PriceType">The amount of unit for which the cost is relevant. For example, if
    /// the price of the item is "$1.50 per lb", the PriceType is lb.</param>
    /// <param name="PurchaseDate">The date of purchase. Will likely differ between price points.</param>
    /// <param name="PurchaseStore">The store from which the item was purchased.</param>
    /// <param name="Category">The name of the category the item falls into.</param>
    /// <param name="ImageLink">The file name of the image associated with the item.</param>
    public Item(int UniqueIdentifier, string? Name, double Price, string? PriceType, DateTimeOffset? PurchaseDate, string? PurchaseStore, string? Category, string? ImageLink)
    {
        this.UniqueIdentifier = UniqueIdentifier;
        this.Name = Name;
        this.Price = Price;
        this.PriceType = PriceType;
        this.PurchaseDate = PurchaseDate;
        this.PurchaseStore = PurchaseStore;
        this.Category = Category;
        this.ImageLink = ImageLink;
    }

    /// <summary> A method which loads passed values into class members associated with the
    /// nutritional informtion of an object. See summary of class members for a description
    /// of what should be passed and the units of each class member. </summary>
    public void LoadNutrition (double? ServingsPerUnit, double? ServingSize, double? Calories, 
                               double? TotalFat, double? SaturatedFat, double? TransFat,
                               double? Cholesterol, double? Sodium, double? TotalCarbohydrates,
                               double? DietaryFiber, double? TotalSugars, double? AddedSugars,
                               double? Protein, double? VitaminD, double? Calcium,
                               double? Iron, double? Potassium, string? ServingSizeUnit)
    {
        this.ServingsPerUnit = ServingsPerUnit;
        this.ServingSize = ServingSize;
        this.Calories = Calories;
        this.TotalFat = TotalFat;
        this.SaturatedFat = SaturatedFat;
        this.TransFat = TransFat;
        this.Cholesterol = Cholesterol;
        this.Sodium = Sodium;
        this.TotalCarbohydrates = TotalCarbohydrates;
        this.DietaryFiber = DietaryFiber;
        this.TotalSugars = TotalSugars;
        this.AddedSugars = AddedSugars;
        this.Protein = Protein;
        this.VitaminD = VitaminD;
        this.Calcium = Calcium;
        this.Iron = Iron;
        this.Potassium = Potassium;

        this.ServingSizeUnit = ServingSizeUnit;
    }

    /// <summary> A method which takes in an Item object with complete nutritional information
    /// and copies the values from its nutrtion-related class members into the object calling
    /// this method. </summary>
    /// <param name="objectToCopy">Object from which the values of nutrition-related class
    /// members will be copied. </param>
    public void LoadNutrition(Item objectToCopy)
    {
        ServingsPerUnit = objectToCopy.ServingsPerUnit;
        ServingSize = objectToCopy.ServingSize;
        Calories = objectToCopy.Calories;
        TotalFat = objectToCopy.TotalFat;
        SaturatedFat = objectToCopy.SaturatedFat;
        TransFat = objectToCopy.TransFat;
        Cholesterol = objectToCopy.Cholesterol;
        Sodium = objectToCopy.Sodium;
        TotalCarbohydrates = objectToCopy.TotalCarbohydrates;
        DietaryFiber = objectToCopy.DietaryFiber;
        TotalSugars = objectToCopy.TotalSugars;
        AddedSugars = objectToCopy.AddedSugars;
        Protein = objectToCopy.Protein;
        VitaminD = objectToCopy.VitaminD;
        Calcium = objectToCopy.Calcium;
        Iron = objectToCopy.Iron;
        Potassium = objectToCopy.Potassium;

        ServingSizeUnit = objectToCopy.ServingSizeUnit;
    }

    /// <summary> A method which takes in a NutritionFacts object and copies all the
    /// nutritional value from its class members into the object calling this. </summary>
    /// <param name="objectToCopy">The NutritionFacts object from which nutritional info
    /// will be taken.</param>
    public void LoadNutrition(NutritionFacts objectToCopy)
    {
        Calories = objectToCopy.Calories;
        TotalFat = objectToCopy.TotalFat;
        SaturatedFat = objectToCopy.SaturatedFat;
        TransFat = objectToCopy.TransFat;
        Cholesterol = objectToCopy.Cholesterol;
        Sodium = objectToCopy.Sodium;
        TotalCarbohydrates = objectToCopy.TotalCarbohydrates;
        DietaryFiber = objectToCopy.DietaryFiber;
        TotalSugars = objectToCopy.TotalSugars;
        AddedSugars = objectToCopy.AddedSugars;
        Protein = objectToCopy.Protein;
        VitaminD = objectToCopy.VitaminD;
        Calcium = objectToCopy.Calcium;
        Iron = objectToCopy.Iron;
        Potassium = objectToCopy.Potassium;
    }

    /// <summary> Takes the
    /// nutritional info of an item and adds it to the Item calling the method. Multiplies
    /// the amount added for each nutritional fact by the amount of servings being added. </summary>
    /// <param name="itemToAdd">The Item from which values for nutritional info will be added. </param>
    /// <param name="servings">The amount of servings-worth of nutrition to add.</param>
    public void AddNutrition (Item itemToAdd, double servings)
    {
        Calories += itemToAdd.Calories * servings;
        TotalFat += itemToAdd.TotalFat * servings;
        SaturatedFat += itemToAdd.SaturatedFat * servings;
        TransFat += itemToAdd.TransFat * servings;
        Cholesterol += itemToAdd.Cholesterol * servings;
        Sodium += itemToAdd.Sodium * servings;
        TotalCarbohydrates += itemToAdd.TotalCarbohydrates * servings;
        DietaryFiber += itemToAdd.DietaryFiber * servings;
        TotalSugars += itemToAdd.TotalSugars * servings;
        AddedSugars += itemToAdd.AddedSugars * servings;
        Protein += itemToAdd.Protein * servings;
        VitaminD += itemToAdd.VitaminD * servings;
        Calcium += itemToAdd.Calcium * servings;
        Iron += itemToAdd.Iron * servings;
        Potassium += itemToAdd.Potassium * servings;
    }

    /// <summary> Takes the nutritional inforamtion from the NutritionFacts object and
    /// adds its nutritional informaiton. The amount added for each nutrition fact is
    /// multiplied by the number of servings. </summary>
    /// <param name="itemToAdd">Object to take nutritional info from</param>
    /// <param name="servings">The amount of servings-worth of nutrition to add.</param>
    public void AddNutrition (NutritionFacts itemToAdd, double servings)
    {
        Calories += itemToAdd.Calories * servings;
        TotalFat += itemToAdd.TotalFat * servings;
        SaturatedFat += itemToAdd.SaturatedFat * servings;
        TransFat += itemToAdd.TransFat * servings;
        Cholesterol += itemToAdd.Cholesterol * servings;
        Sodium += itemToAdd.Sodium * servings;
        TotalCarbohydrates += itemToAdd.TotalCarbohydrates * servings;
        DietaryFiber += itemToAdd.DietaryFiber * servings;
        TotalSugars += itemToAdd.TotalSugars * servings;
        AddedSugars += itemToAdd.AddedSugars * servings;
        Protein += itemToAdd.Protein * servings;
        VitaminD += itemToAdd.VitaminD * servings;
        Calcium += itemToAdd.Calcium * servings;
        Iron += itemToAdd.Iron * servings;
        Potassium += itemToAdd.Potassium * servings;
    }

    /// <summary> Test function for writing all the nutritional information of the objec to the console. </summary>
    public void NutritionToConsole ()
    {
        Console.WriteLine("Calories: " + Calories);
        Console.WriteLine("Total fat: " + TotalFat + "g");
        Console.WriteLine("Saturated fats: " + SaturatedFat + "g");
        Console.WriteLine("Trans fat: " + TransFat + "g");
        Console.WriteLine("Cholesterol: " + Cholesterol + "mg");
        Console.WriteLine("Sodium: " + Sodium + "mg");
        Console.WriteLine("Total carbohydrates: " + TotalCarbohydrates + "g");
        Console.WriteLine("Dietary fiber: " + DietaryFiber + "g");
        Console.WriteLine("Total sugars: " + TotalSugars + "g");
        Console.WriteLine("Added sugars: " + AddedSugars + "g"); 
        Console.WriteLine("Protein: " + Protein + "g");
        Console.WriteLine("Vitamin D: " + VitaminD + "mcg");
        Console.WriteLine("Calcium: " + Calcium + "mg");
        Console.WriteLine("Iron: " + Iron + "mg");
        Console.WriteLine("Potassium: " + Potassium + "mg");
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality(Item comparison)
    {
        if (UniqueIdentifier != comparison.UniqueIdentifier)
        {
            return false;
        }
        if (Name != comparison.Name)
        {
            return false;
        }
        if (Price != comparison.Price)
        {
            return false;
        }
        if (PriceType != comparison.PriceType)
        {
            return false;
        }
        if (PurchaseDate != comparison.PurchaseDate)
        {
            return false;
        }
        if (PurchaseStore != comparison.PurchaseStore)
        {
            return false;
        }
        if (Category != comparison.Category)
        {
            return false;
        }
        if (ServingsPerUnit != comparison.ServingsPerUnit)
        {
            return false;
        }
        if (ServingSize != comparison.ServingSize)
        {
            return false;
        }
        if (ServingSizeUnit != comparison.ServingSizeUnit)
        {
            return false;
        }
        if (Calories != comparison.Calories)
        {
            return false;
        }
        if (TotalFat != comparison.TotalFat)
        {
            return false;
        }
        if (SaturatedFat != comparison.SaturatedFat)
        {
            return false;
        }
        if (TransFat != comparison.TransFat)
        {
            return false;
        }
        if (Cholesterol != comparison.Cholesterol)
        {
            return false;
        }
        if (Sodium != comparison.Sodium)
        {
            return false;
        }
        if (TotalCarbohydrates != comparison.TotalCarbohydrates)
        {
            return false;
        }
        if (DietaryFiber != comparison.DietaryFiber)
        {
            return false;
        }
        if (TotalSugars != comparison.TotalSugars)
        {
            return false;
        }
        if (AddedSugars != comparison.AddedSugars)
        {
            return false;
        }
        if (Protein != comparison.Protein)
        {
            return false;
        }
        if (VitaminD != comparison.VitaminD)
        {
            return false;
        }
        if (Calcium != comparison.Calcium)
        {
            return false;
        }
        if (Iron != comparison.Iron)
        {
            return false;
        }
        if (Potassium != comparison.Potassium)
        {
            return false;
        }
        return true;
    }
}

/// <summary> A version of the Item class which CANNOT be stored within csv files. Contains
/// all the name information as an Item, but in different forms. Instead of storing the image
/// link name, it stores a Bitmap object. Instead of storing nutrition facts individually,
/// they are stored as a NutritionFact object. </summary>
public class ItemDisplayable
{
    /// <summary> ID for the item. Will be different between items with distinct names,
    /// purchse stores, nutritional info, etc., and will be the same between price points
    /// for the same item (differ only in price and purchase date). </summary>
    public int ID { get; set;}

    /// <summary> The name of the item. May be the same between unique items (items with
    /// different UniqueIdentifiers). </summary>
    public string? Name { get; set;}
    /// <summary> The price of the item. May differ between price points. </summary>
    public double Price { get; set;}
    /// <summary> The amount of unit for which the cost is relevant. For example, if
    /// the price of the item is "$1.50 per lb", the PriceType is lb. </summary>
    public string? PriceType { get; set;}
    /// <summary> The date of purchase. Will likely differ between price points. </summary>
    public DateTimeOffset? PurchaseDate { get; set;}
    /// <summary> The store from which the item was purchased. </summary>
    public string? PurchaseStore { get; set;}

    /// <summary> The name of the category the item falls into. </summary>
    public string? Category { get; set; }
    /// <summary> The Bitmap image associated with the object. </summary>
    public Bitmap? Image { get; set; }

    //TODO: Implement construction of below class members
    /// <summary> Nutritional servings per purchasable quantity (with that quantity
    /// given by the value of PriceType). Thus, if this value is 20 and PriceType is
    /// "container", there are 20 servings per container. </summary>
    public double? ServingsPerUnit { get; set;}
    /// <summary> The amount of a unit in each serving. The unit is given by ServingSize,
    /// so if ServingSize is 2 and ServingSizeUnit is "tsp", then one serving is 2 tsp. </summary>
    public double? ServingSize { get; set;}
    /// <summary> The unit in which servings are measured. The unit is given by ServingSize,
    /// so if ServingSize is 2 and ServingSizeUnit is "tsp", then one serving is 2 tsp. </summary>
    public string? ServingSizeUnit { get; set;}
    
    /// <summary> The nutritional information of the object. </summary>
    public NutritionFacts? ItemNutrition { get; set;}

    /// <summary> A constructor which takes in an Item object and creates an
    /// equivalent copy, loading the image file using the provided file name and
    /// loading the nutritional information from the Item into a NutritionFacts object. </summary>
    /// <param name="toLoadFrom">The Item object from which data will be pulled to make
    /// a displayable version.</param>
    public ItemDisplayable (Item toLoadFrom)
    {
        ID = toLoadFrom.UniqueIdentifier;

        Name = toLoadFrom.Name;
        Price = toLoadFrom.Price;
        PriceType = toLoadFrom.PriceType;
        PurchaseStore = toLoadFrom.PurchaseStore;
        PurchaseDate = toLoadFrom.PurchaseDate;
        Category = toLoadFrom.Category;

        ServingsPerUnit = toLoadFrom.ServingsPerUnit;
        ServingSize = toLoadFrom.ServingSize;
        ServingsPerUnit = toLoadFrom.ServingsPerUnit;

        //Makes sure an imagelink is provided before trying to load the image file
        if(toLoadFrom.ImageLink != null && toLoadFrom.ImageLink != "") 
        {
            //Check to make sure the image file existst before trying to load.
            if (File.Exists(Path.Combine(AppContext.BaseDirectory, ViewModelBase.ITEM_IMAGES_FOLDER,toLoadFrom.ImageLink)))
            {
                Image = new Bitmap(Path.Combine(AppContext.BaseDirectory, ViewModelBase.ITEM_IMAGES_FOLDER,toLoadFrom.ImageLink));
            }
        }

        ItemNutrition = new(toLoadFrom); //Nutritionfacts constructor which copies nutritional info from item to this object
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality(ItemDisplayable? comparison)
    {
        if (comparison is null)
        {
            return false;
        }
        if (Name != comparison.Name)
        {
            return false;
        }
        if (Price != comparison.Price)
        {
            return false;
        }
        if (PriceType != comparison.PriceType)
        {
            return false;
        }
        if (PurchaseDate != comparison.PurchaseDate)
        {
            return false;
        }
        if (PurchaseStore != comparison.PurchaseStore)
        {
            return false;
        }
        if (Category != comparison.Category)
        {
            return false;
        }
        if (ServingsPerUnit != comparison.ServingsPerUnit)
        {
            return false;
        }
        if (ServingSize != comparison.ServingSize)
        {
            return false;
        }
        if (ServingSizeUnit != comparison.ServingSizeUnit)
        {
            return false;
        }
        if (ItemNutrition != null)
        {
            if (comparison.ItemNutrition == null)
            {
                return false;
            }
            else if (!ItemNutrition.CheckForEquality(comparison.ItemNutrition))
            {
                return false;
            }
        }
        else if (comparison.ItemNutrition != null)
        {
            return false;
        }
        return true;
    }
}

/// <summary> A class which can be written to csv files and passed to a Recipe constructor in
/// order to build a Recipe object. Contains the name of the recipe and the number of servings
/// the recipe makes, the file path to the list of ingredients and the list of instructions,
/// and an image link. All of these (except the image link) are necessary for a recipe to be
/// formed. Creating a RecipeBlueprint object using its constructor which requires lists will
/// automatically create an entry of the recipe in recipes.csv and create associated csv files
/// for the ingredient and instruction lists. </summary>
public class RecipeBlueprint
{
    /// <summary> The name of the recipe. Must be unique between recipes. </summary>
    public string? Name { get; set;}

    /// <summary> The number of servings that a recipe makes. </summary>
    public double NumOfServings { get; set;}
    /// <summary> File path to the csv file which contains all the Ingredient objects that
    /// make up the recipe's ingredient list. </summary>
    public string? IngredientsFilePath { get; set;}
    /// <summary> File path to the csv file which contains all the Instruction obects that
    /// make up teh recipe's instruction list. </summary>
    public string? InstructionsFilePath { get; set;}

    /// <summary> Link to the image file associated with the recipe. </summary>
    public string? ImageLink { get; set;}

    /// <summary> Constructor meant to be used exclusively for pulling objects from csv files, but
    /// can be used to create a RecipeBlueprint object where all entries are assigned directly. </summary>
    public RecipeBlueprint (string? Name, double NumOfServings, string? IngredientsFilePath, string? InstructionsFilePath, string? ImageLink)
    {
        this.Name = Name;
        this.NumOfServings = NumOfServings;
        this.IngredientsFilePath = IngredientsFilePath;
        this.InstructionsFilePath = InstructionsFilePath;
        this.ImageLink = ImageLink;
    }

    //TODO: Implement functionality for adding an image
    /// <summary> A constructor which takes in not only a name and amount of servings the recipe
    /// makes, but also a collection of Ingredient and Instruction objects, which each are written to
    /// csv files unique to this RecipeBlueprint object. The file paths to each are saved and the
    /// newly created RecipeBlueprint object is saved to recipes.csv to be called later and used to
    /// make a Recipe object. Thus, any time this constructor is called, two csv files are made (one
    /// for the ingredient list and one for the instruction list) and an entry linking to each is 
    /// made in recipes.csv.</summary>
    /// <param name="Name">Name of the recipe.</param>
    /// <param name="NumOfServings">Number of servings the recipe creates.</param>
    /// <param name="ingredients">List of Ingredient objects used in the recipe.</param>
    /// <param name="instructions">List of Instruction objects for the recipe.</param>
    public RecipeBlueprint (string? Name, double NumOfServings, ObservableCollection<Ingredient> ingredients, ObservableCollection<Instruction> instructions)
    {
        //Copies name info and servings info
        this.Name = Name;
        this.NumOfServings = NumOfServings;

        //Below code is to make sure the recipe name is actually unique, and aborts early if not the case
        //First, checks to make sure recipes.csv actually exists. If not, name is necessarily unique.
        if(File.Exists(ViewModelBase.RECIPES_FILE))
        {
            //If recipes.csv exists, reads all RecipeBlueprint objects and sees if there is a name match
            using (StreamReader reader = new(ViewModelBase.RECIPES_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<RecipeBlueprint>(); //Where all RecipeBlueprint objects from recipes.csv are stored

                //Compares the passed name to all names already in recipes.csv, and aborts if there is a match
                foreach (var record in records)
                {
                    if (this.Name == record.Name)
                    {
                        Console.WriteLine("Recipes cannot have duplicate names!");
                        return;
                    }
                }
            }
        }

        //Creates file path where ingredient information will be stored for the recipe
        //Since names are unique, the file paths for each recipe should be unique too
        IngredientsFilePath = Path.Combine(ViewModelBase.INGREDIENT_LISTS_FOLDER_NAME, this.Name+"ingredients.csv");

        //Makes sure the folder where we want to save the csv exists, and creates if it doesn't
        if (!Directory.Exists(Path.Combine(ViewModelBase.LOCAL_PATH, ViewModelBase.INGREDIENT_LISTS_FOLDER_NAME)))
        {
            Directory.CreateDirectory(Path.Combine(ViewModelBase.LOCAL_PATH, ViewModelBase.INGREDIENT_LISTS_FOLDER_NAME));
        }

        //Writes all ingredient informaion into a csv with the file name in IngredientsFilePath
        using (FileStream stream = new(Path.Combine(ViewModelBase.LOCAL_PATH, IngredientsFilePath), FileMode.Create, FileAccess.Write))
        using (StreamWriter writer = new(stream))
        using (CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
        {
            csv.WriteRecords(ingredients);
        }

        //See equivalent for saving ingredients above
        InstructionsFilePath = Path.Combine(ViewModelBase.INSTRUCTION_LISTS_FOLDER_NAME, this.Name+"instructions.csv");

        if (!Directory.Exists(Path.Combine(ViewModelBase.LOCAL_PATH, ViewModelBase.INSTRUCTION_LISTS_FOLDER_NAME)))
        {
            Directory.CreateDirectory(Path.Combine(ViewModelBase.LOCAL_PATH, ViewModelBase.INSTRUCTION_LISTS_FOLDER_NAME));
        }

        using (FileStream stream = new(Path.Combine(ViewModelBase.LOCAL_PATH, InstructionsFilePath), FileMode.Create, FileAccess.Write))
        using (StreamWriter writer = new(stream))
        using (CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
        {
            csv.WriteRecords(instructions);
        }

        /*Now, with csv files with ingredient and instruction information created and with all
        class members of this object filled in, we can write this RecipeBlueprint object to
        recipes.csv*/
        //If recipes.csv already exists, we just add the object using csv.WriteRecord
        if (File.Exists(ViewModelBase.RECIPES_FILE))
        {
            using (FileStream stream = File.Open(ViewModelBase.RECIPES_FILE, FileMode.Append))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.NextRecord();
                csv.WriteRecord(this);
            }
        }
        //Otherwise, we make a RecipeBlueprint collection containing the RecipeBlueprint object
        //being constructed and write the whole collection, making sure the new recipes.csv file
        //has a header for appropriate reading later.
        else
        {
            using (FileStream stream = new(ViewModelBase.RECIPES_FILE, FileMode.Create, FileAccess.Write))
            using (StreamWriter writer = new(stream))
            using (CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                ObservableCollection<RecipeBlueprint> toWrite = new()
                {
                    this
                };

                csv.WriteRecords(toWrite);
            }
        }
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquiality (RecipeBlueprint comparison)
    {
        if (Name != comparison.Name)
        {
            return false;
        }
        if (NumOfServings != comparison.NumOfServings)
        {
            return false;
        }
        if (IngredientsFilePath != comparison.IngredientsFilePath)
        {
            return false;
        }
        if (InstructionsFilePath != comparison.InstructionsFilePath)
        {
            return false;
        }
        return true;
    }
}

/// <summary> A class used in recipes that represents an ingredient to be used in the recipe.
/// Contains an ItemID which is used to grab the most recent item for price and nutrition info,
/// the name of the ingredient and how much is used, and the servings used per recipe. Can be
/// written to a csv file. </summary>
public class Ingredient
{
    /// <summary> The ID of the unique item associated with the item. When used in a recipe, the
    /// most recent item is called for price and nutrition info. </summary>
    public int ItemID { get; set;}
    /// <summary> The name of the ingredient, which can be simpler than the associated item's name. </summary>
    public string? Name { get; set;}
    /// <summary> The amount of units (described by Unit) the ingredient uses. </summary>
    public double Amount { get; set;}
    /// <summary> The unit in which the Amount variable is measured. </summary>
    public string? Unit { get; set;}
    /// <summary> The servings used per recipe. Should correlate between Amount, Unit, and the
    /// Item's associated units. </summary>
    public double? ServingsPerRecipe { get; set;}

    /// <summary> Determines whether nutritional information should be calculated based on
    /// the provided ItemID and number of servings (if true), or if it should be loaded from the
    /// AlternateNutrition object (if false).</summary>
    public bool UseItemNutrition {get; set;}
    /// <summary> The alternate nutritional information to be loaded when requested from the
    /// ingredient if UseItemNutrition is false. </summary>
    public NutritionFacts? AlternateNutrition {get; set;}

    /// <summary> Constructor used both for pulling objects from csv files and for creating objects
    /// to add to a collection by the code. Takes in values for all member variables and assings
    /// directly.</summary>
    /// <param name="ItemID">The ID of the unique item associated with the item. When used in a recipe, the
    /// most recent item is called for price and nutrition info.</param>
    /// <param name="Name">The name of the ingredient, which can be simpler than the associated item's name.</param>
    /// <param name="Amount">The amount of units (described by Unit) the ingredient uses.</param>
    /// <param name="Unit">The unit in which the Amount variable is measured.</param>
    /// <param name="ServingsPerRecipe">The servings used per recipe. Should correlate between Amount, Unit, and the
    /// Item's associated units.</param>
    public Ingredient (int ItemID, string? Name, double Amount, string? Unit, double? ServingsPerRecipe, bool UseItemNutrition,
                       double Calories, double TotalFat, double SaturatedFat,
                       double TransFat, double Cholesterol, double Sodium,
                       double TotalCarbohydrates, double DietaryFiber, double TotalSugars,
                       double AddedSugars, double Protein, double VitaminD,
                       double Calcium, double Iron, double Potassium)
    {
        this.ItemID = ItemID;
        this.Name = Name;
        this.Amount = Amount;
        this.Unit = Unit;
        this.ServingsPerRecipe = ServingsPerRecipe;

        this.UseItemNutrition = UseItemNutrition;
        AlternateNutrition = new(Name + " nutrition", Calories, TotalFat, SaturatedFat, TransFat, Cholesterol,
                                 Sodium, TotalCarbohydrates, DietaryFiber, TotalSugars,
                                 AddedSugars, Protein, VitaminD, Calcium, Iron, Potassium);
    }

    public Ingredient (int ItemID, string? Name, double Amount, string? Unit, double? ServingsPerRecipe, bool UseItemNutrition, NutritionFacts AlternateNutrition)
    {
        this.ItemID = ItemID;
        this.Name = Name;
        this.Amount = Amount;
        this.Unit = Unit;
        this.ServingsPerRecipe = ServingsPerRecipe;

        this.UseItemNutrition = UseItemNutrition;
        this.AlternateNutrition = AlternateNutrition;
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality (Ingredient comparison)
    {
        if (ItemID != comparison.ItemID)
        {
            return false;
        }
        if (Name != comparison.Name)
        {
            return false;
        }
        if (Amount != comparison.Amount)
        {
            return false;
        }
        if (Unit != comparison.Unit)
        {
            return false;
        }
        if (ServingsPerRecipe != comparison.ServingsPerRecipe)
        {
            return false;
        }
        return true;
    }
}

/// <summary> A class used in recipes that represents an instruction step to be followed in a
/// recipe. Contains the step number and the text in the instruction. Can be written to a csv
/// file. </summary>
public class Instruction
{
    /// <summary> The instruction step number relative to other Instruction objects in a recipe. </summary>
    public int StepNumber { get; set;}
    /// <summary> The text of the instruction. </summary>
    public string? StepInstructions { get; set;}

    /// <summary> A constructor used both for pulling objects from a csv and for creating a new
    /// Instruction object to add to a collection. Takes in values for class members and assigns
    /// directly. </summary>
    /// <param name="StepNumber">The instruction step number relative to other Instruction objects in a recipe.</param>
    /// <param name="StepInstructions">The text of the instruction.</param>
    public Instruction (int StepNumber, string? StepInstructions)
    {
        this.StepNumber = StepNumber;
        this.StepInstructions = StepInstructions;
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality (Instruction comparison)
    {
        if (StepNumber != comparison.StepNumber)
        {
            return false;
        }
        if (StepInstructions != comparison.StepInstructions)
        {
            return false;
        }
        return true;
    }
}

/// <summary> An object which contains, along with a unique name and amount of servings made
/// by the recipe, a list of Ingredient objects (and their associated Item objects) and Instruction
/// objects, and an item which holds the recipe's price and nutritional info. Unlike the
/// RecipeBlueprint object, this CANNOT be written to a csv file, and instead is built by
/// reading RecipeBlueprint objects from recipes.csv and building a Recipe object for each. </summary>
public class Recipe
{
    /// <summary> The name of the recipe, which must be unique between recipes. </summary>
    public string? Name { get; set;}
    /// <summary> The servings the reicpe makes. </summary>
    public double Servings {get; set;}
    /// <summary> Used for bindings. Holds the cost of each servings of the recipe
    /// when calculated.</summary>
    public double CostPerServing {get; set;}

    /// <summary> A collection of Ingredient objects which are all the ingredients
    /// used in the recipe. </summary>
    public List<Ingredient> RecipeIngredients { get; set;}
    /// <summary> A collection of Item objects which has the most recently added
    /// corresponding Item for each Ingredient in RecipeIngredients. </summary>
    public List<Item> EquivalentItems {get; set;}
    /// <summary> A collection of Instruction objects which makes up the steps of the recipe. </summary>
    public List<Instruction> RecipeInstructions { get; set;}

    /// <summary> An item object which is mainly used to contain the price and nutritional
    /// info of the recipe in an easily.accessible way. </summary>
    public Item RecipeAsItem {get; set;}

    //TODO: Add bitmap and functionality for getting bitmap from image file path

    /// <summary> Initializes all class members by pulling data either directly from
    /// the passed RecipeBlueprint object or by using the provided file paths to pull
    /// Ingredient and Instruction info from csv files. While reading Ingredient info,
    /// it also adds up cost and nutrtion from each ingredient into the Recipe's Item
    /// representation. </summary>
    /// <param name="blueprint">The RecipeBlueprint object which contains the name,
    /// servings per recipe, and links to csv files containing all Ingredient and
    /// Instruction objects for the recipe.</param>
    public Recipe (RecipeBlueprint blueprint)
    {
        //Starts by saving name and serving info and making empty collections for the other variables
        Name = blueprint.Name;
        Servings = blueprint.NumOfServings;
        RecipeIngredients = new List<Ingredient> {};
        EquivalentItems = new List<Item> {};
        RecipeInstructions = new List<Instruction> {};

        //Initializes the Item equivalent of the Recipe object, with the rest of the data to be filled in.
        RecipeAsItem = new(-1, Name, 0, "per recipe", DateTimeOffset.Now, "N/A", "Made items", null);

        //Makes sure that file paths for getting Ingredients and Instructions exists, or aborts early
        if(blueprint.IngredientsFilePath == null || blueprint.InstructionsFilePath == null)
        {
            Console.WriteLine("Incomplete blueprint provided");
            return;
        }

        //Reads from the provided file path for the csv containing the ingredients object
        using (StreamReader reader = new(Path.Combine(ViewModelBase.LOCAL_PATH, blueprint.IngredientsFilePath)))
        using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
        {
            var records = csv.GetRecords<Ingredient>();//List of all ingredients for the recipe

            bool firstItem = true;//Auxiliary variable so specific code can be executed for the first item

            foreach (var record in records)
            {
                RecipeIngredients.Add(record);//Adds Ingredient object to Recipe object's list
                //Passes Ingredient object to get the most recent price point of the Ingredient's equivalent item
                Item mostCurrentItem = GetMostRecentItem(record);
                //Adds that Item object we just got to our collection of Items
                EquivalentItems.Add(mostCurrentItem);

                //Only executes the below code if the necessary nutritional information is complete for the Ingredient
                if(record.ServingsPerRecipe != null)
                {
                    //Starts by getting the cost per serving by dividing cost per unit by servings per unit
                    double? itemCost = mostCurrentItem.Price / mostCurrentItem.ServingsPerUnit;
                    //Then, we multiply by servings per recipe to get the cost of using the ingredient in the recipe
                    itemCost *= record.ServingsPerRecipe;
                    //Adds the cost of the ingredient to the recipe's cost (stored in RecipeAsItem) if the vaue isn't null
                    if (itemCost != null) RecipeAsItem.Price += (double)itemCost;

                    //If not the first item, nutritional info is added to the Recipe (stored in RecipeAsItem)
                    if (!firstItem)
                    {
                        //If the bool UseItemNutrition in the ingredient is true, the nutritional information for
                        //this ingredient is added based on the stored item and numebr of servings contained
                        if(record.UseItemNutrition)
                        {
                            RecipeAsItem.AddNutrition(mostCurrentItem, (double)record.ServingsPerRecipe/Servings);
                        }
                        //Otherwise, the AlernateNutriton saved in the Ingredient is added
                        else if (record.AlternateNutrition != null)
                        {
                            Console.WriteLine("Adding alternate nutritional information");
                            RecipeAsItem.AddNutrition(record.AlternateNutrition, 1);
                        }
                    }
                    //Otherwise, the nutritional info of the first ingredient is saved directly to the recipe
                    else
                    {
                        if(record.UseItemNutrition)
                        {
                            RecipeAsItem.LoadNutrition(new NutritionFacts("new"));
                            RecipeAsItem.AddNutrition(mostCurrentItem, (double)record.ServingsPerRecipe/Servings);
                            //We also initialize info for the RecipeAsItem here for soem reason
                            RecipeAsItem.ServingSize = 1;
                            RecipeAsItem.ServingsPerUnit = Servings;
                            RecipeAsItem.ServingSizeUnit = "serving";
                        }
                        else if (record.AlternateNutrition != null)
                        {
                            Console.WriteLine("Initiating alternate nutritional information");
                            RecipeAsItem.LoadNutrition(record.AlternateNutrition);
                            //We also initialize info for the RecipeAsItem here for soem reason
                            RecipeAsItem.ServingSize = 1;
                            RecipeAsItem.ServingsPerUnit = Servings;
                            RecipeAsItem.ServingSizeUnit = "serving";
                        }

                        firstItem = false;//Since we know this is the first item, we mark this as false so no other item is the first
                    }
                }
            }

            CostPerServing = RecipeAsItem.Price / Servings; //Calculating value so it can be called easily
        }

        //Now we read from the csv containing the Instructions for the recipe
        using (StreamReader reader = new(Path.Combine(ViewModelBase.LOCAL_PATH, blueprint.InstructionsFilePath)))
        using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
        {
            var records = csv.GetRecords<Instruction>();

            //We simply add each Instruction object from the collection read from the csv into
            //the object's Instruction collection.
            foreach (var record in records)
            {
                RecipeInstructions.Add(record);
            }
        }
    }

    /// <summary> A function which takes in an Ingredient object and returns a
    /// matching Item. Each Ingredient includes an ItemID, which is meant to correspond
    /// with a unique item stored in Items.csv. Thus the code goes through all Item objects
    /// in items.csv and finds the most recent price point of the item with a matching ID. </summary>
    /// <param name="itemToFind">The Ingredient object which we want to find the
    /// correspinding most recent Item object in items.csv for.</param>
    /// <returns>Either a dummy item or the most recently-enterd Item with a
    /// matching ID.</returns>
    private Item GetMostRecentItem (Ingredient itemToFind)
    {
        //Makes sure items.csv is where the code expects it to be.
        if (File.Exists(ViewModelBase.ITEMS_FILE))
        {
            //Dummy item holder if nothing can be found with the passed Ingredient object's provided item ID
            Item mostRecentItem = new Item(-1, "No item found", 0, null, null, null, null, null);

            //Reads all Item objecs from items.csv and compares IDs with what itemToFind holds
            using (StreamReader reader = new(ViewModelBase.ITEMS_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();//Where all Item from items.csv are stored

                /*First compares ID of passed ingredient with each Item from items.csv. If the first
                match is found, it is saved. If another match is found and it is more recent, then
                it is saved over the previous.*/
                foreach (var record in records)
                {
                    //Check to see if ingredient and item id match
                    if(record.UniqueIdentifier == itemToFind.ItemID)
                    {
                        //Will save if nothing added previously or if previous date is older.
                        //This is to get most recent price point
                        if(mostRecentItem.PurchaseDate == null || mostRecentItem.PurchaseDate < record.PurchaseDate)
                        {
                            mostRecentItem = record;
                        }
                    }
                }
            }

            return mostRecentItem;//Returns either the dummy variable or the mosr recent matching ID item
        }
        //Code below executes if items.csv cannot be found where its directory is described.
        else
        {
            Console.WriteLine("Cannot find items.csv");
            return new Item(-1, "No item found", 0, null, null, null, null, null);
        }
    }
}

/// <summary> An object which contains either a reference to either an item or a recipe,
/// the amount of either consumed, and the time of consumption. Used in PlanningDay object for
/// storing info about what was consumed so overall cost of things consumed and nutritional intake
/// can be referenced. </summary>
public class PlanningEntry
{
    /// <summary> A bool which indicates whether this object references a recipe or
    /// an item. Trye means recipe, and false means item. </summary>
    public bool IsRecipe {get; set;}
    /// <summary> Eitehr the name of a recipe or an ID for an item, both of which are
    /// unique in their respective types. </summary>
    public string NameOrID {get; set;}
    /// <summary> A name to display for the object when it appears in ListBoxes</summary>
    public string DisplayName {get; set;}
    /// <summary> The time of consumption, which should contain both a date and a time
    /// component. </summary>
    public DateTimeOffset TimeOfConsumption {get; set;}
    /// <summary> An amount of servings consumed. </summary>
    public double ServingsConsumed {get; set;}

    /// <summary> A constructor used for pulling PlanningEntry objects from csv and also for
    /// making entries to add and be written. Takes in values that are assigned to class members
    /// directly. </summary>
    /// <param name="IsRecipe">A bool which indicates whether this object references a recipe or
    /// an item. Trye means recipe, and false means item.</param>
    /// <param name="NameOrID">Eitehr the name of a recipe or an ID for an item, both of which are
    /// unique in their respective types.</param>
    /// <param name="TimeOfConsumption">The time of consumption, which should contain both a date and a time
    /// component.</param>
    /// <param name="ServingsConsumed">An amount of servings consumed.</param>
    public PlanningEntry (bool IsRecipe, string NameOrID, string DisplayName, DateTimeOffset TimeOfConsumption, double ServingsConsumed)
    {
        this.IsRecipe = IsRecipe;
        this.NameOrID = NameOrID;
        this.DisplayName  = DisplayName;
        this.TimeOfConsumption = TimeOfConsumption;
        this.ServingsConsumed = ServingsConsumed;
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality (PlanningEntry comparison)
    {
        if (IsRecipe != comparison.IsRecipe)
        {
            return false;
        }
        if (NameOrID != comparison.NameOrID)
        {
            return false;
        }
        if (TimeOfConsumption != comparison.TimeOfConsumption)
        {
            return false;
        }
        if (ServingsConsumed != comparison.ServingsConsumed)
        {
            return false;
        }
        return true;
    }
}

/// <summary> A class which can be written to csv and whose values can be accessed by a PlanningDay
/// constructor (if matching date and account info is entered). When the non-csv constructor is
/// called for this class, it automatically adds this object to plannerentries.csv and creates a
/// csv file in the entries folder containing all the entries for the written day and account. 
/// This constructor requires a list of PlanningEntry objects to write.</summary>
public class DayBlueprint
{
    /// <summary> The day the entries are associated with. </summary>
    public int Day {get; set;}
    /// <summary> The month the entries are associated with. </summary>
    public int Month {get; set;}
    /// <summary> The year the entries are associated with. </summary>
    public int Year {get; set;}

    /// <summary> The name of the account the entries are associated with. </summary>
    public string Account {get; set;}

    /// <summary> Constructor meant to be used only for reading objects from csv,
    /// but will assign values to class members directly. </summary>
    public DayBlueprint (int Day, int Month, int Year, string Account)
    {
        this.Day = Day;
        this.Month = Month;
        this.Year = Year;
        this.Account = Account;
    }

    /// <summary> A constructor that takes in a date, account name, and a collection of PlanningEntry
    /// objects. When this specific constructor runs, it will save all the PlanningEntry objects in
    /// the collection to a newly-created csv, which is linked to the date and account provided to
    /// the constructor. It also adds the blueprint you just created using this constructor to
    /// entires.csv. </summary>
    /// <param name="date">The date for which the entries will be connected.</param>
    /// <param name="entries">A collection of PlanningEntry objects which will be linked to a specific day and account.</param>
    /// <param name="Account">The name of the account the entries are associated with.</param>
    public DayBlueprint (DateTimeOffset date, ObservableCollection<PlanningEntry> entries, string Account)
    {
        //Assigns date and account name info directly
        Day = date.Day;
        Month = date.Month;
        Year = date.Year;
        this.Account = Account;

        //Checks to see if folder where entries csv are stored, and makes it if it doesn't exist
        if (!Directory.Exists(Path.Combine(ViewModelBase.LOCAL_PATH, ViewModelBase.PLANNING_ENTRIES_FOLDER_NAME)))
        {
            Directory.CreateDirectory(Path.Combine(ViewModelBase.LOCAL_PATH, ViewModelBase.PLANNING_ENTRIES_FOLDER_NAME));
        }

        //Sets the filepath for the csv file where entries will be written
        string entryFilePath = Path.Combine(ViewModelBase.LOCAL_PATH, ViewModelBase.PLANNING_ENTRIES_FOLDER_NAME, Account + Year + "-" + Month + "-" + Day + ".csv");

        //Open writer to write passed collection of entries, making the new csv file saved in the day blueprint
        using (FileStream stream = new(entryFilePath, FileMode.Create, FileAccess.Write))
        using (StreamWriter writer = new(stream))
        using (CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
        {
            csv.WriteRecords(entries);
        }

        //Checks to see if entries.csv exists
        if(File.Exists(ViewModelBase.PLANNER_ENTRIES_FILE))
        {
            /*Reads to see if there's already an entry for this day and account. If so,
            code aborts early. This is because the planning entries aren't exactly tied to
            a specific blueprint, but rather to a date and account. We already wrote new
            data to the relevant csv file and if its already linked to a date and account
            in entries.csv, then nothing else needs to be done.*/
            using (StreamReader reader = new(ViewModelBase.PLANNER_ENTRIES_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<DayBlueprint>();

                foreach (var record in records)
                {
                    //If there is a match between day blueprints, then there's no need to make a
                    //new entry with all same values, so it aborts early
                    if (record.CheckForEquality(this))
                    {
                        return;
                    }
                }
            }

            //But if there is no blueprint entry for the date and account, it needs to be made
            //so the code can find it later.
            using(FileStream stream = new(ViewModelBase.PLANNER_ENTRIES_FILE, FileMode.Append))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.NextRecord();
                csv.WriteRecord(this);
            }
        }
        //If entries.csv doesn't exist, the DayBlueprint object puts itself in a collection and
        //writes that collection to entries.csv, creating the file with header in the process
        else
        {
            using(FileStream stream = new(ViewModelBase.PLANNER_ENTRIES_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                ObservableCollection<DayBlueprint> toWrite = new()
                {
                    this
                };

                csv.WriteRecords(toWrite);
            }
        }
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality (DayBlueprint comparison)
    {
        if (Day != comparison.Day)
        {
            return false;
        }
        if (Month != comparison.Month)
        {
            return false;
        }
        if (Year != comparison.Year)
        {
            return false;
        }
        return true;
    }
}

/// <summary> An object which contains a list of PlanningEntry objects, as well as a date,
/// double to store the price of everything consumed for the day, and the nutritional intake
/// for the day. The latter two are calculated based off the PlanningEntry objects contained
/// in the collection. PlanningDay objects are made from DayBlueprint objects, which use data
/// from the blueprint and an associated csv file with all the PlanningEntry objects to fill
/// in the class members. This object is used as part of the tracking section to track either
/// within a single day or over multiple days the cost of items/recipes consumed and nutritional
/// intake. </summary>
public class PlanningDay
{
    /// <summary> A bool that, when true, indicates that the day has an associated csv
    /// file and a list of entries to calculate cost and nutritional intake. </summary>
    public bool dayExists {get; set;} = true;

    /// <summary> Collection of PlanningEntry objects that represents what was consumed
    /// at different points during the day. </summary>
    public List<PlanningEntry> Entries {get; set;} = new List<PlanningEntry> {};

    /// <summary> Holds nutritional intake for the day based on what is in Entries. </summary>
    public NutritionFacts? DayNutrition {get; set;}
    /// <summary> Holds the cost of what was consumed for the day based on what is in Entries. </summary>
    public double DayPrice {get; set;}

    /// <summary> The day of the month the object represents. </summary>
    public int Day {get; set;}
    /// <summary> The month of the year the day falls in. </summary>
    public int Month {get; set;}
    /// <summary> The year the day falls in. </summary>
    public int Year {get; set;}

    /// <summary> A contructor that takes in an account to grab data from and the date
    /// from which to grab data. If there exists a DayBlueprint entry in planningentries.csv
    /// and a corresponding csv file in entries, the data will be loaded for each class
    /// member. If not, then dayExists is marked as false, though the construction still
    /// succeeds. </summary>
    /// <param name="account">Account name which stored entries is tied to.</param>
    /// <param name="date">Date which stored entries is tied to.</param>
    public PlanningDay (string account, DateTimeOffset date)
    {
        //Loads in date-class members with provided date.
        Day = date.Day;
        Month = date.Month;
        Year = date.Year;
        DayPrice = 0;

        //Makes the object with a title consisting of the name and the date
        DayNutrition = new(account + Year + Month + Day);

        //Creates the file path to where the entries will be if they exist based on the provide account and date
        string entriesFilePath = Path.Combine(ViewModelBase.LOCAL_PATH, ViewModelBase.PLANNING_ENTRIES_FOLDER_NAME, account + Year + "-" + Month + "-" + Day + ".csv");

        //Checks to see if there are any entries associated with the account and date by
        //seeing if the file with entries exists.
        if (File.Exists(entriesFilePath))
        {
            //If it exists, then we start copying all PlanningEntry objects into our collection and
            //calculating price and nutritional info
            using(StreamReader reader = new(entriesFilePath))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<PlanningEntry>();//All PlanningEntry objects read from the provided file path

                //Starts adding each planner entry and making calculations based on if it is a
                //recipe or item
                foreach (var record in records)
                {
                    Entries.Add(record); //Adds to our PlanningEntry class collection

                    //Checks switch in PlanningEntry object for if it is a recipe
                    if (record.IsRecipe)
                    {
                        //Gets recipe from recipe.csv
                        Recipe? recipeToAdd = GetRecipe(record.NameOrID);

                        //If nothing was found, goes to the next entry
                        if (recipeToAdd == null)
                        {
                            Console.WriteLine("Couldn't find recipe");
                            continue;
                        }

                        /*Otherwise the cost of the recipe servings consumed is calculated by multiplying the
                        cost of the recipe divided by servings per recipe times the servings consumed, and that
                        amount is added to the day total*/
                        DayPrice += recipeToAdd.RecipeAsItem.Price * record.ServingsConsumed / recipeToAdd.Servings;
                        //Nutritional info is also summed up
                        DayNutrition.AddNutrition(recipeToAdd.RecipeAsItem, record.ServingsConsumed);
                    }
                    //The below code executes if the PlanningEntry object contains an Item instead of a recipe.
                    else
                    {
                        //Gets the matching item with the most recent price point from items.csv based on ID
                        Item? itemToAdd = GetMostRecentItem(record.NameOrID);

                        //Goes to next PlanningEntry object if could not find item in items.csv by ID
                        if (itemToAdd == null)
                        {
                            Console.WriteLine("Couldn't find item");
                            continue;
                        }

                        //Does nothing if necessary nutritional info is incomplete
                        if (itemToAdd.ServingsPerUnit == null)
                        {
                            Console.WriteLine("Incomplete nutritional information for " + itemToAdd.Name);
                            continue;
                        }
                        /*Calculates price of what was consumed by dividing price of item by the servings it contains
                        and multiplying by the number of servings consumed, then adding to day total*/
                        DayPrice += itemToAdd.Price / (double)itemToAdd.ServingsPerUnit * record.ServingsConsumed;
                        //Also adds nutritional info from what was consumed
                        DayNutrition.AddNutrition(itemToAdd, record.ServingsConsumed);
                    }
                }
            }
        }
        //If it doesn't, then the bool is set to indicate to the code that this day object
        //has no entries associated
        else
        {
            Console.WriteLine("Entries file could not be found! ()");
            dayExists = false;
        }
    }

    /// <summary> Finds and returns the most recently-added Item object in items.csv with
    /// a matching passed ID. This is useful for getting a known Item with the most up to date
    /// price and nutritional info. </summary>
    /// <param name="id">The ID of the item the code will find the most recent price point of.</param>
    /// <returns>The Item with the passed ID and the most recent price information. Returns
    /// null if no item was found.</returns>
    private Item? GetMostRecentItem (string id)
    {
        //Auxiliary variable for converting passed string ID into an int
        int ID;

        //Tests to make sure what was passed is actally a number
        if(!int.TryParse(id, out ID))
        {
            Console.WriteLine("Couldn't convert " + id + " into an int");
            return null;
        }


        if (File.Exists(ViewModelBase.ITEMS_FILE))
        {
            Item? mostRecentItem = null; //Will hold the most-recently entered item with a matching ID

            //Loads all Item objects from items.csv to find the most recent one with a matching ID
            using (StreamReader reader = new(ViewModelBase.ITEMS_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<Item>();//Where all items from items.csv are stored

                //Sees if it is a match for each and compares dates to keep newer one if a match has already been found
                foreach (var record in records)
                {
                    if(record.UniqueIdentifier == ID)
                    {
                        //If the variable is null, then no match has been found yet,
                        //so this has to be the most recent one so far
                        if(mostRecentItem == null)
                        {
                            mostRecentItem = record;
                            continue;
                        }
                        //Makes sure the item has a purchase date and sees which one is newer, keeping the newer one
                        if(mostRecentItem.PurchaseDate == null || mostRecentItem.PurchaseDate < record.PurchaseDate)
                        {
                            mostRecentItem = record;
                        }
                    }
                }
            }

            return mostRecentItem;
        }
        //If items.csv does not exist where it is expected, the below code is executed
        //and a null object is returned
        else
        {
            Console.WriteLine("Cannot find items.csv");
            return null;
        }
    }

    /// <summary> Takes a (unique) recipe name, searches through recipes.csv for a
    /// RecipeBlueprint object with a matching name, and makes the Recipe object from
    /// the blueprint (if one was found) and returns it.</summary>
    /// <param name="recipeName">The unique name of the Recipe object to return.</param>
    /// <returns>The Recipe object with the unique name. Returns null if no blueprint
    /// with a matching name could be found.</returns>
    private Recipe? GetRecipe (string recipeName)
    {
        //Auxiliary variable for storing the blueprint with the matching name before making and returning it
        RecipeBlueprint? matchingBlueprint = null;

        //Makes sure recipes.csv is where it's expected to be before attempting to read from it.
        if (File.Exists(ViewModelBase.RECIPES_FILE))
        {
            //Reads and loops through all RecipeBlueprint objects pulled from recipes.csv until a match is found
            using (StreamReader reader = new(ViewModelBase.RECIPES_FILE))
            using (CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<RecipeBlueprint>();//Where all RecipeBlueprint objeccts in recipes.csv is stored

                //If a matching name is found, then the RecipeBlueprint which had the name will be saved to be returned
                foreach (var record in records)
                {
                    if (record.Name == recipeName)
                    {
                        matchingBlueprint = record;
                    }
                }
            }
        }

        //Returns a null object if no recipe could be found.
        if (matchingBlueprint == null)
        {
            return null;
        }
        //If a blueprint was found, the Recipe object is made from it and returned
        else
        {
            return new Recipe(matchingBlueprint);
        }
    }
}
 
/// <summary> An object which contains a name as well as all required information for a
/// complete Nutrition Facts label for a food item. Used with a variety of objects, such
/// as ItemDisplayable, Recipe, and PlanningDay types for holding associated nutritional
/// info for collection and display. Also includes a variety of methods and constructors
/// for manipulating the data. </summary>
public class NutritionFacts
{
    /// <summary> The name of the object. Often used for accounts associated with
    /// specific nutrtion goals.</summary>
    public string Name {get; set;}

    /// <summary> The calorie goal or contents, depending on the context. </summary>
    public double? Calories { get; set;}
    /// <summary> The total fat goal or contents, depending on the context. </summary>
    public double? TotalFat { get; set;}
    /// <summary> The the saturated fat limit or contents, depending on the context. </summary>
    public double? SaturatedFat { get; set;}
    /// <summary> The trans fat limit or contents, depending on the context. </summary>
    public double? TransFat { get; set;}
    /// <summary> The cholesterol limit or contents, depending on the context. </summary>
    public double? Cholesterol { get; set;}
    /// <summary> The sodium limit or contents, depending on the context. </summary>
    public double? Sodium { get; set;}
    /// <summary> The total carbohydrates limit or contents, depending on the context. </summary>
    public double? TotalCarbohydrates { get; set;}
    /// <summary> The dietary fiber goal or contents, depending on the context. </summary>
    public double? DietaryFiber { get; set;}
    /// <summary> The total sugar limit or contents, depending on the context. </summary>
    public double? TotalSugars { get; set;}
    /// <summary> The added sugar limit or contents, depending on the context. </summary>
    public double? AddedSugars { get; set;}
    /// <summary> The protein goal or contents, depending on the context. </summary>
    public double? Protein { get; set;}
    /// <summary> The vitamin D goal or contents, depending on the context. </summary>
    public double? VitaminD { get; set;}
    /// <summary> The calcium goal or contents, depending on the context. </summary>
    public double? Calcium { get; set;}
    /// <summary> The iron goal or contents, depending on the context. </summary>
    public double? Iron { get; set;}
    /// <summary> The potassium goal or contents, depending on the context. </summary>
    public double? Potassium { get; set;}

    /// <summary> Constructor used for pulling from csv or when assigning each
    /// class member a value directly. </summary>
    public NutritionFacts (string Name, double Calories, double TotalFat, double SaturatedFat,
                           double TransFat, double Cholesterol, double Sodium,
                           double TotalCarbohydrates, double DietaryFiber, double TotalSugars,
                           double AddedSugars, double Protein, double VitaminD,
                           double Calcium, double Iron, double Potassium)
    {
        this.Name = Name;

        this.Calories = Calories;
        this.TotalFat = TotalFat;
        this.SaturatedFat = SaturatedFat;
        this.TransFat = TransFat;
        this.Cholesterol = Cholesterol;
        this.Sodium = Sodium;
        this.TotalCarbohydrates = TotalCarbohydrates;
        this.DietaryFiber = DietaryFiber;
        this.TotalSugars = TotalSugars;
        this.AddedSugars = AddedSugars;
        this.Protein = Protein;
        this.VitaminD = VitaminD;
        this.Calcium = Calcium;
        this.Iron = Iron;
        this.Potassium = Potassium;
    }

    /// <summary> Constructor solely for creating a NutritionFacts object with only a name.
    /// All other values will be 0.</summary>
    /// <param name="Name">The name of the object/account.</param>
    public NutritionFacts (string Name)
    {
        this.Name = Name;
        Calories = 0;
        TotalFat = 0;
        SaturatedFat = 0;
        TransFat = 0;
        Cholesterol = 0;
        Sodium = 0;
        TotalCarbohydrates = 0;
        DietaryFiber = 0;
        TotalSugars = 0;
        AddedSugars = 0;
        Protein = 0;
        VitaminD = 0;
        Calcium = 0;
        Iron = 0;
        Potassium = 0;
    }

    /// <summary> Constructor for creating a comparison object, where each value doesn't
    /// represent a quantity but rather a percentage of an amount consumed (from NutritionFacts
    /// actal, first param) relative to a goal or limit (from NutritionFacts goal, second param).</summary>
    /// <param name="actual">The actual consumed of each value.</param>
    /// <param name="goal">The goal or limit for each value.</param>
    public NutritionFacts (NutritionFacts actual, NutritionFacts goal)
    {
        Name = actual.Name + "DV% compared to " + goal.Name;

        Calories = actual.Calories / goal.Calories;
        TotalFat = actual.TotalFat / goal.TotalFat;
        SaturatedFat = actual.SaturatedFat / goal.SaturatedFat;
        TransFat = actual.TransFat / goal.TransFat;
        Cholesterol = actual.Cholesterol / goal.Cholesterol;
        Sodium = actual.Sodium / goal.Sodium;
        TotalCarbohydrates = actual.TotalCarbohydrates / goal.TotalCarbohydrates;
        DietaryFiber = actual.DietaryFiber / goal.DietaryFiber;
        TotalSugars = actual.TotalSugars / goal.TotalSugars;
        AddedSugars = actual.AddedSugars / goal.AddedSugars;
        Protein = actual.Protein / goal.Protein;
        VitaminD = actual.VitaminD / goal.VitaminD;
        Calcium = actual.Calcium / goal.Calcium;
        Iron = actual.Iron / goal.Iron;
        Potassium = actual.Potassium / goal.Potassium;
    }

    /// <summary> Pulls nutritional info from an Item, assigning corresponding
    /// values exactly. Name will be the item name with "Nutrition" appended.</summary>
    /// <param name="toCopyFrom">The item from which nutritional info will be pulled.</param>
    public NutritionFacts (Item toCopyFrom)
    {
        Name = toCopyFrom.Name + " Nutrition";

        Calories = toCopyFrom.Calories;
        TotalFat = toCopyFrom.TotalFat;
        SaturatedFat = toCopyFrom.SaturatedFat;
        TransFat = toCopyFrom.TransFat;
        Cholesterol = toCopyFrom.Cholesterol;
        Sodium = toCopyFrom.Sodium;
        TotalCarbohydrates = toCopyFrom.TotalCarbohydrates;
        DietaryFiber = toCopyFrom.DietaryFiber;
        TotalSugars = toCopyFrom.TotalSugars;
        AddedSugars = toCopyFrom.AddedSugars;
        Protein = toCopyFrom.Protein;
        VitaminD = toCopyFrom.VitaminD;
        Calcium = toCopyFrom.Calcium;
        Iron = toCopyFrom.Iron;
        Potassium = toCopyFrom.Potassium;
    }

    /// <summary> Sets the class member values to the values recommended for a 2000
    /// calorie diet. </summary>
    public void SetDefault ()
    {
        Name = "2000 calorie diet";
        Calories = 2000;
        TotalFat = 78;
        SaturatedFat = 20;
        TransFat = 0;
        Cholesterol = 300;
        Sodium = 2300;
        TotalCarbohydrates = 275;
        DietaryFiber = 28;
        TotalSugars = null;
        AddedSugars = 50;
        Protein = 50;
        VitaminD = 20;
        Calcium = 1300;
        Iron = 18;
        Potassium = 4700;
    }

    /// <summary> Returns the unit a nutrition value is measured in as a string. See
    /// code for which strings are accepted as inputs.</summary>
    /// <param name="option">The nutrition value (written as it appears on a nutritional label,
    /// only first word capital) you want the unit for. View function for specifics.</param>
    /// <returns>The unit as a string of the passed option.</returns>
    public string ReturnUnit (string option)
    {
        if (option == "Calories")
        {
            return "";
        }
        if (option == "Total fat")
        {
            return "g";
        }
        if (option == "Saturated fat")
        {
            return "g";
        }
        if (option == "Trans fat")
        {
            return "g";
        }
        if (option == "Cholesterol")
        {
            return "mg";
        }
        if (option == "Sodium")
        {
            return "mg";
        }
        if (option == "Total carbohydrates")
        {
            return "g";
        }
        if (option == "Dietary fiber")
        {
            return "g";
        }
        if (option == "Total sugars")
        {
            return "g";
        }
        if (option == "Added sugars")
        {
            return "g";
        }
        if (option == "Protein")
        {
            return "g";
        }
        if (option == "Vitamin D")
        {
            return "mcg";
        }
        if (option == "Calcium")
        {
            return "mg";
        }
        if (option == "Iron")
        {
            return "mg";
        }
        if (option == "Potassium")
        {
            return "mg";
        }
        return "?";
    }

    /// <summary> Takes in an item and adds the nutritional values for each to the
    /// values of the NutritionFacts object calling this function. </summary>
    /// <param name="itemToAdd">Item from which to add nutritional info.</param>
    /// <param name="servings">Number of servings to add.</param>
    public void AddNutrition (Item itemToAdd, double servings)
    {
        Calories += itemToAdd.Calories * servings;
        TotalFat += itemToAdd.TotalFat * servings;
        SaturatedFat += itemToAdd.SaturatedFat * servings;
        TransFat += itemToAdd.TransFat * servings;
        Cholesterol += itemToAdd.Cholesterol * servings;
        Sodium += itemToAdd.Sodium * servings;
        TotalCarbohydrates += itemToAdd.TotalCarbohydrates * servings;
        DietaryFiber += itemToAdd.DietaryFiber * servings;
        TotalSugars += itemToAdd.TotalSugars * servings;
        AddedSugars += itemToAdd.AddedSugars * servings;
        Protein += itemToAdd.Protein * servings;
        VitaminD += itemToAdd.VitaminD * servings;
        Calcium += itemToAdd.Calcium * servings;
        Iron += itemToAdd.Iron * servings;
        Potassium += itemToAdd.Potassium * servings;
    }

    /// <summary> Takes in a NutritionFacts object and adds the nutritional values for each to the
    /// values of the NutritionFacts object calling this function. </summary>
    /// <param name="itemToAdd">NutritionFacts object from which to add nutritional info.</param>
    /// <param name="servings">Number of servings to add.</param>
    public void AddNutrition (NutritionFacts itemToAdd, double servings)
    {
        Calories += itemToAdd.Calories * servings;
        TotalFat += itemToAdd.TotalFat * servings;
        SaturatedFat += itemToAdd.SaturatedFat * servings;
        TransFat += itemToAdd.TransFat * servings;
        Cholesterol += itemToAdd.Cholesterol * servings;
        Sodium += itemToAdd.Sodium * servings;
        TotalCarbohydrates += itemToAdd.TotalCarbohydrates * servings;
        DietaryFiber += itemToAdd.DietaryFiber * servings;
        TotalSugars += itemToAdd.TotalSugars * servings;
        AddedSugars += itemToAdd.AddedSugars * servings;
        Protein += itemToAdd.Protein * servings;
        VitaminD += itemToAdd.VitaminD * servings;
        Calcium += itemToAdd.Calcium * servings;
        Iron += itemToAdd.Iron * servings;
        Potassium += itemToAdd.Potassium * servings;
    }

    /// <summary> Adds the nutritional value from all NutritionFacts object in the
    /// provided list, then finds the average for each value across the objects, saving
    /// it in the equivalent class members for the calling object.</summary>
    /// <param name="nutritions">List of NutritionFacts objects to avergae the values of.</param>
    /// <param name="sizeOfSum">How many non-empty nutritionobjects are contained.</param>
    public void AverageNutrition (List<NutritionFacts> nutritions, double sizeOfSum)
    {
        bool first = true;
        foreach(var record in nutritions)
        {
            if (first)
            {
                Calories = record.Calories;
                TotalFat = record.TotalFat;
                SaturatedFat = record.SaturatedFat;
                TransFat = record.TransFat;
                Cholesterol = record.Cholesterol;
                Sodium = record.Sodium;
                TotalCarbohydrates = record.TotalCarbohydrates;
                DietaryFiber = record.DietaryFiber;
                TotalSugars = record.TotalSugars;
                AddedSugars = record.AddedSugars;
                Protein = record.Protein;
                VitaminD = record.VitaminD;
                Calcium = record.Calcium;
                Iron = record.Iron;
                Potassium = record.Potassium;
                first = false;
            }
            else
            {
                AddNutrition(record, 1);
            }
        }

        Calories /= sizeOfSum;
        TotalFat /= sizeOfSum;
        SaturatedFat /= sizeOfSum;
        TransFat /= sizeOfSum;
        Cholesterol /= sizeOfSum;
        Sodium /= sizeOfSum;
        TotalCarbohydrates /= sizeOfSum;
        DietaryFiber /= sizeOfSum;
        TotalSugars /= sizeOfSum;
        AddedSugars /= sizeOfSum;
        Protein /= sizeOfSum;
        VitaminD /= sizeOfSum;
        Calcium /= sizeOfSum;
        Iron /= sizeOfSum;
        Potassium /= sizeOfSum;
    }

    /// <summary> Sends the values of all class members to the console.</summary>
    public void NutritionToConsole ()
    {
        Console.WriteLine("Calories: " + Calories);
        Console.WriteLine("Total fat: " + TotalFat + "g");
        Console.WriteLine("Saturated fats: " + SaturatedFat + "g");
        Console.WriteLine("Trans fat: " + TransFat + "g");
        Console.WriteLine("Cholesterol: " + Cholesterol + "mg");
        Console.WriteLine("Sodium: " + Sodium + "mg");
        Console.WriteLine("Total carbohydrates: " + TotalCarbohydrates + "g");
        Console.WriteLine("Dietary fiber: " + DietaryFiber + "g");
        Console.WriteLine("Total sugars: " + TotalSugars + "g");
        Console.WriteLine("Added sugars: " + AddedSugars + "g"); 
        Console.WriteLine("Protein: " + Protein + "g");
        Console.WriteLine("Vitamin D: " + VitaminD + "mcg");
        Console.WriteLine("Calcium: " + Calcium + "mg");
        Console.WriteLine("Iron: " + Iron + "mg");
        Console.WriteLine("Potassium: " + Potassium + "mg");
    }

    /// <summary> A method that compares the values of all class members of the object to determine if
    /// the object calling this function and the passed object are equivalent. </summary>
    /// <param name="comparison">The object to compare to the object calling this method.</param>
    /// <returns>True if all their corresponding class members are equivalent in value.
    /// False if not all members have the same values.</returns>
    public bool CheckForEquality (NutritionFacts comparison)
    {
        if (Name != comparison.Name)
        {
            return false;
        }
        if (Calories != comparison.Calories)
        {
            return false;
        }
        if (TotalFat != comparison.TotalFat)
        {
            return false;
        }
        if (SaturatedFat != comparison.SaturatedFat)
        {
            return false;
        }
        if (TransFat != comparison.TransFat)
        {
            return false;
        }
        if (Cholesterol != comparison.Cholesterol)
        {
            return false;
        }
        if (Sodium != comparison.Sodium)
        {
            return false;
        }
        if (TotalCarbohydrates != comparison.TotalCarbohydrates)
        {
            return false;
        }
        if (TotalSugars != comparison.TotalSugars)
        {
            return false;
        }
        if (AddedSugars != comparison.AddedSugars)
        {
            return false;
        }
        if (Protein != comparison.Protein)
        {
            return false;
        }
        if (VitaminD != comparison.VitaminD)
        {
            return false;
        }
        if (Calcium != comparison.Calcium)
        {
            return false;
        }
        if (Iron != comparison.Iron)
        {
            return false;
        }
        if (Potassium != comparison.Potassium)
        {
            return false;
        }
        return true;
    }
}
