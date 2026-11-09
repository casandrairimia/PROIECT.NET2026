namespace CampusCanteen.Api.Domain.Common;

public sealed record Error(string Code, string Message, ErrorType Type, IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);
    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);
    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);
    public static Error Unavailable(string code, string message) => new(code, message, ErrorType.Unavailable);
    
    public static Error ValidationWithFields(string code, string message, IReadOnlyDictionary<string, string[]> fieldErrors) 
        => new(code, message, ErrorType.Validation, fieldErrors);
}
