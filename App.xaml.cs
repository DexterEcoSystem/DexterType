using System.Windows;
using DexterType.Services;
using DexterType.UI;

namespace DexterType;

public partial class App : Application
{
    public static ProgressStore Store { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        Store = ProgressStore.Load();
        Theme.Apply(Store.Data.Settings);
        base.OnStartup(e);
    }
}
