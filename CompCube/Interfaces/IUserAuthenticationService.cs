namespace CompCube.Interfaces;

public interface IUserAuthenticationService
{
    public AuthenticationData GetAuthenticationData();

    public void CancelTicket();
}

public class AuthenticationData(byte[] ticket, ulong platformUserId)
{
    public readonly ulong PlatformUserId = platformUserId;
    public readonly byte[] Ticket = ticket;
}