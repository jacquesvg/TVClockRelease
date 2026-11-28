using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace TvClock;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true, ScreenOrientation = ScreenOrientation.Landscape, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
[IntentFilter(new[] { Intent.ActionMain }, Categories = new[] { Intent.CategoryLauncher, Intent.CategoryLeanbackLauncher })]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        Window?.AddFlags(Android.Views.WindowManagerFlags.KeepScreenOn);
    }

    public override bool DispatchKeyEvent(Android.Views.KeyEvent? e)
    {
        if (e?.KeyCode == Android.Views.Keycode.Back && TvClock.Services.BackNavigation.TryHandle(e.Action == Android.Views.KeyEventActions.Up))
        {
            return true;
        }
        return base.DispatchKeyEvent(e);
    }
}
