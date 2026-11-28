using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;

namespace AlarmClock
{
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
            fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
          });

      builder.Services.AddSingleton<AlarmStore>();
      builder.Services.AddSingleton<MainPage>();
#if ANDROID
      builder.Services.AddSingleton<IAlarmScheduler, AndroidAlarmScheduler>();
#elif WINDOWS
      builder.Services.AddSingleton<IAlarmScheduler, WindowsAlarmScheduler>();
#endif

#if DEBUG
      builder.Logging.AddDebug();
#endif

      return builder.Build();
    }
  }
}
