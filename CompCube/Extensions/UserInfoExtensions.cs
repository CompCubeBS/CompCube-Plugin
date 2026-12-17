using CompCube_Models.Models.ClientData;

namespace CompCube.Extensions;

public static class UserStatisticsExtensions
{
    public static string GetFormattedUserName(this UserProfile userInfo)
    {
        var flair = userInfo.Flairs.Length > 0 ? userInfo.Flairs[0] : null;
            
        var formatted = $"{GetPlayerCountryFlagEmoji(userInfo.Country)} {userInfo.UserName}".FormatWithHtmlColor(flair?.ColorCode ?? "#FFFFFF");
        return formatted;
    }

    private static string GetPlayerCountryFlagEmoji(string isoCode) => string.Concat(isoCode.ToUpperInvariant().Select(x => char.ConvertFromUtf32(x + 0x1F1A5)));

    public static string GetFormattedRoles(this UserProfileFull profile) => string.Join(", ".FormatWithHtmlColor("#6F6F6F"), profile.Flairs.Select(i => $"{i.Name}".FormatWithHtmlColor(i.ColorCode)));
    
    public static string GetFormattedRoles(this UserProfile profile) => string.Join(", ".FormatWithHtmlColor("#6F6F6F"), profile.Flairs.Select(i => $"{i.Name}".FormatWithHtmlColor(i.ColorCode)));

}