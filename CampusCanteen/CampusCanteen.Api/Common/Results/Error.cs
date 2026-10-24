namespace CampusCanteen.Api.Common.Results;

// FieldErrors este optional: doar contractele care returneaza erori pe campuri
// (ex. UpdateDailyMenu) il folosesc; restul pastreaza trei argumente.
public sealed record Error(
    ErrorType Type,
    string Code,
    string Message,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null);
