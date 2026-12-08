using System.Windows.Markup;
using RefactorTrainer.Core.Localization;

namespace RefactorTrainer.App.Localization;

/// <summary>XAML 에서 화면 문자열을 쓴다: Text="{l:T settings.language}". 언어를 바꾸면 앱을 다시 시작한다.</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class TExtension : MarkupExtension
{
    public TExtension() { }

    public TExtension(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.T(Key);
}
