using System.Text;
using CompCube.Interfaces;
using SiraUtil.Logging;
using Zenject;

namespace CompCube.Auth;

public class OculusAuthenticationService : IUserAuthenticationService
{
    [Inject] private readonly IPlatformUserModel _platformUserModel = null!;
    [Inject] private readonly SiraLog _siraLog = null!;
    
    public async Task<AuthenticationData> GetAuthenticationData()
    {
        var userInfo = await _platformUserModel.GetUserInfo(CancellationToken.None);
        
        var tokenProvider = new PlatformAuthenticationTokenProvider(_platformUserModel, userInfo);

        var sessionToken = (await tokenProvider.GetXPlatformAccessToken(CancellationToken.None)).token;
        
        _siraLog.Info(sessionToken);

        var ticket = Encoding.UTF8.GetBytes(sessionToken);

        return new AuthenticationData(ticket, ulong.Parse(userInfo.platformUserId), AuthenticationData.Platform.Oculus, userInfo.userName);
    }

    public void CancelTicket()
    {
    }
}