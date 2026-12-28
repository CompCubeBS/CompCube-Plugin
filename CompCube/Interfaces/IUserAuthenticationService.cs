namespace CompCube.Interfaces;

public interface IUserAuthenticationService
{
    public Task<AuthenticationData> GetAuthenticationData();

    public void CancelTicket();
}

public class AuthenticationData(byte[] ticket, ulong platformUserId, AuthenticationData.Platform platform, string platformUserName)
{
    public readonly ulong PlatformUserId = platformUserId;
    public readonly byte[] Ticket = ticket;
    public readonly Platform UserPlatform = platform;
    public readonly string PlatformUserName = platformUserName;

    public enum Platform
    {
        Steam,
        Oculus
    }
}