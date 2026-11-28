using Android.App;
using Android.Content;
using TvClock.Services;

namespace TvClock;

[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter([Intent.ActionBootCompleted, "android.intent.action.QUICKBOOT_POWERON"])]
public class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || !new SettingsService().Current.LaunchOnBoot)
        {
            return;
        }

        var launch = new Intent(context, typeof(MainActivity));
        launch.AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTop);
        context.StartActivity(launch);
    }
}
