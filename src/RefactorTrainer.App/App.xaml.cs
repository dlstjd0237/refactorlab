using System.Windows;
using System.Windows.Threading;
using RefactorTrainer.Core.Localization;
using RefactorTrainer.Core.Services;

namespace RefactorTrainer.App;

public partial class App : Application
{
    private bool _smokeTest;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 자체 점검 모드: 창을 구성·렌더한 뒤 즉시 종료. UI 없이 시작 무결성 확인용.
        //   dotnet run --project src/RefactorTrainer.App -- --smoke
        _smokeTest = e.Args.Contains("--smoke");

        DispatcherUnhandledException += OnUnhandledException;

        var settings = AppSettings.Load();
        // 창을 만들기 전에(XAML 문자열이 이 언어로 채워짐). --lang ko 처럼 주면 설정을 바꾸지 않고 그 언어로 띄운다(점검용).
        int langArg = Array.IndexOf(e.Args, "--lang");
        Loc.SetLanguage(langArg >= 0 && langArg + 1 < e.Args.Length ? e.Args[langArg + 1] : settings.Language);
        var window = new MainWindow(settings);
        window.Show();

        if (_smokeTest)
        {
            // 한 프레임 렌더된 뒤(=모든 바인딩/리소스 해석 완료) 정상 종료.
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                Console.WriteLine("smoke-test: window constructed and rendered OK");
                Shutdown(0);
            }));
        }
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        if (_smokeTest)
        {
            Console.Error.WriteLine("smoke-test FAILED: " + e.Exception);
            e.Handled = true;
            Shutdown(1);
            return;
        }

        MessageBox.Show(
            Loc.T("app.unhandledError", e.Exception.Message),
            "RefactorTrainer",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
