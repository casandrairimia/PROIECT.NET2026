using CampusCanteen.Api.Domain;
using CampusCanteen.Api.Domain.Common;
using CampusCanteen.Api.Features.MenuItems.CreateMenuItem;
using CampusCanteen.Api.Features.MenuItems.GetMenuItemById;
using CampusCanteen.Api.Features.MenuItems.GetMenuItems;
using CampusCanteen.Api.Features.MenuItems.UpdateMenuItem;
using CampusCanteen.Api.Features.MenuItems.DeleteMenuItem;
using CampusCanteen.Api.Features.DailyMenus.CreateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.DuplicateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuById;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenus;
using CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.DeleteDailyMenu;
using CampusCanteen.Api.Features.Orders.CancelOrder;
using CampusCanteen.Api.Features.Orders.GetOrders;
using CampusCanteen.Api.Features.Orders.PlaceOrder;
using CampusCanteen.Api.Features.Orders.PrepareOrderReorder;
using CampusCanteen.Api.Features.PickupWindows.GetAvailablePickupWindows;
using CampusCanteen.Api.Features.PickupWindows.SetPickupWindowCapacity;
using CampusCanteen.Api.Features.Reports.GetOrderReport;

using CampusCanteen.Api.Features.Reports.GetDailyReport;
using CampusCanteen.Api.Features.Forecasting.GetDemandForecast;
using CampusCanteen.Api.Features.Forecasting.Evaluation;
using CampusCanteen.Api.Features.Forecasting.Ssa;

using CampusCanteen.Api.Common.KitchenOrders;
using CampusCanteen.Api.Domain.Orders;
using CampusCanteen.Api.Features.Auth.Register;
using CampusCanteen.Api.Features.Auth.ForgotPassword;
using CampusCanteen.Api.Features.Auth.Login;
using CampusCanteen.Api.Features.Auth.ResendOtp;
using CampusCanteen.Api.Features.Auth.ResetPassword;
using CampusCanteen.Api.Features.Auth.VerifyEmail;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenOrders;
using CampusCanteen.Api.Features.KitchenOrders.GetKitchenPortionsSummary;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderPickedUp;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderReady;
using CampusCanteen.Api.Features.KitchenOrders.MarkOrderNoShow;

using CampusCanteen.Api.Features.DailyMenus.PublishDailyMenu;
using CampusCanteen.Api.Features.DailyMenus.GetDailyMenuItems;
using Microsoft.AspNetCore.Identity;

using CampusCanteen.Api.Features.StudentProfiles;
using CampusCanteen.Api.Features.StudentProfiles.CreateStudentProfile;
using CampusCanteen.Api.Features.StudentProfiles.GetStudentProfile;
using CampusCanteen.Api.Features.StudentProfiles.UpdateStudentProfile;

using CampusCanteen.Api.Features.Notifications.GetNotifications;
using CampusCanteen.Api.Features.Notifications.MarkNotificationRead;

using CampusCanteen.Api.Features.Reviews.CreateReview;
using CampusCanteen.Api.Features.Reviews.GetMenuItemReviews;
using CampusCanteen.Api.Features.Reviews.GetMyReviews;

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
        services.AddScoped<ICommandHandler<DuplicateDailyMenuCommand, Result<GetDailyMenuByIdResponse>>, DuplicateDailyMenuHandler>();
        services.AddScoped<IQueryHandler<GetDailyMenuByIdQuery, Result<GetDailyMenuByIdResponse>>, GetDailyMenuByIdHandler>();
        services.AddScoped<IQueryHandler<GetDailyMenuItemsQuery, Result<GetDailyMenuItemsResponse>>, GetDailyMenuItemsHandler>();
        services.AddScoped<IQueryHandler<GetDailyMenusQuery, Result<GetDailyMenusListResponse>>, GetDailyMenusHandler>();
        services.AddScoped<ICommandHandler<UpdateDailyMenuCommand, Result<UpdateDailyMenuResponse>>, UpdateDailyMenuHandler>();
        services.AddScoped<ICommandHandler<DeleteDailyMenuCommand, Result<bool>>, DeleteDailyMenuHandler>();
        
        services.AddScoped<ICommandHandler<PublishDailyMenuCommand, Result<PublishDailyMenuResponse>>, PublishDailyMenuHandler>();
        
        services.AddScoped<ICommandHandler<PlaceOrderCommand, Result<PlaceOrderResponse>>, PlaceOrderHandler>();
        services.AddScoped<IQueryHandler<PrepareOrderReorderQuery, Result<PrepareOrderReorderResponse>>, PrepareOrderReorderHandler>();
        services.AddScoped<IQueryHandler<GetOrderQuery, Result<GetOrderResponse>>, GetOrderHandler>();
        services.AddScoped<IQueryHandler<GetOrdersQuery, Result<GetOrdersResponse>>, GetOrdersHandler>();
        services.AddScoped<ICommandHandler<CancelOrderCommand, Result<CancelOrderResponse>>, CancelOrderHandler>();

        services.AddScoped<ICommandHandler<SetPickupWindowCapacityCommand, Result<SetPickupWindowCapacityResponse>>, SetPickupWindowCapacityHandler>();
        services.AddScoped<IQueryHandler<GetAvailablePickupWindowsQuery, Result<GetAvailablePickupWindowsListResponse>>, GetAvailablePickupWindowsHandler>();

        services.AddScoped<IQueryHandler<GetOrderReportQuery, Result<OrderReportData>>, GetOrderReportHandler>();
        services.AddScoped<IQueryHandler<GetDailyReportQuery, Result<GetDailyReportResponse>>, GetDailyReportHandler>();
        services.AddSingleton<IPasswordHasher<string>, PasswordHasher<string>>();
        services.AddScoped<ICommandHandler<RegisterCommand, Result<RegisterResponse>>, RegisterHandler>();
        services.AddScoped<ICommandHandler<LoginCommand, Result<LoginResponse>>, LoginHandler>();
        services.AddScoped<ICommandHandler<VerifyEmailCommand, Result<bool>>, VerifyEmailHandler>();
        services.AddScoped<ICommandHandler<ResendOtpCommand, Result<ResendOtpResponse>>, ResendOtpHandler>();
        services.AddScoped<ICommandHandler<ForgotPasswordCommand, Result<ForgotPasswordResponse>>, ForgotPasswordHandler>();
        services.AddScoped<ICommandHandler<ResetPasswordCommand, Result<bool>>, ResetPasswordHandler>();
        
        services.AddScoped<IQueryHandler<GetDemandForecastQuery, Result<GetDemandForecastResponse>>, GetDemandForecastHandler>();
        services.AddScoped<IQueryHandler<EvaluateBaselinesQuery, Result<EvaluateBaselinesResponse>>, EvaluateBaselinesHandler>();

        // SSA forecasting engine.
        // Each Forecast() call creates its own ML.NET model.

        services.AddScoped<SsaDemandForecaster>();

        // Runs three-model walk-forward comparisons.

        services.AddScoped<ForecastComparisonBacktester>();

        // Handles the comparison API query.

        services.AddScoped<
            IQueryHandler<
                CompareForecastModelsQuery,
                Result<CompareForecastModelsResponse>>,
            CompareForecastModelsHandler>();
        
        // The orders task supplies the read repository before CQRS registration.
        if (services.Any(service => service.ServiceType == typeof(IOrderReadRepository)))
        {
            services.AddScoped<KitchenOrderMenuLookup>();
            services.AddScoped<IQueryHandler<GetKitchenOrdersQuery, Result<GetKitchenOrdersResponse>>, GetKitchenOrdersHandler>();
            services.AddScoped<IQueryHandler<GetKitchenPortionsSummaryQuery, Result<GetKitchenPortionsSummaryResponse>>, GetKitchenPortionsSummaryHandler>();
        }

        if (services.Any(service => service.ServiceType == typeof(IOrderRepository)))
        {
            services.AddScoped<ICommandHandler<MarkOrderPickedUpCommand, Result<bool>>, MarkOrderPickedUpHandler>();
            services.AddScoped<ICommandHandler<MarkOrderReadyCommand, Result<bool>>, MarkOrderReadyHandler>();
            services.AddScoped<ICommandHandler<MarkOrderNoShowCommand, Result<bool>>, MarkOrderNoShowHandler>();
        }

        
        services.AddScoped<ICommandHandler<CreateStudentProfileCommand, Result<StudentProfileResponse>>, CreateStudentProfileHandler>();
        services.AddScoped<IQueryHandler<GetStudentProfileQuery, Result<StudentProfileResponse>>, GetStudentProfileHandler>();
        services.AddScoped<ICommandHandler<UpdateStudentProfileCommand, Result<StudentProfileResponse>>, UpdateStudentProfileHandler>();

        services.AddScoped<IQueryHandler<GetNotificationsQuery, Result<GetNotificationsResponse>>, GetNotificationsHandler>();
        services.AddScoped<ICommandHandler<MarkNotificationReadCommand, Result<bool>>, MarkNotificationReadHandler>();

        services.AddScoped<ICommandHandler<CreateReviewCommand, Result<CreateReviewResponse>>, CreateReviewHandler>();
        services.AddScoped<IQueryHandler<GetMenuItemReviewsQuery, Result<GetMenuItemReviewsResponse>>, GetMenuItemReviewsHandler>();
        services.AddScoped<IQueryHandler<GetMyReviewsQuery, Result<GetMyReviewsResponse>>, GetMyReviewsHandler>();
        return services;
    }
}
