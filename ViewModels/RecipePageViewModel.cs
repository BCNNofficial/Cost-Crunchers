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
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Reflection.Metadata.Ecma335;
using System.Net.Security;

namespace cost_crunchers.ViewModels;

public partial class RecipePageViewModel : ViewModelBase
{
    /// <summary> Auxiliary function for functions that can only execute
    /// if RecipeSelected is true </summary>
    /// <returns>Value of RecipeSelected</returns>
    private bool CanSubmit() => RecipeSelected;

    /// <summary> A function that automatically executes when an object in the 
    /// ListBox that SelectedIngredient is bound to is selected. Sets the value
    /// for SelectedIngredient to what was selected and makes controls for
    /// manipulating the selected object visible. </summary>
    /// <param name="value">Object selected from the listbox.</param>
    partial void OnSelectedIngredientChanged(Ingredient? value)
    {
        SelectedIngredient = value;
        IngredientSelected = true;
    }

    /// <summary> A function that automatically executes when an object in the
    /// ListBox that SelectedInstruction is bound to id selected. Sets the value
    /// for SelectedInstruction to what was selected and makes controls for
    /// manipulating the selected object visible. </summary>
    /// <param name="value">Object selected from the listbox.</param>
    partial void OnSelectedInstructionChanged(Instruction? value)
    {
        SelectedInstruction = value;
        InstructionSelected = true;
    }

    /// <summary> A function that automatically executes when an object in the
    /// ListBox that SelectedRecipe is bound to id selected. Sets the value
    /// for SelectedRecipe to what was selected and makes controls for
    /// manipulating the selected object visible. </summary>
    /// <param name="value">Object selected from the listbox.</param>
    partial void OnSelectedRecipeChanged(Recipe? value)
    {
        SelectedRecipe = value;
        RecipeSelected = true;
    }

    /// <summary> A bound function which takes info from variables bound to controls to create
    /// an ingredient and add it to the IngredientsToAdd collection. Makes sure that all data
    /// is filled in correctly, and will designate whether or not the nutritional info of the
    /// associated item is complete or not. </summary>
    [RelayCommand]
    private void AddNewIngredient ()
    {
        double servingsPerRecipe = 1; /*auxiliary variable for deciding if the item associated with the
        ingredient has any nutritional info*/

        double amount;

        /*The following checks make sure an option is selected for every required input box when adding a
        recipe, except for the name. If no name is filled in, it just takes the object name. Otherwise, the
        function returns early*/
        if (SelectedItem == null) {DisplayError("notSelected","item","adding ingredient"); return;}
        if (IngredientName == null) {IngredientName = SelectedItem.Name;}
        if (!TryParse2(IngredientAmount, out amount)) {DisplayError("doubleParseError","ingredient amount", IngredientAmount); return;}
        if (IngredientUnit == null) {DisplayError("emptyString", "ingredient unit", null); return;}

        /*Checks to see if the chosen item has all the necessary nutritional info filled in. If not, then it
        sets servingsPerRecipe to -1, which will execute code later for ignoring nutritional info*/
        if (SelectedItem.ServingsPerUnit == null || SelectedItem.ServingSizeUnit == null || SelectedItem.ServingSize == null)
        {
            Console.WriteLine("Item has incomplete nutritional information");
            servingsPerRecipe = -1;
        }
        else
        {
            Console.WriteLine(servingsPerRecipe);
            //If an entire container is used for an ingredient, then the servings used is the servings per container (unit)
            if (IngredientUnit == "container")
            {
                servingsPerRecipe = (double)SelectedItem.ServingsPerUnit * amount;
            }
            //Otherwise, it attempts a conversion. If the conversion passes, the code below is executed to calculate servings per recipe
            else if (ConvertUnits(IngredientUnit, SelectedItem.ServingSizeUnit, ref servingsPerRecipe))
            {
                Console.WriteLine("Converted ingredients successfully");
                Console.WriteLine(servingsPerRecipe);
                /*ConvertUnits decides how many of ServingSizeUnits is in IngredientUnit, and fills that value
                into servingsPerRecipe. For example, if the ServingSizeUnit for the unique item is in tbsp, and
                the ingredient unit is in tsp, it servingsPerRecipe becomes 1/3, as there are 1/3 tbsp in 1 tsp*/
                /*After that, it multiplies by the ingredient amount divided by the serving size. For example,
                if the ingredient amount was 2 tsp, but one serving size is 3 tbsp, then servingsPerRecipe
                becomes 1/3 * 2 / 3, or 1tbsp/3tsp * 2 tsp * 1serving/3tbsp, which gives 2/9 servings. This
                value will then be multiplied with the nutritional info per serving in order to get how much
                nutrition there is for the ingredients used*/
                servingsPerRecipe *= (double)(amount / SelectedItem.ServingSize);
            }
            //Otherwise, backup code executes here. Currently, it just exits early and adds no ingredient
            else if (NeedMoreServingInfo)
            {
                if(!TryParse2(DirectServingAmountInput, out servingsPerRecipe))
                {
                    DisplayError("doubleParseError","serving amount",DirectServingAmountInput);
                    return;
                }
            }
            else
            {
                Console.WriteLine("Cannot convert!");
                NeedMoreServingInfo = true;
                return;
            }
        }
        //When servingsPerRecipe is -1, it means the nutritional info for the ingredient's item is incomplete,
        //so the servings per recipe is left as null, which can be a signal for incomplete nutritional info later
        if (servingsPerRecipe == -1)
        {
            Ingredient toAdd = new(SelectedItem.UniqueIdentifier, IngredientName, amount, IngredientUnit, null, true, new NutritionFacts("empty"));
            IngredientsToAdd.Add(toAdd);
        }
        //If it is not -1, then the info exists and is added into the created ingredient
        else
        {
            Console.WriteLine("including # of servings: " + servingsPerRecipe);
            Ingredient toAdd = new(SelectedItem.UniqueIdentifier, IngredientName, amount, IngredientUnit, servingsPerRecipe, true, new NutritionFacts("empty"));
            //The created ingredient is then added into the IngredientsToAdd collection
            IngredientsToAdd.Add(toAdd);
        }


        NeedMoreServingInfo = false;
    }

    /// <summary> Moves the order of the SelectedIngredient object in the IngredientsToAdd
    /// list to the position before it. If it is already the first item in the list, then
    /// nothing is done. </summary>
    [RelayCommand]
    private void MoveIngredientUp ()
    {
        if (SelectedIngredient == null) {DisplayError("notSelected","ingredient","moving up"); return;}

        //This value should be updated once a match is found in IngredientsToAdd with the selected
        //ingredient. If no match if found, this stays negative, and function aborts early.
        int indexOfSelectedItem = -1;

        //Loops through every object already in Ingredients to add and saves the index of any match
        //to be used for swapping. Also exits early if a match is found in the first slot.
        for (int i = 0; i < IngredientsToAdd.Count; i++)
        {
            if (IngredientsToAdd[i].CheckForEquality(SelectedIngredient))
            {
                if(i == 0) {return;}//If the match is the first item, then it can't move up in the order, so we exit early

                indexOfSelectedItem = i;
            }
        }

        if (indexOfSelectedItem == -1) {Console.WriteLine("Couldn't find selected object in list."); return;}

        //Swapping the position of the selected item and the one before it using an auxiliary variable
        Ingredient placeholder = IngredientsToAdd[indexOfSelectedItem-1];
        IngredientsToAdd[indexOfSelectedItem-1] = SelectedIngredient;
        IngredientsToAdd[indexOfSelectedItem] = placeholder;

        //The below is just to manually re-add all items so Avalonia knows the collection was updated and needs to be redisplayed
        ObservableCollection<Ingredient> temp = new();
        foreach(var record in IngredientsToAdd)
        {
            temp.Add(record);
        }
        IngredientsToAdd.Clear();
        foreach(var record in temp)
        {
            IngredientsToAdd.Add(record);
        }

        SelectedIngredient = null;
        IngredientSelected = false;
    }

    /// <summary> Moves the order of the SelectedIngredient object in the IngredientsToAdd
    /// list to the position after it. If it is already the last item in the list, then
    /// nothing is done. </summary>
    [RelayCommand]
    private void MoveIngredientDown ()
    {
        //Look at comments for MoveIngredient up for an overview of what is being done.
        if (SelectedIngredient == null) {DisplayError("notSelected","ingredient","moving down"); return;}

        int indexOfSelectedItem = -1;

        for (int i = 0; i < IngredientsToAdd.Count; i++)
        {
            if (IngredientsToAdd[i].CheckForEquality(SelectedIngredient))
            {
                if(i == IngredientsToAdd.Count - 1) {return;}

                indexOfSelectedItem = i;
            }
        }

        if (indexOfSelectedItem == -1) {Console.WriteLine("Couldn't find selected object in list."); return;}

        Ingredient placeholder = IngredientsToAdd[indexOfSelectedItem+1];
        IngredientsToAdd[indexOfSelectedItem+1] = SelectedIngredient;
        IngredientsToAdd[indexOfSelectedItem] = placeholder;

        ObservableCollection<Ingredient> temp = new();
        foreach(var record in IngredientsToAdd)
        {
            temp.Add(record);
        }
        IngredientsToAdd.Clear();
        foreach(var record in temp)
        {
            IngredientsToAdd.Add(record);
        }

        SelectedIngredient = null;
        IngredientSelected = false;
    }

    /// <summary> Removes any match with SelectedIngredient from the list of ingredients
    /// to add to the recipe. </summary>
    [RelayCommand]
    private void DeleteIngredient ()
    {
        if (SelectedIngredient == null) {DisplayError("notSelected","ingredient","deleting"); return;}

        //Creates a new list and adds all items already in SelectedIngredient, not including
        //any matches with the selected ingredient.
        ObservableCollection<Ingredient> temp = new();
        foreach(var record in IngredientsToAdd)
        {
            if (!record.CheckForEquality(SelectedIngredient))
            {
                temp.Add(record);
            }
        }
        IngredientsToAdd.Clear();
        //readds everything that was copied, effectively removing the SelectedIngredient from the list
        foreach(var record in temp)
        {
            IngredientsToAdd.Add(record);
        }

        SelectedIngredient = null;
        IngredientSelected = false;
    }

    /// <summary> A bound function that toggles between a display for adding custom nutrition
    /// info for an ingredient and controls for adding new ingredients. Also resets all user
    /// inputs for custom nutrition. </summary>
    [RelayCommand]
    private void CustomNutritionEnable ()
    {
        //Hides options for a specific choice of how to add new nutrition in case this is the
        //second time nutrition info is being changed
        AddingCustomNutritionChoiceMade = false;

        //A toggle either hiding controls for custom nutrition or hiding normal ingredient adding inputs
        if (AddingCustomNutritionalInfo) { AddingCustomNutritionalInfo = false;}
        else {AddingCustomNutritionalInfo = true;}

        //Resets all settings so nothing is left over from a previous session.
        SupergroupChoice = null;
        CategoryChoice = null;
        SelectedItemIndex = -1;
        SelectedItem = null;
        SupergroupChosen = false;
        CategoryChosen = false;
        UniqueItemChosen = false;

        DirectServingAmountInput=null;
    }

    /// <summary> Adds a new Ingredient object to a collection which will have its summed
    /// nutrition info inserted for an ingredient as part of adding custom nutrition info. </summary>
    [RelayCommand]
    private void AddNutritonItemToList ()
    {
        double servings;

        if (SelectedItem == null) {DisplayError("notSelected","item","adding custom nutrition info"); return;}
        if (!TryParse2(DirectServingAmountInput, out servings)) {DisplayError("doubleParseError", "servings", DirectServingAmountInput); return;}
        ItemsForNutrition.Add(new Ingredient(SelectedItem.UniqueIdentifier, SelectedItem.Name, servings, "servings", servings, true, new NutritionFacts("empty")));
    }

    /// <summary> Sums up all the nutrition info in the objects added to the ItemsForNutrition
    /// list and uses the total to replace nutrition for what is saved in SelectedIngredient. </summary>
    [RelayCommand]
    private void ReplaceNutritionWithItems ()
    {
        if (SelectedIngredient == null) {DisplayError("notSelected","ingredient","adding custom nutrition info"); return;}
        if (ItemsForNutrition.Count <= 0) {DisplayError("custom","Add items to your list of items to replace nutrition information with for the selected ingredient.", null); return;}

        NutritionFacts newNutrition = new("new");

        //Since ItemsForNutrition actually stores ingredients, the most recent item for each ingredient
        //must be found using the attached ID. Nutrition info is then added to newNutrition for eventual writing.
        foreach (var record in ItemsForNutrition)
        {
            if (record.ServingsPerRecipe == null) {continue;}
            if (GetMostRecentItem(record.ItemID) == null) {continue;}
            #pragma warning disable CS8604 // Possible null reference argument.
            newNutrition.AddNutrition(GetMostRecentItem(record.ItemID), (double)record.ServingsPerRecipe);
            #pragma warning restore CS8604 // Possible null reference argument.
        }

        //Once new nutrition is prepared, we find the matching object in our list of ingredients
        //to add and make the swap.
        foreach(var record in IngredientsToAdd)
        {
            if(record.CheckForEquality(SelectedIngredient))
            {
                record.AlternateNutrition = newNutrition;
                record.UseItemNutrition = false;
                Console.WriteLine("Changes made?");
            }
        }

        //Just to update the collection so Avalonia knows to re-display.
        ObservableCollection<Ingredient> temp = new();
        foreach(var record in IngredientsToAdd)
        {
            temp.Add(record);
        }
        IngredientsToAdd.Clear();
        foreach(var record in temp)
        {
            IngredientsToAdd.Add(record);
        }

        SelectedIngredient = null;
        IngredientSelected = false;
        CustomNutritionEnable();
    }

    /// <summary> Uses user inputs to replace the nutrition of SelectedIngredient and add
    /// custom nutrition info. </summary>
    [RelayCommand]
    private void ReplaceNutritionWithManualInputs ()
    {
        if (SelectedIngredient == null) {DisplayError("notSelected","ingredient","replacing nutrition info"); return;}

        List<string?> inputs = new() {CaloriesInput, TotalFatInput, SaturatedFatInput, TransFatInput,
                               CholesterolInput, SodiumInput, TotalCarbohydratesInput, DietaryFiberInput,
                               TotalSugarsInput, AddedSugarsInput, ProteinInput, VitaminDInput,
                               CalciumInput, IronInput, PotassiumInput};

        List<double> doubles = new();

        //check to make sure all inputs are valid numbers
        if(!ConvertStringsToDoubles(inputs, ref doubles)) {DisplayError("doubleParseError","custom nutrition input", FindUnsuccessfulParse(inputs, doubles)); return;}
    
        //creates the new nutrition input with what was given by the user
        NutritionFacts newNutrition = new("new", doubles[0], doubles[1], doubles[2], doubles[3],
                                          doubles[4], doubles[5], doubles[6], doubles[7],
                                          doubles[8], doubles[9], doubles[10], doubles[11],
                                          doubles[12], doubles[13], doubles[14]);
    
        //Loops through and replaces all matches with the new nutrition info
        foreach(var record in IngredientsToAdd)
        {
            if(record.CheckForEquality(SelectedIngredient))
            {
                record.AlternateNutrition = newNutrition;
                record.UseItemNutrition = false;
                Console.WriteLine("Changes made?");
            }
        }

        //Code to update the collection in a way that Avalonia can detect so it renders new list
        ObservableCollection<Ingredient> temp = new();
        foreach(var record in IngredientsToAdd)
        {
            temp.Add(record);
        }
        IngredientsToAdd.Clear();
        foreach(var record in temp)
        {
            IngredientsToAdd.Add(record);
        }

        SelectedIngredient = null;
        IngredientSelected = false;
        CustomNutritionEnable();
    }

    /// <summary> Replaces the nutrition of SelectedIngredient with a blank NutritionInfo object. </summary>
    [RelayCommand]
    private void ReplaceNutritionWithNothing ()
    {
        if (SelectedIngredient == null) {DisplayError("notSelected","ingredinet","replacing nutrition info"); return;}

        //Empty nutrition
        NutritionFacts newNutrition = new("new");
    
        //Takes all ingredients matching with SelectedIngredient and replaces nutrition info with our blank
        foreach(var record in IngredientsToAdd)
        {
            if(record.CheckForEquality(SelectedIngredient))
            {
                record.AlternateNutrition = newNutrition;
                record.UseItemNutrition = false;
                Console.WriteLine("Changes made?");
            }
        }

        //Way to update the collection so Avalonia knows to re-render.
        ObservableCollection<Ingredient> temp = new();
        foreach(var record in IngredientsToAdd)
        {
            temp.Add(record);
        }
        IngredientsToAdd.Clear();
        foreach(var record in temp)
        {
            IngredientsToAdd.Add(record);
        }

        SelectedIngredient = null;
        IngredientSelected = false;
        CustomNutritionEnable();
    }
    
    /// <summary> Toggles view between the adding ingredients section and the adding
    /// instructions section. </summary>
    [RelayCommand]
    private void FromIngredientsToSteps ()
    {
        if (AddingIngredients)
        {
            AddingIngredients = false;
            AddingInstructions = true;
        }
        else if (AddingInstructions)
        {
            AddingIngredients = true;
            AddingInstructions = false;
        }
    }

    /// <summary> Moves the position of SelectedInstruction in InstructionsToAdd to the index
    /// before, or does nothing if it is already at the start. </summary>
    [RelayCommand]
    private void MoveInstructionUp ()
    {
        //see equivalent for Ingredients
        if (SelectedInstruction == null) {DisplayError("notSelected","instruction","moving up"); return;}

        int selectedInstructionIndex = -1;

        for (int i = 0; i < InstructionsToAdd.Count; i++)
        {
            if(InstructionsToAdd[i].CheckForEquality(SelectedInstruction))
            {
                if (i == 0) {return;}

                selectedInstructionIndex = i;
                break;
            }
        }

        if (selectedInstructionIndex == -1) {Console.WriteLine("Couldn't find selected instruction in list!"); return;}

        Instruction temp = InstructionsToAdd[selectedInstructionIndex - 1];
        InstructionsToAdd[selectedInstructionIndex - 1] = SelectedInstruction;
        InstructionsToAdd[selectedInstructionIndex] = temp;

        for (int i = 0; i < InstructionsToAdd.Count; i++)
        {
            InstructionsToAdd[i].StepNumber = i + 1;
        }

        List<Instruction> listtmp = new();
        foreach(var record in InstructionsToAdd)
        {
            listtmp.Add(record);
        }
        InstructionsToAdd.Clear();
        foreach(var record in listtmp)
        {
            InstructionsToAdd.Add(record);
        }

        SelectedInstruction = null;
        InstructionSelected = false;
    }

    /// <summary> Moves the position of SelectedInstruction in InstructionsToAdd to the index
    /// after, or does nothing if it is already at the end. </summary>
    [RelayCommand]
    private void MoveInstructionDown ()
    {
        //See equivalent for Ingredient
        if (SelectedInstruction == null) {DisplayError("notSelected","instruction","moving down"); return;}

        int selectedInstructionIndex = -1;

        for (int i = 0; i < InstructionsToAdd.Count; i++)
        {
            if(InstructionsToAdd[i].CheckForEquality(SelectedInstruction))
            {
                if (i == InstructionsToAdd.Count - 1) {return;}

                selectedInstructionIndex = i;
                break;
            }
        }

        if (selectedInstructionIndex == -1) {Console.WriteLine("Couldn't find selected instruction in list!"); return;}

        Instruction temp = InstructionsToAdd[selectedInstructionIndex + 1];
        InstructionsToAdd[selectedInstructionIndex + 1] = SelectedInstruction;
        InstructionsToAdd[selectedInstructionIndex] = temp;

        for (int i = 0; i < InstructionsToAdd.Count; i++)
        {
            InstructionsToAdd[i].StepNumber = i + 1;
        }

        List<Instruction> listtmp = new();
        foreach(var record in InstructionsToAdd)
        {
            listtmp.Add(record);
        }
        InstructionsToAdd.Clear();
        foreach(var record in listtmp)
        {
            InstructionsToAdd.Add(record);
        }

        SelectedInstruction = null;
        InstructionSelected = false;
    }

    /// <summary> Deletes SelectedInstruction from InstructionsToAdd.</summary>
    [RelayCommand]
    private void DeleteInstruction ()
    {
        //See equivalent for ingredients
        if (SelectedInstruction == null) {DisplayError("notSelected","instruction","deleting"); return;}

        List<Instruction> listtmp = new();
        foreach(var record in InstructionsToAdd)
        {
            if (!record.CheckForEquality(SelectedInstruction))
            {
                listtmp.Add(record);   
            }
        }
        InstructionsToAdd.Clear();
        foreach(var record in listtmp)
        {
            InstructionsToAdd.Add(record);
        }

        for (int i = 0; i < InstructionsToAdd.Count; i++)
        {
            InstructionsToAdd[i].StepNumber = i + 1;
        }

        SelectedInstruction = null;
        InstructionSelected = false;
    }

    /// <summary> A bound function which takes information from inputs (assuming everything is
    /// filled out correctly) and creates an Instruction object which is added to a collection. </summary>
    [RelayCommand]
    private void AddNewInstruction ()
    {
        //If where you write the instructions is empty, it doesn't continue with adding the object
        if(InstructionInput == null || InstructionInput == "")
        {
            DisplayError("emptyString", "instruction", InstructionInput);
        }
        else
        {
            numberOfSteps++; //Increases the step number so the steps are sequential
            Instruction toAdd = new(numberOfSteps, InstructionInput); //creates new Instruction object
            InstructionsToAdd.Add(toAdd);//Adds that created object to the collection
        }
    }

    /// <summary> Toggles between the section for adding instructions to the review page. </summary>
    [RelayCommand]
    private void FromInstructionstoReview ()
    {
        if (AddingInstructions)
        {
            AddingInstructions = false;
            ReviewingNewRecipe = true;
        }
        else if (ReviewingNewRecipe)
        {
            AddingInstructions = true;
            ReviewingNewRecipe = false;
        }
    }

    /// <summary> A bound function that takes information, such as the recipe name and the servings made, as well as
    /// the stored collections of ingredients and instructions filled out in previous secitons to
    /// create a recipe blueprint, which leads the constructor to write data to csv files. </summary>
    [RelayCommand]
    private void CreateRecipe()
    {
        //Makes sure all information for the recipes is filled in correctly
        if(RecipeNameInput == null || RecipeNameInput == "") {DisplayError("emptyString","recipe name",null); return;}
        if(ServingsPerRecipeInput == null || ServingsPerRecipeInput == "") {DisplayError("emptyString","servings per recipe", null); return;}

        if(!CheckForValidFileName(RecipeNameInput)) {DisplayError("custom","Your recipe name cannot contain characters that would make for an invalid file name!",null); return;}

        double inputAsDouble;

        if(!TryParse2(ServingsPerRecipeInput, out inputAsDouble)) {DisplayError("doubleParseError","servings per recipe",ServingsPerRecipeInput); return;}

        if(File.Exists(RECIPES_FILE))
        {
            using(StreamReader reader = new(RECIPES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<RecipeBlueprint>();

                foreach(var record in records)
                {
                    if(RecipeNameInput == record.Name)
                    {
                        DisplayError("notUnique", "recipe name", record.Name);
                        return;
                    }
                }
            }
        }
        
        /*If so, creates the recipe blueprint, where the RecipeBluebrint constructor (when used
        like this) will execute a long series of code that not only writes the RecipeBlueprint to
        recipes.csv, but writes corresponding csv files for the instructions and ingredients, whose
        names are stores in the blueprint so they can be recalled later when making a Recipe object
        from the blueprint*/
        new RecipeBlueprint(RecipeNameInput, inputAsDouble, IngredientsToAdd, InstructionsToAdd);
        IngredientsToAdd.Clear();
        InstructionsToAdd.Clear();
        
    }
    
    /// <summary> A bound function that reads all RecipeBlueprint objects from recipes.csv and
    /// creates Recipe objects out of each blueprint, loading ingredient and instruction data in the
    /// process. </summary>
    [RelayCommand]
    private void LoadRecipes()
    {
        //If recipes.csv cannot be found (no recipe has been entered yet), a recipe load is not attempted
        if(!File.Exists(RECIPES_FILE))
        {
            DisplayError("fileNotFound","recipes",RECIPES_FILE);
        }
        //Otherwise, it grabs recipe info from recipes.csv
        else
        {
            RecipesToDisplay.Clear();
            BlueprintsToMake.Clear();
            //Reading from recipes.csv
            using(StreamReader reader = new(RECIPES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                //All RecipeBlueprint objects are read from recipes.csv and stored in the collection below
                var records = csv.GetRecords<RecipeBlueprint>();

                //Adds each into a collection of RecipeBlueprint objects
                foreach (var record in records)
                {
                    BlueprintsToMake.Add(record);
                }

                //Assuming recipes.csv was not empty, the code below executes
                if(BlueprintsToMake.Count() > 0) 
                {
                    //Creates a Recipe object from each RecipeBlueprint in the collection
                    foreach (var record in BlueprintsToMake)
                    {
                        if (RecipeNameFilter != "" && RecipeNameFilter != null)
                        {
                            if(record.Name == null) {continue;}
                            if(!record.Name.ToLower().Contains(RecipeNameFilter.ToLower()))
                            {
                                continue;
                            }
                        }
                        Recipe toAdd = new(record);//Creating the Recipe object

                        //Adds the created object the Recipe collection for display in a ListBox
                        RecipesToDisplay.Add(toAdd);
                    }

                    Console.WriteLine("Recipes created: " + RecipesToDisplay.Count());
                    RecipeSelected = false;
                }
                //If recipes.csv was empty, the code below is executed
                else
                {
                    Console.WriteLine("No recipes to load! (csv exists)");
                }
            }
        }
    }
    
    /// <summary> Removes matches with SelectedRecipe from recipes.csv and deletes associated
    /// csv files containing ingredient and instruction lists. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private void DeleteRecipe()
    {
        if (SelectedRecipe == null) {DisplayError("notSelected","recipe","deleting"); return;}
        
        if (File.Exists(RECIPES_FILE))
        {
            //Gets a list of all recipeBlueprints minus those that have a matching name with the
            //recipe selected for deletion. Since recipe names must be unique, this is a sufficient
            //method to check for matches.
            List<RecipeBlueprint> toWrite = new();

            using(StreamReader reader = new(RECIPES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<RecipeBlueprint>();

                foreach (var record in records)
                {
                    if (record.Name != SelectedRecipe.Name)
                    {
                        toWrite.Add(record);
                    }
                    else//enters this code if there is a match in names
                    {
                        /*The code later removes the blueprint from recipes.csv, but the files
                        containing ingredients and instructiosn is untouched, so we need to
                        manually delete these.*/
                        if(record.IngredientsFilePath != null)
                        File.Delete(Path.Combine(LOCAL_PATH, record.IngredientsFilePath));
                        if(record.InstructionsFilePath != null)
                        File.Delete(Path.Combine(LOCAL_PATH, record.InstructionsFilePath));
                    }
                }
            }

            //Writes all found blueprints that weren't matches, effectively erasing the matches from memory
            using(FileStream stream = new(RECIPES_FILE, FileMode.Create, FileAccess.Write))
            using(StreamWriter writer = new(stream))
            using(CsvWriter csv = new(writer, CultureInfo.InvariantCulture))
            {
                csv.WriteRecords(toWrite);
            }

            RecipeSelected = false;
            LoadRecipes();
        }
        else
        {
            DisplayError("fileNotFound","recipes",RECIPES_FILE);
        }
    }

    /// <summary> Opens the review recipe page for adding a new recipe and fills with information
    /// from the selected recipe so it can be viewed and edited. </summary>
    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private void ViewRecipe()
    {
        if (SelectedRecipe == null) {DisplayError("notSelected","recipe","viewing"); return;}

        //switches view to the review recipe section for adding a new recipe
        PurposeChoice = "Add a new recipe";
        EditingRecipe = true;
        AddingIngredients = false;
        AddingInstructions = false;
        ReviewingNewRecipe = true;

        //clears any ingredients or instructions that happen to be left behind from a previous session
        IngredientsToAdd.Clear();
        InstructionsToAdd.Clear();

        //Copies ingredient and instruction lists from the selected recipe to IngredientsToAdd and
        //InstructionsToAdd, respectively, so they can be viewed and edited.
        foreach (var record in SelectedRecipe.RecipeIngredients)
        {
            IngredientsToAdd.Add(record);
        }

        foreach (var record in SelectedRecipe.RecipeInstructions)
        {
            InstructionsToAdd.Add(record);
        }

        //Loads in data from the recipe for user inputs
        RecipeNameInput = SelectedRecipe.Name;
        ServingsPerRecipeInput = SelectedRecipe.Servings.ToString();
    }

    /// <summary> Same code as CreateRecipe, except will append "copy" to the recipe name if
    /// it remains unchanged from the original. Makes a copy of a reciep the user is viewing. </summary>
    [RelayCommand]
    private void CreateRecipeCopy ()
    {
        //Makes sure all information for the recipes is filled in correctly
        if(RecipeNameInput == null || RecipeNameInput == "") {DisplayError("emptyString","recipe name",null); return;}
        if(ServingsPerRecipeInput == null || ServingsPerRecipeInput == "") {DisplayError("emptyString","servings per recipe", null); return;}
        else
        {
            foreach(var record in RecipesToDisplay)
            {
                if(RecipeNameInput == record.Name)
                {
                    RecipeNameInput = RecipeNameInput + " Copy";
                    break;
                }
            }
        }

        double inputAsDouble;

        if(!TryParse2(ServingsPerRecipeInput, out inputAsDouble)) {DisplayError("doubleParseError","servings per recipe", ServingsPerRecipeInput); return;}

        if(File.Exists(RECIPES_FILE))
        {
            using(StreamReader reader = new(RECIPES_FILE))
            using(CsvReader csv = new(reader, CultureInfo.InvariantCulture))
            {
                var records = csv.GetRecords<RecipeBlueprint>();

                foreach(var record in records)
                {
                    if(RecipeNameInput == record.Name)
                    {
                        DisplayError("notUnique", "recipe name", record.Name);
                        return;
                    }
                }
            }
        }
        
        /*If so, creates the recipe blueprint, where the RecipeBluebrint constructor (when used
        like this) will execute a long series of code that not only writes the RecipeBlueprint to
        recipes.csv, but writes corresponding csv files for the instructions and ingredients, whose
        names are stores in the blueprint so they can be recalled later when making a Recipe object
        from the blueprint*/
        else
        {
            new RecipeBlueprint(RecipeNameInput, inputAsDouble, IngredientsToAdd, InstructionsToAdd);
            IngredientsToAdd.Clear();
            InstructionsToAdd.Clear();
        }
    }

    /// <summary> Removes the recipe the user is currently viewing and creates a new one
    /// with the changes made by the user and adds that to recipes.csv. </summary>
    [RelayCommand]
    private void ReplaceSelectedRecipeWithEdit ()
    {
        if (SelectedRecipe == null) {DisplayError("custom","Soemthing happened and we no longer know what recipe you are trying to edit, so your edits cannot be performed.",null); return;}

        RecipeNameInput = SelectedRecipe.Name;
        
        DeleteRecipe();
        CreateRecipe();
    }

    /// <summary> The private internal variable for PurposeChoice. </summary>
    private string? _purposeChoice;

    /// <summary> When this value is changed, it triggers a set function which sets
    /// corresponding sections to become visible and will prepare the necessary data
    /// for each section (such as creating a collection of all unique items from items.csv). </summary>
    public string? PurposeChoice
    {
        get => _purposeChoice; //default get function for returning value of _purposeChoice
        set
        {
            //Makes sure the value was changed successfully and wasn't changed to a null value
            if(SetProperty(ref _purposeChoice, value) && value != null)
            {
                //Makes all sections invisible before setting one to be visible, to avoid making multiple visible on accident
                AddingRecipe = false;
                AddingIngredients = false;
                NeedMoreServingInfo = false;
                AddingInstructions = false;
                ViewingRecipe = false;

                IngredientSelected = false;
                InstructionSelected = false;
                ReviewingNewRecipe = false;
                RecipeSelected = false;

                EditingRecipe = false;

                //If option is chosen from combobox at top of page to add a recipe
                if (value == "Add a new recipe")
                {
                    IngredientsToAdd.Clear();
                    InstructionsToAdd.Clear();

                    AddingRecipe = true;//section for adding recipe becomes visible
                    AddingIngredients = true;//First subsection of adding ingredients becomes visible

                    GetSupergroups(Supergroups);
                    AlphabetizeStringsAndUpdate(Supergroups);
                    
                }
                //If this option from the combobox is chosen, it sets the corresponding controls to be visible
                if (value == "See existing recipes")
                {
                    BlueprintsToMake.Clear();
                    RecipesToDisplay.Clear();
                    ViewingRecipe = true;
                    RecipeSelected = false;
                }

                
            }
        }
    }

    /// <summary> Internal variable managed by SupergroupChoice. </summary>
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

                CategoryChoice = null;

                Console.WriteLine(value);

                GetCategoriesInSupergroup(value, Categories);
                AlphabetizeStringsAndUpdate(Categories);
            }
        }
    }
    
    /// <summary> Internal variable managed by CategoryChoice. </summary>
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
 
    /// <summary> Internal variable managed by NutritionChoice. </summary>
    private string? _nutritionChoice;

    /// <summary> For use with a combobox where the user is choosing how they want to replace
    /// the nutritional info of a selected ingredient. Different choices will load different
    /// controls for adding nutrition information. </summary>
    public string? NutritionChoice
    {
        get => _nutritionChoice;
        set
        {
            if(SetProperty(ref _nutritionChoice, value) && value != null)
            {
                AddingCustomNutritionChoiceMade = false;
                IgnoringNutrition = false;
                if (value == "Choose items to copy nutrition from")
                {
                    AddingCustomNutritionManually = false;
                    AddingCustomNutritionChoiceMade = true;
                }
                else if (value == "Input nutrition manually")
                {
                    AddingCustomNutritionManually = true;
                    AddingCustomNutritionChoiceMade = true;
                }
                else if (value == "Ignore nutrition for this item")
                {
                    IgnoringNutrition = true;
                }
            }
        }
    }

    /// <summary> Internal variable managed by SelectedItemIndex. </summary>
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

                foreach (var record in UniqueItems)
                {
                    if (itemNameToFind == record.Name + " (" + record.PurchaseStore + ")")
                    {
                        SelectedItem = record;
                        break;
                    }
                }

                if (SelectedItem != null) 
                {
                    PriceTypeInput = SelectedItem.PriceType;

                    bool itemUnitIsUnique = true;

                    foreach(var record in PriceTypes)
                    {
                        ServingUnits.Add(record);
                        if(SelectedItem.ServingSizeUnit == record)
                        {
                            itemUnitIsUnique = false;
                        }
                    }
                    if(itemUnitIsUnique && SelectedItem.ServingSizeUnit != null)
                    {
                        ServingUnits.Add(SelectedItem.ServingSizeUnit);
                    }
                }
            }
        }
    }

    /// <summary> A collection of Recipe objects, bound to a ListBox and displayed when the option
    /// to view all recipes is selected. Created from all the RecipeBlueprint objects in the
    /// BlueprintsToMake collection, which is pulled from recipes.csv </summary>
    public ObservableCollection<Recipe> RecipesToDisplay { get; } = new() { };

    /// <summary> A collection of all RecipeBlueprint objects pulled from recipes.csv and
    /// used to make all the recipes found in the Recipes object collection, RecipesToDisplay </summary>
    public ObservableCollection<RecipeBlueprint> BlueprintsToMake { get; } = new() { };
    
    /// <summary> A list of Ingredient objects which is added to by the user and is used in
    /// creating recipe blueprints when making a new recipe. </summary>
    public ObservableCollection<Ingredient> IngredientsToAdd { get; } = new() { };
    
    /// <summary> A list of items whose nutrition info will be summed and used to replace
    /// the nutrition info of a selected item. </summary>
    public ObservableCollection<Ingredient> ItemsForNutrition { get; } = new() {};

    /// <summary> A collection of all items found in items.csv, minus those with identical
    /// IDs. Note that Items in here may not represent the latest price point. </summary>
    public ObservableCollection<Item> UniqueItems { get; } = new() { };

    /// <summary> A list of Instruction objects which is added to by the user and is used in
    /// creating recipe blueprints when making a new recipe. </summary>
    public ObservableCollection<Instruction> InstructionsToAdd { get; } = new() { };

    /// <summary> The choices the user can select from at the combobox at the top of the page.
    /// Selecting each option corresponds with code executed in PurposeChoices and will make
    /// certain controls in the axaml visible for performing different actions. </summary>
    public ObservableCollection<string> PurposeChoices { get; } = new()
    {
        "Add a new recipe",
        "See existing recipes"
    };

    /// <summary> The choices for how a user can replace the nutritional info of an
    /// ingredient. Use with NutritionChoice in a combobox. </summary>
    public ObservableCollection<string> NutritionChoices { get; } = new()
    {
        "Choose items to copy nutrition from",
        "Input nutrition manually",
        "Ignore nutrition for this item"
    };

    /// <summary> Supergroup names to display in a combobox for choosing an item. </summary>
    public ObservableCollection<string> Supergroups { get; } = new() {};

    /// <summary> Category names to display in a combobox for choosing an item. </summary>
    public ObservableCollection<string> Categories { get; } = new() {};

    /// <summary> A collection of string that correspond with the Item objects in UniqueItems,
    /// containing the name and store of each. Used in comboboxes for selecting items by their
    /// names and stores. </summary>
    public ObservableCollection<string> UniqueItemNames { get; } = new() {};

    /// <summary> Choice of units for inputting ingredients. Should include all the defaults
    /// as well as the serving size unit for the selected item. </summary>
    public ObservableCollection<string> ServingUnits { get; } = new();

    /// <summary> A bound variable that corresponds to the item selected in the ListBox which
    /// RecipesToDisplay is bound to. </summary>
    [ObservableProperty]
    private Recipe? _selectedRecipe;

    /// <summary> A bound variable that corresponds to the ingredient selected in the ListBox
    /// which IngredientsToAdd is bound to. </summary>  
    [ObservableProperty]
    private Ingredient? _selectedIngredient;

    /// <summary> A variable which contains the currently-selected item for choosing the
    /// item that an ingredient contains (where it gets price and nutrition info from). </summary>
    [ObservableProperty]
    private Item? _selectedItem;

    /// <summary> A bound variable that corresponds to the instruction selected in the ListBox
    /// which InstructionsToAdd is bound to. </summary>
    [ObservableProperty]
    private Instruction? _selectedInstruction;

    /// <summary> A variable bound to an input for a new ingredient's name. </summary>
    [ObservableProperty]
    private string? _ingredientName;

    /// <summary> A variable bound to an input for the units a new ingredient is measured in. </summary>
    [ObservableProperty]
    private string? _ingredientUnit;
    
    /// <summary> A variable bound to an input for the text of an instruction step. 
    /// Alongside IngredientAmount, makes up the full description of how much ingredient to use in a 
    /// recipe.</summary>
    [ObservableProperty]
    private string? _instructionInput;

    /// <summary> A variable bound to an input for the name of a recipe the user is creating. </summary>
    [ObservableProperty]
    private string? _recipeNameInput;

    /// <summary> A variable bound to an input for the amount of ingredient being used in a recipe.
    /// Alongside IngredientUnit, makes up the full description of how much ingredient to use in a 
    /// recipe. </summary>
    [ObservableProperty]
    private string? _ingredientAmount;

    /// <summary> A variable bound to an input for the amount of servings a recipe creates when
    /// the instructions are followed and listed ingredient amounts are used. </summary>
    [ObservableProperty]
    private string? _servingsPerRecipeInput;

    /// <summary> For inputting the servings of an ingredient used in a recipe directly. The
    /// control this variable is bound to only displays if the program is unable to convert
    /// between the user's ingredient unit input and the serving size unit. </summary>
    [ObservableProperty]
    private string? _directServingAmountInput;

    /// <summary> Name filter used when loading recipes. Only recipe names that at least partially
    /// contain this input will be loaded (not case sensitive). </summary>
    [ObservableProperty]
    private string? _recipeNameFilter;
    
    /// <summary> A variable which keeps track of which step number a user is on while they
    /// are adding new instructions for a recipe. </summary>
    private int numberOfSteps = 0;

    /// <summary> A bound variable that controls whether or not the controls for adding a
    /// new recipe are visible. If true, they are visible. </summary>
    [ObservableProperty]
    private bool _addingRecipe = false;

    /// <summary> A bound variable that controls whether or not the controls for adding
    /// ingredients for a new recipe are visible. If true, they are visible. </summary>
    [ObservableProperty]
    private bool _addingIngredients = false;

    /// <summary> When true, displays controls for choosing categories in the group. </summary>
    [ObservableProperty]
    private bool _supergroupChosen = false;

    /// <summary> When true, displays controls for choosing items in the category. </summary>
    [ObservableProperty]
    private bool _categoryChosen = false;

    /// <summary> When true, displays controls dependent on an item being loaded. </summary>
    [ObservableProperty]
    private bool _uniqueItemChosen = false;

    /// <summary> Becomes true if cannot convert between ingredient unit chosen by the user
    /// and the unit of the item's serving size. Displays controls for setting the servings
    /// per recipe when true. </summary>
    [ObservableProperty]
    private bool _needMoreServingInfo = false;

    /// <summary> Becomes true if an object is selected from the ListBox that SelectedIngredient
    /// is bound to. Makes controls for manipulating that object visible. </summary>
    [ObservableProperty]
    private bool _ingredientSelected = false;

    /// <summary> Controls whether controls for adding a new ingredient or controls for adding
    /// custom nutrition info are visible (former = false, latter = true). </summary>
    [ObservableProperty]
    private bool _addingCustomNutritionalInfo = false;

    /// <summary> When true, allows for controls for adding custom nutrition info to display. </summary>
    [ObservableProperty]
    private bool _addingCustomNutritionChoiceMade = false;

    /// <summary> When true, displays controls for putting in each nutrition info individually. </summary>
    [ObservableProperty]
    private bool _addingCustomNutritionManually;

    /// <summary> When true, displays button that, when pressed, negates all nutrition info for the item. </summary>
    [ObservableProperty]
    private bool _ignoringNutrition;

    /// <summary> A bound variable that controls whether or not the controls for adding
    /// instructions for a new recipe are visible. If true, they are visible. </summary>
    [ObservableProperty]
    private bool _addingInstructions = false;

    /// <summary> Becomes true if an object is selected from the ListBox that SelectedInstruction
    /// is bound to. Makes controls for manipulating that object visible. </summary>
    [ObservableProperty]
    private bool _instructionSelected = false;

    /// <summary> When true, controls for viewing recipe summary and adding core recipe info
    /// before creating is visible. </summary>
    [ObservableProperty]
    private bool _reviewingNewRecipe = false;

    /// <summary> A bound variable that controls whether or not the controls for viewing
    /// and editing recipes are visible. If true, they are visible. </summary>
    [ObservableProperty]
    private bool _viewingRecipe = false;

    /// <summary> When true, allows functions for manipulating recipe objects executable. </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteRecipeCommand), nameof(ViewRecipeCommand))]
    private bool _recipeSelected = false;

    /// <summary> When visible, makes different controls visible on the "Review Recipe"
    /// page for making recipe copies or edits. </summary>
    [ObservableProperty]
    private bool _editingRecipe = false;
}