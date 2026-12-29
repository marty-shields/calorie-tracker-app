using BarcodeScanning;
using CalorieTracker.App.Diagnostics;
using CalorieTracker.App.Info;
using CalorieTracker.App.Keyboard;
using CalorieTracker.App.Logging;
using CalorieTracker.App.Navigation;
using CalorieTracker.App.Scanning;
using CalorieTracker.Core;
using CalorieTracker.Core.Logging;
using CalorieTracker.Core.Services;
using CalorieTracker.UI;
using CalorieTracker.UI.Scanning;
using CalorieTracker.UI.Screens;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Maui.LifecycleEvents;
using Shields.UI.Lifecycle;
using Shields.UI.Navigation;

namespace CalorieTracker.App;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>().UseBarcodeScanning();

        builder.Services.AddMauiBlazorWebView();
        builder.Services.AddCore(Path.Combine(FileSystem.AppDataDirectory, "calorietracker.db3"));
        builder.Services.AddUi();
        builder.Services.AddSingleton<IAppEnvironment, MauiAppEnvironment>();
        builder.Services.AddSingleton<IBarcodeScanner, CameraBarcodeScanner>();
        // A singleton so the recipe being built survives the trip to the ingredient picker and back.
        builder.Services.AddSingleton<RecipeEditorDraft>();

#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
        builder.Services.AddE2EScanSeam();
        builder.Services.AddE2EClockSeam();
#endif

        AddLogging(builder);
        AddDiagnostics(builder);
        AddBackButton(builder);
        AddAppLifecycle(builder);
        AddKeyboardRestore(builder);

        return builder.Build();
    }

    /// <summary>
    /// Passes the Android back button to the registered page handlers through <see cref="AndroidBackButton"/> and <see cref="BackButtonBridge"/>.
    /// Only <see cref="MainActivity"/> counts; MAUI's own activities, such as the file picker's, are ignored.
    /// The kit registers the bridge; the handlers resolve it from the app's services, and <c>HostBridges</c> in <c>Routes</c> connects it to the BlazorWebView's scoped back button.
    /// </summary>
    private static void AddBackButton(MauiAppBuilder builder)
    {
        builder.Services.AddSingleton<AndroidBackButton>();
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android => android
            .OnCreate((activity, _) =>
            {
                if (activity is MainActivity main)
                {
                    BackButton().Attach(main);
                }
            })
            .OnDestroy(activity => BackButton().Detach(activity))));

        static AndroidBackButton BackButton() => IPlatformApplication.Current!.Services.GetRequiredService<AndroidBackButton>();
    }

    /// <summary>
    /// Runs the pages' app start handlers through <see cref="AppLifecycleBridge"/> each time <see cref="MainActivity"/> starts,
    /// and removes them when it is destroyed or replaced. MAUI's own activities are ignored.
    /// The kit registers the bridge; the handlers resolve it from the app's services, and <c>HostBridges</c> in <c>Routes</c> connects it to the BlazorWebView's scoped app lifecycle.
    /// </summary>
    private static void AddAppLifecycle(MauiAppBuilder builder)
    {
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android => android
            .OnCreate((activity, _) =>
            {
                if (activity is MainActivity)
                {
                    Lifecycle().Attach(activity);
                }
            })
            .OnStart(activity =>
            {
                if (activity is MainActivity)
                {
                    _ = Lifecycle().StartedAsync();
                }
            })
            .OnDestroy(activity => Lifecycle().Detach(activity))));

        static AppLifecycleBridge Lifecycle() => IPlatformApplication.Current!.Services.GetRequiredService<AppLifecycleBridge>();
    }

    /// <summary>
    /// Restores the soft keyboard after the app returns through <see cref="AndroidKeyboardRestore"/>, which follows <see cref="MainActivity"/> from create to destroy.
    /// The handlers resolve it from the app's services.
    /// </summary>
    private static void AddKeyboardRestore(MauiAppBuilder builder)
    {
        builder.Services.AddSingleton<AndroidKeyboardRestore>();
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android => android
            .OnCreate((activity, _) =>
            {
                if (activity is MainActivity)
                {
                    KeyboardRestore().Attach(activity);
                }
            })
            .OnPause(activity =>
            {
                if (activity is MainActivity)
                {
                    KeyboardRestore().Paused(activity);
                }
            })
            .OnResume(activity =>
            {
                if (activity is MainActivity)
                {
                    KeyboardRestore().Resumed(activity);
                }
            })
            .OnDestroy(activity => KeyboardRestore().Detach(activity))));

        static AndroidKeyboardRestore KeyboardRestore() => IPlatformApplication.Current!.Services.GetRequiredService<AndroidKeyboardRestore>();
    }

    /// <summary>
    /// Logs to logcat and to a file in the app's external files folder, or the app data folder if there is none.
    /// Debug builds log from Debug, Release from Information; <c>Microsoft.*</c> from Warning.
    /// </summary>
    private static void AddLogging(MauiAppBuilder builder)
    {
        var folder = Path.Combine(Android.App.Application.Context.GetExternalFilesDir(null)?.AbsolutePath ?? FileSystem.AppDataDirectory, "logs");

        builder.Logging.ClearProviders();
#if DEBUG
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
#else
        builder.Logging.SetMinimumLevel(LogLevel.Information);
#endif
        builder.Logging.AddFilter("Microsoft", LogLevel.Warning);

        builder.Services.AddSingleton(_ => new FileLogWriter(folder, FileLogWriter.DefaultMaxBytes));
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider, AndroidLogProvider>());
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider, FileLogProvider>());
    }

    /// <summary>
    /// Logs the process start, activity lifecycle and trim-memory requests through <see cref="AndroidDiagnostics"/>.
    /// The handlers resolve it from the app's services.
    /// </summary>
    private static void AddDiagnostics(MauiAppBuilder builder)
    {
        builder.Services.AddSingleton<AndroidDiagnostics>();
        builder.ConfigureLifecycleEvents(events => events.AddAndroid(android => android
            .OnApplicationCreate(app => Diagnostics().ProcessStarted(app))
            .OnCreate((_, _) => Diagnostics().ActivityCreated())
            .OnStart(_ => Diagnostics().ActivityStarted())
            .OnStop(_ => Diagnostics().ActivityStopped())
            .OnDestroy(_ => Diagnostics().ActivityDestroyed())
            .OnApplicationTrimMemory((_, level) => Diagnostics().TrimMemory(level))));

        static AndroidDiagnostics Diagnostics() => IPlatformApplication.Current!.Services.GetRequiredService<AndroidDiagnostics>();
    }
}
