
namespace CampusCanteen.DemandSeed;

public enum DishCategory
{
    Soup,
    Main,
    Side,
    Salad,
    Dessert,
    Bread
}

public sealed record DemoProduct(
    string Name,
    DishCategory Category,
    decimal Price,
    string[] Ingredients,
    string[] Allergens,
    double Popularity
);

public static class DemoDishCatalog
{
    private static DemoProduct D(
        string name,
        DishCategory category,
        decimal price,
        string ingredients,
        string allergens,
        double popularity = 1.0)
    {
        static string[] Split(string values) =>
            values.Split(
                '|',
                StringSplitOptions.TrimEntries |
                StringSplitOptions.RemoveEmptyEntries);

        return new DemoProduct(
            name,
            category,
            price,
            Split(ingredients),
            Split(allergens),
            popularity);
    }

    public static IReadOnlyList<DemoProduct> All { get; } =
    [
        // =========================================
        // SOUPS (10)
        // =========================================

        D("Ciorbă de perișoare",
            DishCategory.Soup, 5.10m,
            "carne de pui|orez|morcov|smântână|ouă",
            "lapte|ouă|țelină", 1.30),

        D("Ciorbă de legume",
            DishCategory.Soup, 3.10m,
            "cartofi|morcov|ceapă|țelină",
            "țelină", 0.90),

        D("Ciorbă de pasăre",
            DishCategory.Soup, 5.80m,
            "carne de pui|morcov|tăiței|țelină",
            "gluten|țelină", 1.30),

        D("Supă cremă de legume și crutoane",
            DishCategory.Soup, 5.00m,
            "cartofi|broccoli|morcov|crutoane",
            "gluten|țelină", 1.00),

        D("Ciorbă rădăuțeană",
            DishCategory.Soup, 8.90m,
            "carne de pui|smântână|usturoi|ouă",
            "lapte|ouă", 1.50),

        D("Ciorbă de văcuță",
            DishCategory.Soup, 8.20m,
            "carne de vită|cartofi|morcov|țelină",
            "țelină", 1.25),

        D("Supă de roșii cu orez",
            DishCategory.Soup, 5.00m,
            "roșii|orez|ceapă",
            "", 0.85),

        D("Ciorbă de fasole",
            DishCategory.Soup, 6.50m,
            "fasole|ceapă|morcov",
            "", 1.05),

        D("Supă cremă de ciuperci",
            DishCategory.Soup, 6.50m,
            "ciuperci|smântână|ceapă",
            "lapte", 1.10),

        D("Borș de sfeclă",
            DishCategory.Soup, 5.20m,
            "sfeclă|cartofi|morcov",
            "", 0.75),

        // =========================================
        // MAIN COURSES (28)
        // =========================================

        D("Pulpă dezosată de pui la grătar",
            DishCategory.Main, 8.70m,
            "carne de pui|ulei|condimente",
            "", 1.55),

        D("Piept de pui la grătar",
            DishCategory.Main, 10.50m,
            "piept de pui|ulei|condimente",
            "", 1.65),

        D("Ceafă de porc la cuptor",
            DishCategory.Main, 10.20m,
            "ceafă de porc|ulei|condimente",
            "", 1.40),

        D("Șnițel din cotlet de porc",
            DishCategory.Main, 7.10m,
            "carne de porc|făină|ouă",
            "gluten|ouă", 1.55),

        D("Mâncare de praz cu măsline și mămăligă",
            DishCategory.Main, 7.10m,
            "praz|măsline|mălai",
            "", 0.80),

        D("Paste cu ciuperci",
            DishCategory.Main, 4.30m,
            "paste|ciuperci|ceapă",
            "gluten", 1.15),

        D("Ficat de porc la grătar",
            DishCategory.Main, 3.40m,
            "ficat de porc|condimente",
            "", 0.80),

        D("Mușchiuleț de porc la grătar",
            DishCategory.Main, 8.80m,
            "carne de porc|condimente",
            "", 1.20),

        D("Pulpă de pui cu pilaf la cuptor",
            DishCategory.Main, 9.50m,
            "carne de pui|orez|morcov",
            "", 1.45),

        D("Gulaș cu carne de porc",
            DishCategory.Main, 8.60m,
            "carne de porc|cartofi|ardei|roșii",
            "", 1.35),

        D("Spaghetti Bolognese",
            DishCategory.Main, 7.40m,
            "paste|carne de porc|roșii|cașcaval",
            "gluten|lapte", 1.65),

        D("Bulz moldovenesc",
            DishCategory.Main, 6.50m,
            "mălai|brânză|șuncă|ou",
            "lapte|ouă", 1.25),

        D("Fasole bătută",
            DishCategory.Main, 1.90m,
            "fasole|usturoi|ceapă",
            "", 0.85),

        D("Paste Aglio Olio",
            DishCategory.Main, 3.90m,
            "paste|usturoi|ulei de măsline",
            "gluten", 1.10),

        D("Cotlet de porc la grătar",
            DishCategory.Main, 7.10m,
            "cotlet de porc|condimente",
            "", 1.20),

        D("Sarmale cu mămăligă",
            DishCategory.Main, 17.50m,
            "carne de porc|varză|orez|mălai",
            "", 1.55),

        D("Ostropel de pui",
            DishCategory.Main, 13.50m,
            "carne de pui|roșii|usturoi",
            "", 1.30),

        D("Chifteluțe marinate",
            DishCategory.Main, 14.00m,
            "carne tocată|ouă|sos de roșii",
            "ouă|gluten", 1.30),

        D("Piept de pui crispy",
            DishCategory.Main, 16.00m,
            "piept de pui|făină|ouă",
            "gluten|ouă", 1.60),

        D("Tocăniță de ciuperci",
            DishCategory.Main, 12.50m,
            "ciuperci|ceapă|roșii",
            "", 0.95),

        D("Musaca de cartofi",
            DishCategory.Main, 16.00m,
            "cartofi|carne tocată|ouă",
            "ouă|lapte", 1.25),

        D("Lasagna vegetariană",
            DishCategory.Main, 17.50m,
            "paste|legume|brânză",
            "gluten|lapte", 1.05),

        D("Curry de năut",
            DishCategory.Main, 14.00m,
            "năut|roșii|orez|condimente",
            "", 0.90),

        D("Orez cu tofu și legume",
            DishCategory.Main, 14.50m,
            "orez|tofu|morcov|ardei",
            "soia", 0.80),

        D("Pește la cuptor cu lămâie",
            DishCategory.Main, 20.00m,
            "pește|lămâie|ulei",
            "pește", 1.00),

        D("Pui cu sos de smântână",
            DishCategory.Main, 17.00m,
            "carne de pui|smântână|usturoi",
            "lapte", 1.35),

        D("Mâncare de spanac cu ou",
            DishCategory.Main, 12.00m,
            "spanac|ouă|usturoi",
            "ouă", 0.85),

        D("Pilaf cu pui",
            DishCategory.Main, 14.00m,
            "orez|carne de pui|morcov",
            "", 1.20),

        // =========================================
        // SIDE DISHES (15)
        // =========================================

        D("Piure de cartofi",
            DishCategory.Side, 2.90m,
            "cartofi|lapte|unt",
            "lapte", 1.60),

        D("Pilaf de orez cu legume",
            DishCategory.Side, 2.90m,
            "orez|morcov|ceapă",
            "", 1.20),

        D("Cartofi prăjiți",
            DishCategory.Side, 4.30m,
            "cartofi|ulei",
            "", 1.65),

        D("Dovlecei pane",
            DishCategory.Side, 4.00m,
            "dovlecei|făină|ulei",
            "gluten", 0.95),

        D("Mâncare de mazăre",
            DishCategory.Side, 5.00m,
            "mazăre|morcov|ceapă",
            "", 0.95),

        D("Mâncare de linte",
            DishCategory.Side, 3.80m,
            "linte|morcov|ceapă",
            "", 0.85),

        D("Orez sârbesc",
            DishCategory.Side, 3.80m,
            "orez|morcov|ceapă",
            "", 1.20),

        D("Cartofi țărănești",
            DishCategory.Side, 2.50m,
            "cartofi|ceapă|verdeață",
            "", 1.35),

        D("Mămăligă",
            DishCategory.Side, 0.40m,
            "mălai|apă|sare",
            "", 1.00),

        D("Cartofi natur",
            DishCategory.Side, 3.80m,
            "cartofi|pătrunjel",
            "", 1.15),

        D("Cartofi copți cu rozmarin",
            DishCategory.Side, 4.20m,
            "cartofi|rozmarin|ulei",
            "", 1.20),

        D("Legume la abur",
            DishCategory.Side, 4.50m,
            "broccoli|morcov|conopidă",
            "", 0.85),

        D("Broccoli sote",
            DishCategory.Side, 5.10m,
            "broccoli|usturoi|ulei",
            "", 0.75),

        D("Fasole verde sote",
            DishCategory.Side, 4.50m,
            "fasole verde|usturoi|ulei",
            "", 0.80),

        D("Cușcuș cu legume",
            DishCategory.Side, 4.50m,
            "cușcuș|morcov|ardei",
            "gluten", 0.90),

        // =========================================
        // SALADS (9)
        // =========================================

        D("Salată de varză albă și roșie",
            DishCategory.Salad, 1.60m,
            "varză albă|varză roșie",
            "", 1.20),

        D("Salată de roșii",
            DishCategory.Salad, 4.20m,
            "roșii|castraveți|ceapă",
            "", 1.30),

        D("Salată de varză",
            DishCategory.Salad, 1.20m,
            "varză|oțet|ulei",
            "", 1.20),

        D("Salată de castraveți",
            DishCategory.Salad, 3.50m,
            "castraveți|mărar",
            "", 1.00),

        D("Salată de sfeclă roșie",
            DishCategory.Salad, 3.00m,
            "sfeclă roșie|oțet",
            "", 0.85),

        D("Salată de crudități",
            DishCategory.Salad, 4.00m,
            "morcov|țelină|măr",
            "țelină", 0.85),

        D("Salată verde",
            DishCategory.Salad, 3.00m,
            "salată verde|lămâie",
            "", 0.80),

        D("Murături asortate",
            DishCategory.Salad, 3.00m,
            "castraveți murați|gogoșari",
            "", 0.95),

        D("Salată orientală",
            DishCategory.Salad, 6.50m,
            "cartofi|măsline|ceapă|ouă",
            "ouă", 1.05),

        // =========================================
        // DESSERTS (9)
        // =========================================

        D("Savarine",
            DishCategory.Dessert, 3.80m,
            "făină|zahăr|frișcă|dulceață",
            "gluten", 1.35),

        D("Melc cu cremă de vanilie",
            DishCategory.Dessert, 3.60m,
            "făină|cremă de vanilie|zahăr",
            "gluten", 1.25),

        D("Clătite cu gem",
            DishCategory.Dessert, 6.00m,
            "făină|ouă|lapte|gem",
            "gluten|ouă|lapte", 1.50),

        D("Papanași cu smântână și dulceață",
            DishCategory.Dessert, 10.50m,
            "brânză|ouă|făină|dulceață",
            "lapte|ouă|gluten", 1.50),

        D("Plăcintă cu mere",
            DishCategory.Dessert, 5.20m,
            "mere|făină|zahăr",
            "gluten", 1.25),

        D("Ecler cu ciocolată",
            DishCategory.Dessert, 6.80m,
            "făină|lapte|ouă|ciocolată",
            "gluten|lapte|ouă", 1.30),

        D("Budincă de orez",
            DishCategory.Dessert, 4.50m,
            "orez|lapte|zahăr",
            "lapte", 0.90),

        D("Chec cu cacao",
            DishCategory.Dessert, 4.50m,
            "făină|ouă|cacao",
            "gluten|ouă", 1.00),

        D("Negresă",
            DishCategory.Dessert, 5.50m,
            "făină|cacao|zahăr|ouă",
            "gluten|ouă", 1.20),

        // =========================================
        // BREAD (5)
        // =========================================

        D("Japoneză",
            DishCategory.Bread, 1.20m,
            "făină|ouă|lapte|drojdie",
            "gluten|ouă|lapte", 1.10),

        D("Chiflă",
            DishCategory.Bread, 0.70m,
            "făină|drojdie|ulei",
            "gluten", 1.50),

        D("Focaccia cu oregano",
            DishCategory.Bread, 1.60m,
            "făină|ulei de măsline|oregano",
            "gluten", 0.95),

        D("Pâine integrală",
            DishCategory.Bread, 1.00m,
            "făină integrală|drojdie",
            "gluten", 1.00),

        D("Lipie",
            DishCategory.Bread, 1.50m,
            "făină|apă|ulei",
            "gluten", 0.95)
    ];
}
