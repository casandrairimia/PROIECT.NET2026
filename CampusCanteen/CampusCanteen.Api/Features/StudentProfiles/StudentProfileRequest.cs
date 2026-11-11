using CampusCanteen.Api.Domain.StudentProfiles;

namespace CampusCanteen.Api.Features.StudentProfiles;

public sealed record StudentProfileRequest(
    string? FullName,
    string? Phone = null,
    bool Vegetarian = false,
    bool GlutenFree = false,
    bool LactoseFree = false,
    bool OrderNotifications = true,
    string[]? Allergens = null)
{
    public StudentProfileData ToData() =>
        new(FullName, Phone, Vegetarian, GlutenFree, LactoseFree, OrderNotifications, Allergens);
}
