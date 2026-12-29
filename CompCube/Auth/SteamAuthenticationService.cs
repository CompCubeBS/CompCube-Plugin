using CompCube.Interfaces;
using SiraUtil.Logging;
using Steamworks;
using Zenject;

namespace CompCube.Auth;

public class SteamAuthenticationService : IUserAuthenticationService
{
    [Inject] private readonly IPlatformUserModel _platformUserModel = null!;
    
    private HAuthTicket? _ticket = null;
    
    public async Task<AuthenticationData> GetAuthenticationData()
    {
        var id = SteamUser.GetSteamID();
        
        var buffer = new byte[1024];
        
        var identity = new SteamNetworkingIdentity();

        _ticket = SteamUser.GetAuthSessionTicket(buffer, buffer.Length, out var size, ref identity);
        
        Array.Resize(ref buffer, (int) size);

        var userName = (await _platformUserModel.GetUserInfo(CancellationToken.None)).userName;

        return new AuthenticationData(buffer, id.m_SteamID, AuthenticationData.Platform.Steam, userName);
    }

    public void CancelTicket()
    {
        if (_ticket == null)
            return;
            
        SteamUser.CancelAuthTicket(_ticket.Value);
    }
}