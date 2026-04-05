using Microsoft.Extensions.DependencyInjection;
using OttPlayer.Application.Interfaces;
using OttPlayer.Application.Services;

namespace OttPlayer.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPlaylistService, PlaylistService>();
        services.AddScoped<IChannelService, ChannelService>();
        services.AddScoped<IFavoriteService, FavoriteService>();
        services.AddScoped<ILogService, LogService>();
        services.AddScoped<IAdminService, AdminService>();

        return services;
    }
}
