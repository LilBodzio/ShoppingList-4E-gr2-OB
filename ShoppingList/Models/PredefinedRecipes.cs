using System.Collections.Generic;

namespace ShoppingList.Models;

public static class PredefinedRecipes
{
    public static List<Recipe> Create() => new()
    {
        new Recipe
        {
            IsPredefined = true,
            Name = "Spaghetti carbonara",
            Description = "Makaron ugotuj al dente. Boczek podsmaż na patelni. Jajka utrzyj z parmezanem " +
                          "i pieprzem, a następnie wymieszaj z gorącym makaronem i boczkiem poza ogniem.",
            Ingredients =
            {
                new Ingredient { Name = "Spaghetti", Quantity = 400, Unit = "g", Category = "Inne" },
                new Ingredient { Name = "Boczek", Quantity = 200, Unit = "g", Category = "Mięso" },
                new Ingredient { Name = "Jajka", Quantity = 4, Unit = "szt.", Category = "Nabiał" },
                new Ingredient { Name = "Parmezan", Quantity = 100, Unit = "g", Category = "Nabiał" },
                new Ingredient { Name = "Czarny pieprz", Quantity = 1, Unit = "opak.", Category = "Inne", IsOptional = true }
            }
        },
        new Recipe
        {
            IsPredefined = true,
            Name = "Naleśniki",
            Description = "Z mąki, mleka, jajek i oleju zmiksuj gładkie ciasto, odstaw na 15 minut " +
                          "i smaż cienkie naleśniki na rozgrzanej patelni.",
            Ingredients =
            {
                new Ingredient { Name = "Mąka pszenna", Quantity = 250, Unit = "g", Category = "Inne" },
                new Ingredient { Name = "Mleko", Quantity = 500, Unit = "ml", Category = "Nabiał" },
                new Ingredient { Name = "Jajka", Quantity = 2, Unit = "szt.", Category = "Nabiał" },
                new Ingredient { Name = "Olej", Quantity = 30, Unit = "ml", Category = "Inne" },
                new Ingredient { Name = "Dżem", Quantity = 1, Unit = "opak.", Category = "Inne", IsOptional = true }
            }
        }
    };
}