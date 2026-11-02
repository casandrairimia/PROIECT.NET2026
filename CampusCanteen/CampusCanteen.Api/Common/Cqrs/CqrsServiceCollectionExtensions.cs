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
using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Features.Orders.GetOrders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;
using CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;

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
        
        services.AddScoped<ICommandHandler<PlaceOrderCommand, Result<PlaceOrderResponse>>, PlaceOrderHandler>();
        services.AddScoped<IQueryHandler<GetOrderQuery, Result<GetOrderResponse>>, GetOrderHandler>();
        services.AddScoped<IQueryHandler<GetOrdersQuery, Result<GetOrdersResponse>>, GetOrdersHandler>();
        services.AddScoped<ICommandHandler<CancelOrderCommand, Result<CancelOrderResponse>>, CancelOrderHandler>();

        services.AddScoped<ICommandHandler<SetPickupWindowCapacityCommand, Result<SetPickupWindowCapacityResponse>>, SetPickupWindowCapacityHandler>();
        services.AddScoped<IQueryHandler<GetAvailablePickupWindowsQuery, Result<GetAvailablePickupWindowsListResponse>>, GetAvailablePickupWindowsHandler>();
        
        return services;
    }
}
