using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;
using MongoDB.Driver;
using OttPlayer.Domain.Entities;

namespace OttPlayer.Infrastructure.MongoDB;

public class MongoDbContext
{
    private readonly IMongoDatabase _database;

    static MongoDbContext()
    {
        // Register conventions
        var conventionPack = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new IgnoreExtraElementsConvention(true),
            new EnumRepresentationConvention(BsonType.String)
        };
        ConventionRegistry.Register("OttPlayerConventions", conventionPack, _ => true);

        // Serialize GUIDs as strings
        BsonSerializer.RegisterSerializer(new GuidSerializer(BsonType.String));
    }

    public MongoDbContext(IOptions<MongoDbSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        _database = client.GetDatabase(settings.Value.DatabaseName);
        EnsureIndexesAsync().GetAwaiter().GetResult();
    }

    public IMongoCollection<User> Users => _database.GetCollection<User>("users");
    public IMongoCollection<Playlist> Playlists => _database.GetCollection<Playlist>("playlists");
    public IMongoCollection<Channel> Channels => _database.GetCollection<Channel>("channels");
    public IMongoCollection<LogEntry> Logs => _database.GetCollection<LogEntry>("logs");
    public IMongoCollection<ChannelLogoEntry> ChannelLogos => _database.GetCollection<ChannelLogoEntry>("channel_logos");
    public IMongoCollection<Favorite> Favorites => _database.GetCollection<Favorite>("favorites");

    private async Task EnsureIndexesAsync()
    {
        // Users: unique email index
        var userEmailIndex = Builders<User>.IndexKeys.Ascending(u => u.Email);
        await Users.Indexes.CreateOneAsync(
            new CreateIndexModel<User>(userEmailIndex, new CreateIndexOptions { Unique = true, Name = "idx_users_email" }));

        // Playlists: index on userId
        var playlistUserIndex = Builders<Playlist>.IndexKeys.Ascending(p => p.UserId);
        await Playlists.Indexes.CreateOneAsync(
            new CreateIndexModel<Playlist>(playlistUserIndex, new CreateIndexOptions { Name = "idx_playlists_userId" }));

        // Channels: compound index on playlistId + order
        var channelPlaylistIndex = Builders<Channel>.IndexKeys
            .Ascending(c => c.PlaylistId)
            .Ascending(c => c.Order);
        await Channels.Indexes.CreateOneAsync(
            new CreateIndexModel<Channel>(channelPlaylistIndex, new CreateIndexOptions { Name = "idx_channels_playlistId_order" }));

        // Channels: text search index on name
        var channelTextIndex = Builders<Channel>.IndexKeys.Text(c => c.Name);
        await Channels.Indexes.CreateOneAsync(
            new CreateIndexModel<Channel>(channelTextIndex, new CreateIndexOptions { Name = "idx_channels_text_name" }));

        // Channels: index on userId
        var channelUserIndex = Builders<Channel>.IndexKeys.Ascending(c => c.UserId);
        await Channels.Indexes.CreateOneAsync(
            new CreateIndexModel<Channel>(channelUserIndex, new CreateIndexOptions { Name = "idx_channels_userId" }));

        // Logs: index on timestamp (descending) and userId
        var logTimestampIndex = Builders<LogEntry>.IndexKeys.Descending(l => l.Timestamp);
        await Logs.Indexes.CreateOneAsync(
            new CreateIndexModel<LogEntry>(logTimestampIndex, new CreateIndexOptions { Name = "idx_logs_timestamp" }));

        var logUserIndex = Builders<LogEntry>.IndexKeys.Ascending(l => l.UserId);
        await Logs.Indexes.CreateOneAsync(
            new CreateIndexModel<LogEntry>(logUserIndex, new CreateIndexOptions { Name = "idx_logs_userId" }));

        // ChannelLogos: unique index on normalizedName
        var logoNameIndex = Builders<ChannelLogoEntry>.IndexKeys.Ascending(e => e.NormalizedName);
        await ChannelLogos.Indexes.CreateOneAsync(
            new CreateIndexModel<ChannelLogoEntry>(logoNameIndex, new CreateIndexOptions { Unique = true, Name = "idx_logos_normalizedName" }));

        // ChannelLogos: index on tvgId for fast lookup
        var logoTvgIdIndex = Builders<ChannelLogoEntry>.IndexKeys.Ascending(e => e.TvgId);
        await ChannelLogos.Indexes.CreateOneAsync(
            new CreateIndexModel<ChannelLogoEntry>(logoTvgIdIndex, new CreateIndexOptions { Sparse = true, Name = "idx_logos_tvgId" }));

        // TTL index: auto-delete logs older than 90 days
        var logTtlIndex = Builders<LogEntry>.IndexKeys.Ascending(l => l.Timestamp);
        await Logs.Indexes.CreateOneAsync(
            new CreateIndexModel<LogEntry>(logTtlIndex,
                new CreateIndexOptions { ExpireAfter = TimeSpan.FromDays(90), Name = "idx_logs_ttl" }));

        // Favorites: unique compound index (one favorite per user+channel)
        var favUniqueIndex = Builders<Favorite>.IndexKeys
            .Ascending(f => f.UserId)
            .Ascending(f => f.ChannelId);
        await Favorites.Indexes.CreateOneAsync(
            new CreateIndexModel<Favorite>(favUniqueIndex, new CreateIndexOptions { Unique = true, Name = "idx_favorites_userId_channelId" }));

        // Favorites: index for querying by user + playlist
        var favPlaylistIndex = Builders<Favorite>.IndexKeys
            .Ascending(f => f.UserId)
            .Ascending(f => f.PlaylistId);
        await Favorites.Indexes.CreateOneAsync(
            new CreateIndexModel<Favorite>(favPlaylistIndex, new CreateIndexOptions { Name = "idx_favorites_userId_playlistId" }));
    }
}
