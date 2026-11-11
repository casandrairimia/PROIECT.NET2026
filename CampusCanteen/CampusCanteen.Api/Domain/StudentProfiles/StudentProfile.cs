using CampusCanteen.Api.Domain.Common;

namespace CampusCanteen.Api.Domain.StudentProfiles;

public sealed class StudentProfile
{
    public const int FullNameMaxLength = 120;
    public const int PhoneMaxLength = 32;

    private StudentProfile() { }

    public Guid StudentId { get; private set; }
    public string FullName { get; private set; } = null!;
    public string? Phone { get; private set; }
    public bool Vegetarian { get; private set; }
    public bool GlutenFree { get; private set; }
    public bool LactoseFree { get; private set; }
    public bool OrderNotifications { get; private set; }
    public string[] Allergens { get; private set; } = [];
    public long Version { get; private set; }

    public static Result<StudentProfile> Create(Guid studentId, StudentProfileData data)
    {
        if (studentId == Guid.Empty)
            return Result<StudentProfile>.Failure(
                Error.Validation("StudentProfile.InvalidStudentId", "Student ID is required."));

        var profile = new StudentProfile { StudentId = studentId };
        var applied = profile.Apply(data);
        return applied.IsSuccess
            ? Result<StudentProfile>.Success(profile)
            : Result<StudentProfile>.Failure(applied.Error);
    }

    public Result<bool> Update(StudentProfileData data)
    {
        var applied = Apply(data);
        if (applied.IsSuccess)
            Version++;

        return applied;
    }

    private Result<bool> Apply(StudentProfileData data)
    {
        var fullName = data.FullName?.Trim();
        if (string.IsNullOrEmpty(fullName) || fullName.Length > FullNameMaxLength)
            return Result<bool>.Failure(Error.Validation(
                "StudentProfile.InvalidFullName",
                $"Full name must contain between 1 and {FullNameMaxLength} characters."));

        var phone = data.Phone?.Trim();
        if (phone?.Length > PhoneMaxLength)
            return Result<bool>.Failure(Error.Validation(
                "StudentProfile.InvalidPhone",
                $"Phone must contain at most {PhoneMaxLength} characters."));

        if (data.Allergens is { } allergens)
        {
            if (allergens.Length > 50 || allergens.Any(value =>
                    string.IsNullOrWhiteSpace(value) || value.Trim().Length > 100))
                return Result<bool>.Failure(Error.Validation(
                    "StudentProfile.InvalidAllergens",
                    "Introdu cel mult 50 de alergeni, fiecare având între 1 și 100 de caractere."));

            Allergens = allergens.Select(value => value.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        FullName = fullName;
        Phone = string.IsNullOrEmpty(phone) ? null : phone;
        Vegetarian = data.Vegetarian;
        GlutenFree = data.GlutenFree;
        LactoseFree = data.LactoseFree;
        OrderNotifications = data.OrderNotifications;

        return Result<bool>.Success(true);
    }
}
