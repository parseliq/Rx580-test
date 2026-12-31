using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace RX580GtaLauncher;

internal static class Program
{
    private static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Parseliq",
        "Rx580GameCenter",
        "logs");

    [STAThread]
    private static void Main()
    {
        RegisterExceptionHandlers();

        try
        {
            // Keep UI formatting consistent regardless of the Windows display language.
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("tr-TR");

            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            LogException("Fatal startup error", ex);
            ShowFatalError(ex);
        }
    }

    private static void RegisterExceptionHandlers()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
        {
            LogException("Windows Forms UI thread error", e.Exception);
            MessageBox.Show(
                "Uygulamada beklenmeyen bir hata oluştu. Hata kaydı bilgisayarınıza kaydedildi.\n\n" +
                e.Exception.Message,
                "Parseliq RX580 Game Center",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                LogException("Unhandled application error", ex);
            else
                LogMessage("Unhandled application error: " + e.ExceptionObject);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            LogException("Unobserved background task error", e.Exception);
            e.SetObserved();
        };
    }

    private static void ShowFatalError(Exception ex)
    {
        try
        {
            MessageBox.Show(
                "RX580 Game Center başlatılamadı. Hata ayrıntıları günlük dosyasına kaydedildi.\n\n" +
                ex.Message,
                "Parseliq RX580 Game Center",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        catch
        {
            // There is no safe recovery path if the error dialog itself cannot be shown.
        }
    }

    private static void LogException(string context, Exception ex)
    {
        LogMessage(context + Environment.NewLine + ex);
    }

    private static void LogMessage(string message)
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            var logPath = Path.Combine(LogDirectory, $"error-{DateTime.Now:yyyy-MM-dd}.log");
            var entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}{Environment.NewLine}";
            File.AppendAllText(logPath, entry, Encoding.UTF8);
        }
        catch
        {
            // Logging must never cause a second application failure.
            Debug.WriteLine(message);
        }
    }
}
