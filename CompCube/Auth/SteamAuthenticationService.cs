using CompCube.Interfaces;
using SiraUtil.Logging;
using Steamworks;
using Zenject;

namespace CompCube.Auth;

public class SteamAuthenticationService : IUserAuthenticationService
{
    [Inject] private readonly SiraLog _logger = null!;
    
    private HAuthTicket? _ticket = null;
    
    public Task<AuthenticationData> GetAuthenticationData()
    {
        var id = SteamUser.GetSteamID();
        
        var buffer = new byte[1024];
        
        var identity = new SteamNetworkingIdentity();

        SteamUser.GetAuthSessionTicket(buffer, buffer.Length, out var size, ref identity);
        
        Array.Resize(ref buffer, (int) size);

        return Task.FromResult(new AuthenticationData(buffer, id.m_SteamID, AuthenticationData.Platform.Steam));
    }

    public void CancelTicket()
    {
        if (_ticket == null)
            return;
            
        SteamUser.CancelAuthTicket(_ticket.Value);
    }
}