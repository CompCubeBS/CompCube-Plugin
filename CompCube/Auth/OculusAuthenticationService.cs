using System.Text;
using CompCube.Interfaces;
using Zenject;

namespace CompCube.Auth;

public class OculusAuthenticationService : IUserAuthenticationService
{
    [Inject] private readonly IPlatformUserModel _platformUserModel = null!;
    
    public async Task<AuthenticationData> GetAuthenticationData()
    {
        var userInfo = await _platformUserModel.GetUserInfo(CancellationToken.None);
        
        var tokenProvider = new PlatformAuthenticationTokenProvider(_platformUserModel, userInfo);

        var ticket = Encoding.UTF8.GetBytes((await tokenProvider.GetAuthenticationToken()).sessionToken);

        return new AuthenticationData(ticket, ulong.Parse(userInfo.platformUserId), AuthenticationData.Platform.Oculus);
    }

    public void CancelTicket()
    {
    }
}