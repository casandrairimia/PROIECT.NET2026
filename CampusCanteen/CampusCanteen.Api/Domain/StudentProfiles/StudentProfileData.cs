namespace CampusCanteen.Api.Domain.StudentProfiles;

public sealed record StudentProfileData(
    string? FullName,
    string? Phone,
    bool Vegetarian,
    bool GlutenFree,
    bool LactoseFree,
    bool OrderNotifications,
    string[]? Allergens = null);
