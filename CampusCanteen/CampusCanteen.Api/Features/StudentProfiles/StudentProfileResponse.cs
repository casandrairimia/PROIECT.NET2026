using CampusCanteen.Api.Domain.StudentProfiles;

namespace CampusCanteen.Api.Features.StudentProfiles;

public sealed record StudentProfileResponse(
    string FullName,
    string? Phone,
    bool Vegetarian,
    bool GlutenFree,
    bool LactoseFree,
    bool OrderNotifications,
    string Email,
    string[] Allergens)
{
    public static StudentProfileResponse From(StudentProfile profile, string email) =>
        new(profile.FullName, profile.Phone, profile.Vegetarian,
            profile.GlutenFree, profile.LactoseFree, profile.OrderNotifications, email, profile.Allergens);
}
