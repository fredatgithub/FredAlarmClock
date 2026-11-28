using Microsoft.Maui.Controls.Xaml;

namespace AlarmClock;

[AcceptEmptyServiceProvider]
[ContentProperty(nameof(Key))]
public sealed class LocalizedTextExtension : IMarkupExtension<BindingBase>
{
  public string Key { get; set; } = string.Empty;

  public BindingBase ProvideValue(IServiceProvider serviceProvider) =>
    new Binding($"[{Key}]")
    {
      Source = LocalizationManager.Instance,
      Mode = BindingMode.OneWay
    };

  object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) =>
    ProvideValue(serviceProvider);
}
