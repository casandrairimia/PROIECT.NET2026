using CampusCanteen.Api.Common.Results;
using CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusCanteen.Api.Common.Http;

// Doar maparile necesare operatiilor refactorizate. Contractele HTTP existente
// raman neschimbate; ErrorType este intern si nu dicteaza singur statusul.
public static class ResultHttpMapper
{
    // 200 cu response | 404 fara corp (inclusiv pentru Guid.Empty)
    public static Results<Ok<GetMenuItemByIdResponse>, NotFound> ToGetMenuItemByIdResult(
        Result<GetMenuItemByIdResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(),
            _ => throw new InvalidOperationException(
                $"Unexpected error type '{result.Error.Type}' for GetMenuItemById.")
        };
    }

    // 201 cu response si Location | 400 cu mesaj string (Validation si Conflict)
    public static Results<Created<CreateMenuItemResponse>, BadRequest<string>> ToCreateMenuItemResult(
        Result<CreateMenuItemResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Created(
                $"/api/menu-items/{result.Value.Id}",
                result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation or ErrorType.Conflict =>
                TypedResults.BadRequest(result.Error.Message),
            _ => throw new InvalidOperationException(
                $"Unexpected error type '{result.Error.Type}' for CreateMenuItem.")
        };
    }

    // 200 cu response | 404 fara corp | 400 cu mesaj string
    public static Results<Ok<UpdateMenuItemResponse>, NotFound, BadRequest<string>> ToUpdateMenuItemResult(
        Result<UpdateMenuItemResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(),
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            _ => throw new InvalidOperationException(
                $"Unexpected error type '{result.Error.Type}' for UpdateMenuItem.")
        };
    }

    // 204 | 404 cu DeleteMenuItemResponse | 400 cu DeleteMenuItemResponse
    // (400 = menu item referentiat de un meniu zilnic; politica ramane in domeniu)
    public static Results<NoContent, NotFound<DeleteMenuItemResponse>, BadRequest<DeleteMenuItemResponse>>
        ToDeleteMenuItemResult(Result<bool> result)
    {
        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(new DeleteMenuItemResponse(result.Error.Message)),
            ErrorType.Conflict => TypedResults.BadRequest(new DeleteMenuItemResponse(result.Error.Message)),
            _ => throw new InvalidOperationException(
                $"Unexpected error type '{result.Error.Type}' for DeleteMenuItem.")
        };
    }

    // 200 cu lista (goala = tot 200 cu [])
    public static Ok<IReadOnlyList<GetMenuItemsResponse>> ToGetMenuItemsResult(
        Result<IReadOnlyList<GetMenuItemsResponse>> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        throw new InvalidOperationException(
            $"Unexpected error type '{result.Error.Type}' for GetMenuItems.");
    }

    // 201 cu response si Location | 400 cu mesaj string (Validation) | 409 cu mesaj string (Conflict)
    public static Results<Created<CreateDailyMenuResponse>, BadRequest<string>, Conflict<string>>
        ToCreateDailyMenuResult(Result<CreateDailyMenuResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Created(
                $"/api/daily-menus/{result.Value.Id}",
                result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.Conflict => TypedResults.Conflict(result.Error.Message),
            _ => throw new InvalidOperationException(
                $"Unexpected error type '{result.Error.Type}' for CreateDailyMenu.")
        };
    }

    // 200 cu response | 400 cu mesaj string (Guid.Empty) | 404 fara corp
    public static Results<Ok<GetDailyMenuByIdResponse>, BadRequest<string>, NotFound>
        ToGetDailyMenuByIdResult(Result<GetDailyMenuByIdResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        return result.Error.Type switch
        {
            ErrorType.Validation => TypedResults.BadRequest(result.Error.Message),
            ErrorType.NotFound => TypedResults.NotFound(),
            _ => throw new InvalidOperationException(
                $"Unexpected error type '{result.Error.Type}' for GetDailyMenuById.")
        };
    }

    // 200 cu lista (goala = tot 200 cu [])
    public static Ok<IReadOnlyList<GetDailyMenusResponse>> ToGetDailyMenusResult(
        Result<IReadOnlyList<GetDailyMenusResponse>> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        throw new InvalidOperationException(
            $"Unexpected error type '{result.Error.Type}' for GetDailyMenus.");
    }

    // 200 cu response | 404 fara corp | 400 ValidationProblem cu erori pe campuri
    public static Results<Ok<UpdateDailyMenuResponse>, NotFound, ValidationProblem>
        ToUpdateDailyMenuResult(Result<UpdateDailyMenuResponse> result)
    {
        if (result.IsSuccess)
            return TypedResults.Ok(result.Value);

        var error = result.Error;
        switch (error.Type)
        {
            case ErrorType.NotFound:
                return TypedResults.NotFound();

            case ErrorType.Validation when error.FieldErrors is not null:
                var fieldErrors = new Dictionary<string, string[]>();
                foreach (var (field, messages) in error.FieldErrors)
                    fieldErrors[field] = messages.ToArray();
                return TypedResults.ValidationProblem(fieldErrors);

            default:
                throw new InvalidOperationException(
                    $"Unexpected error type '{error.Type}' for UpdateDailyMenu.");
        }
    }

    // 204 | 404 cu DeleteDailyMenuResponse
    public static Results<NoContent, NotFound<DeleteDailyMenuResponse>> ToDeleteDailyMenuResult(
        Result<bool> result)
    {
        if (result.IsSuccess)
            return TypedResults.NoContent();

        return result.Error.Type switch
        {
            ErrorType.NotFound => TypedResults.NotFound(new DeleteDailyMenuResponse(result.Error.Message)),
            _ => throw new InvalidOperationException(
                $"Unexpected error type '{result.Error.Type}' for DeleteDailyMenu.")
        };
    }
}
