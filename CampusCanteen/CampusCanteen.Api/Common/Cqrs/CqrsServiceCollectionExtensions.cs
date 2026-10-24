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

namespace CampusCanteen.Api.Common.Cqrs;

public static class CqrsServiceCollectionExtensions
{
    // Inregistrare explicita, fara scanare automata. Handler-ele sunt Scoped;
    // repository-urile in-memory raman Singleton (inregistrate in Program.cs).
    public static IServiceCollection AddCqrsHandlers(this IServiceCollection services)
    {
        services.AddScoped<
            ICommandHandler<CreateMenuItemCommand, Result<CreateMenuItemResponse>>,
            CreateMenuItemHandler>();

        services.AddScoped<
            IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>>,
            GetMenuItemByIdHandler>();

        services.AddScoped<
            ICommandHandler<UpdateMenuItemCommand, Result<UpdateMenuItemResponse>>,
            UpdateMenuItemHandler>();

        services.AddScoped<
            ICommandHandler<DeleteMenuItemCommand, Result<bool>>,
            DeleteMenuItemHandler>();

        services.AddScoped<
            IQueryHandler<GetMenuItemsQuery, Result<IReadOnlyList<GetMenuItemsResponse>>>,
            GetMenuItemsHandler>();

        services.AddScoped<
            ICommandHandler<CreateDailyMenuCommand, Result<CreateDailyMenuResponse>>,
            CreateDailyMenuHandler>();

        services.AddScoped<
            IQueryHandler<GetDailyMenuByIdQuery, Result<GetDailyMenuByIdResponse>>,
            GetDailyMenuByIdHandler>();

        services.AddScoped<
            IQueryHandler<GetDailyMenusQuery, Result<IReadOnlyList<GetDailyMenusResponse>>>,
            GetDailyMenusHandler>();

        services.AddScoped<
            ICommandHandler<UpdateDailyMenuCommand, Result<UpdateDailyMenuResponse>>,
            UpdateDailyMenuHandler>();

        services.AddScoped<
            ICommandHandler<DeleteDailyMenuCommand, Result<bool>>,
            DeleteDailyMenuHandler>();

        return services;
    }
}
