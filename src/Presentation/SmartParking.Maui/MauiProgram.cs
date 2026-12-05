using Microsoft.Extensions.Logging;
using SmartParking.ApiClient;

namespace SmartParking.Maui;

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

        // The native app talks to the API exposed by docker compose on port 5080.
        builder.Services.AddParkingApiClient(new Uri(ApiBaseUrl));

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }

    /// <summary>
    /// Android emulators reach the host machine through 10.0.2.2. Every other platform uses localhost.
    /// On a physical device, replace this with your PC's LAN IP address.
    /// </summary>
    private static string ApiBaseUrl =>
        DeviceInfo.Platform == DevicePlatform.Android ? "http://10.0.2.2:5080/" : "http://localhost:5080/";
}
