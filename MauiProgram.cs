using Microsoft.Extensions.Logging;
using TvClock.Services;

namespace TvClock;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
			});

		builder.Services.AddMauiBlazorWebView();

		builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(30) });
		builder.Services.AddSingleton<SettingsService>();
		builder.Services.AddSingleton<TokenStore>();
		builder.Services.AddSingleton<GoogleAuthService>();
		builder.Services.AddSingleton<GoogleCalendarClient>();
		builder.Services.AddSingleton<EventCache>();
		builder.Services.AddSingleton<SyncService>();
		builder.Services.AddSingleton<SetupServer>();

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		var app = builder.Build();
		app.Services.GetRequiredService<SyncService>().Start();
		app.Services.GetRequiredService<SetupServer>().Start();
		return app;
	}
}
