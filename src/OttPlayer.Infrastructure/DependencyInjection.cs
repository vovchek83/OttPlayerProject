using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OttPlayer.Application.Interfaces;
using OttPlayer.Domain.Interfaces;
using OttPlayer.Infrastructure.MongoDB;
using OttPlayer.Infrastructure.Repositories;
using OttPlayer.Domain.Entities;
using OttPlayer.Infrastructure.Services;

namespace OttPlayer.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // MongoDB
        services.Configure<MongoDbSettings>(configuration.GetSection("MongoDB"));
        services.AddSingleton<MongoDbContext>();

        // Repositories
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPlaylistRepository, PlaylistRepository>();
        services.AddScoped<IChannelRepository, ChannelRepository>();
        services.AddScoped<IFavoriteRepository, FavoriteRepository>();
        services.AddScoped<ILogRepository, LogRepository>();
        services.AddScoped<IChannelLogoRepository, ChannelLogoRepository>();

        // JWT
        services.Configure<JwtSettings>(configuration.GetSection("JWT"));
        services.AddScoped<IJwtService, JwtService>();

        // Password
        services.AddScoped<IPasswordService, PasswordService>();

        // M3U Parser
        services.AddScoped<IM3uParserService, M3uParserService>();

        return services;
    }
}
