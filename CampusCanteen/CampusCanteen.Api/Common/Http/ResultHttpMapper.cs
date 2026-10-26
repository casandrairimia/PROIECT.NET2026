using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Common.Http;

public static class ResultHttpMapper
{
    public static Results<Ok<TResponse>, NotFound> ToGetByIdResult<TResponse>(Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return TypedResults.NotFound();
    }

    public static Results<Ok<IReadOnlyList<GetMenuItemsResponse>>, BadRequest<string>> ToGetMenuItemsResult(
        Result<GetMenuItemsListResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value.Items);

        return TypedResults.BadRequest(result.Error.Message);
    }

    public static Results<Ok<IReadOnlyList<GetDailyMenusResponse>>, BadRequest<string>> ToGetDailyMenusResult(
        Result<GetDailyMenusListResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value.Items);

        return TypedResults.BadRequest(result.Error.Message);
    }

    public static Results<Created<TResponse>, BadRequest<string>> ToCreateMenuItemResult<TResponse>(
        Result<TResponse> result, 
        string locationUri)
    {
        if (result.IsSuccess)
            return TypedResults.Created(locationUri, result.Value);

        return TypedResults.BadRequest(result.Error.Message);
    }

    public static Results<Created<TResponse>, BadRequest<string>, Conflict<string>> ToCreateDailyMenuResult<TResponse>(
        Result<TResponse> result,
        string locationUri)
    {
        if (result.IsSuccess)
            return TypedResults.Created(locationUri, result.Value);

        if (result.Error.Type == ErrorType.Conflict)
            return TypedResults.Conflict(result.Error.Message);

        return TypedResults.BadRequest(result.Error.Message);
    }

    public static Results<Ok<TResponse>, NotFound, BadRequest<string>> ToGetDailyMenuByIdResult<TResponse>(
        Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        if (result.Error.Type == ErrorType.NotFound)
            return TypedResults.NotFound();

        return TypedResults.BadRequest(result.Error.Message);
    }

    public static Results<Ok<TResponse>, NotFound, BadRequest<string>> ToUpdateMenuItemResult<TResponse>(
        Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        if (result.Error.Type == ErrorType.NotFound)
            return TypedResults.NotFound();

        return TypedResults.BadRequest(result.Error.Message);
    }

    public static Results<Ok<TResponse>, NotFound, ValidationProblem> ToUpdateDailyMenuResult<TResponse>(
        Result<TResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        if (result.Error.Type == ErrorType.NotFound)
            return TypedResults.NotFound();

        if (result.Error.FieldErrors is not null && result.Error.FieldErrors.Count > 0)
            return TypedResults.ValidationProblem(result.Error.FieldErrors.ToDictionary(kv => kv.Key, kv => kv.Value));

        var key = result.Error.Code == "entries" ? "entries" : "dailyMenu";
        return TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { [key] = [result.Error.Message] });
    }

    public static Results<NoContent, NotFound<TErrorResponse>, BadRequest<TErrorResponse>> ToDeleteResult<TErrorResponse>(
        Result<bool> result,
        Func<string, TErrorResponse> createErrorResponse)
    {
        if (result.IsSuccess)
            return TypedResults.NoContent();

        if (result.Error.Type == ErrorType.NotFound)
            return TypedResults.NotFound(createErrorResponse(result.Error.Message));

        return TypedResults.BadRequest(createErrorResponse(result.Error.Message));
    }
}
