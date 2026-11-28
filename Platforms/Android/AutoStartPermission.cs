using Android.Content;
using AndroidSettings = Android.Provider.Settings;

namespace TvClock;

public static class AutoStartPermission
{
    public static bool IsGranted => AndroidSettings.CanDrawOverlays(Platform.AppContext);

    public static bool TryOpenSettings()
    {
        try
        {
            var intent = new Intent(AndroidSettings.ActionManageOverlayPermission,
                Android.Net.Uri.Parse($"package:{Platform.AppContext.PackageName}"));
            intent.AddFlags(ActivityFlags.NewTask);
            Platform.AppContext.StartActivity(intent);
            return true;
        }
        catch (ActivityNotFoundException)
        {
            return false;
        }
    }
}
