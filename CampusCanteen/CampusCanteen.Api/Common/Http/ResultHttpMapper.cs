using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Common.Http;

public static class ResultHttpMapper
{
    public static Results<Ok<TResponse>, NotFound> ToGetByIdResult<TResponse>(Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(),
            _ => throw UnexpectedError(result.Error)
        };
    }

    // For handlers that always succeed, such as GetAll.
    public static Ok<TBody> ToOkResult<TResponse, TBody>(
        Result<TResponse> result,
        Func<TResponse, TBody> selectBody) =>
        TypedResults.Ok(selectBody(result.Value));

    public static Results<Ok<TResponse>, NotFound, BadRequest<string>> ToOkWithValidationResult<TResponse>(
        Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(),
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            _ => throw UnexpectedError(result.Error)
        };
    }

    public static Results<Ok<TResponse>, NotFound, BadRequest<string>, Conflict<string>> ToOkWithValidationAndConflictResult<TResponse>(
        Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(),
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => throw UnexpectedError(result.Error)
        };
    }

    public static Results<Created<TResponse>, BadRequest<string>, Conflict<string>> ToCreateResult<TResponse>(
        Result<TResponse> result,
        string locationUri)
    {
        if (result.IsSuccess)
            return TypedResults.Created(locationUri, result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => throw UnexpectedError(result.Error)
        };
    }

    public static Results<Created<TResponse>, BadRequest<string>, NotFound<string>, Conflict<string>> ToCreateWithNotFoundResult<TResponse>(
        Result<TResponse> result,
        string locationUri)
    {
        if (result.IsSuccess)
            return TypedResults.Created(locationUri, result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.NotFound => TypedResults.NotFound(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => throw UnexpectedError(result.Error)
        };
    }

    public static Results<Ok<TResponse>, NotFound, ValidationProblem, Conflict<string>> ToUpdateDailyMenuResult<TResponse>(
        Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        switch (result.Error.Type)
        {
            case ErrorType.NotFound:
                return TypedResults.NotFound();
            case ErrorType.Conflict:
                return TypedResults.Conflict(result.Error.Message);
            case ErrorType.Validation:
                if (result.Error.FieldErrors is not null && result.Error.FieldErrors.Count > 0)
                    return TypedResults.ValidationProblem(result.Error.FieldErrors.ToDictionary(kv => kv.Key, kv => kv.Value));

                var key = result.Error.Code == "entries" ? "entries" : "dailyMenu";
                return TypedResults.ValidationProblem(
                    new Dictionary<string, string[]> { [key] = [result.Error.Message] });
            default:
                throw UnexpectedError(result.Error);
        }
    }

    public static Results<NoContent, NotFound<TErrorResponse>, Conflict<TErrorResponse>> ToDeleteResult<TErrorResponse>(
        Result<bool> result,
        Func<string, TErrorResponse> createErrorResponse)
    {
        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(createErrorResponse(result.Error.Message)),
            ErrorType.Conflict => TypedResults.Conflict(createErrorResponse(result.Error.Message)),
            _ => throw UnexpectedError(result.Error)
        };
    }

    public static Results<NoContent, NotFound, BadRequest<string>, Conflict<string>> ToNoContentWithValidationAndConflictResult(
        Result<bool> result)
    {
        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(),
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => throw UnexpectedError(result.Error)
        };
    }

    public static Results<Ok<TResponse>, BadRequest<string>> ToValidatedOkResult<TResponse>(Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            _ => throw UnexpectedError(result.Error)
        };
    }

    public static Results<NoContent, NotFound, BadRequest<string>> ToValidatedNoContentResult(Result<bool> result)
    {
        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(),
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            _ => throw UnexpectedError(result.Error)
        };
    }

    // Bug guard for an error type the handler cannot return; expected failures never reach it.
    private static InvalidOperationException UnexpectedError(Error error) =>
        new($"Unexpected error type {error.Type} ({error.Code}).");
}
