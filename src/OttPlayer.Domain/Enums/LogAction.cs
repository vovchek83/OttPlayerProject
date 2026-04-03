namespace OttPlayer.Domain.Enums;

public enum LogAction
{
    Register = 0,
    Login = 1,
    Logout = 2,
    RefreshToken = 3,
    PlaylistUpload = 4,
    PlaylistDelete = 5,
    PlaylistFetch = 6,
    ChannelFetch = 7,
    StreamUrlFetch = 8,
    AdminUserList = 9,
    AdminUserDelete = 10,
    AdminPlaylistDelete = 11,
    AdminLogsView = 12,
    PasswordChange = 13,
    ApiCall = 99
}
