namespace DefaultNamespace;

public class MenuItem
{
    public Guid Id { get; }
    public string Title { get; }
    public string Description { get; }
    public decimal Price { get; }
    public IReadOnlyList<string> Ingredients { get;}
    public IReadOnlyList<string> Allergens { get; }

    public MenuItem(Guid id, string title, string description, decimal price, string[] ingredients, string[] allergens)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw  new ArgumentNullException("Numele este obligatoriu!");
        }
        if (price <= 0)
            throw new ArgumentException("Pretul trebuie sa fie pozitiv!");

        if (ingredients == null || ingredients.Length == 0)
            throw new ArgumentException("Ingredientele sunt obligatorii!");

        if (ingredients.Any(i => string.IsNullOrWhiteSpace(i)))
            throw new ArgumentException("Ingredient invalid!");

        if (allergens == null)
            throw new ArgumentException("Lista de alergeni nu poate fi null!");

        if (allergens.Any(a => string.IsNullOrWhiteSpace(a)))
            throw new ArgumentException("Alergen invalid!");
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Title = title;
        Price = price;
        Description = description;
        Ingredients = Array.AsReadOnly(ingredients.ToArray());
        Allergens = Array.AsReadOnly(allergens.ToArray());
    }
    
}