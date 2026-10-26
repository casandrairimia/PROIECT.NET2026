using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;

namespace CampusCanteen.Api.Common.Cqrs;

public static class CqrsServiceCollectionExtensions
{
    public static IServiceCollection AddCqrsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateMenuItemCommand, Result<CreateMenuItemResponse>>, CreateMenuItemHandler>();
        services.AddScoped<IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>>, GetMenuItemByIdHandler>();
        services.AddScoped<IQueryHandler<GetMenuItemsQuery, Result<GetMenuItemsListResponse>>, GetMenuItemsHandler>();
        services.AddScoped<ICommandHandler<UpdateMenuItemCommand, Result<UpdateMenuItemResponse>>, UpdateMenuItemHandler>();
        services.AddScoped<ICommandHandler<DeleteMenuItemCommand, Result<bool>>, DeleteMenuItemHandler>();

        services.AddScoped<ICommandHandler<CreateDailyMenuCommand, Result<CreateDailyMenuResponse>>, CreateDailyMenuHandler>();
        services.AddScoped<IQueryHandler<GetDailyMenuByIdQuery, Result<GetDailyMenuByIdResponse>>, GetDailyMenuByIdHandler>();
        services.AddScoped<IQueryHandler<GetDailyMenusQuery, Result<GetDailyMenusListResponse>>, GetDailyMenusHandler>();
        services.AddScoped<ICommandHandler<UpdateDailyMenuCommand, Result<UpdateDailyMenuResponse>>, UpdateDailyMenuHandler>();
        services.AddScoped<ICommandHandler<DeleteDailyMenuCommand, Result<bool>>, DeleteDailyMenuHandler>();

        return services;
    }
}
