using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace TheGeoMapGame;

public partial class MainWindow : Window
{
    private const string PageName = "website.html";
    private const string HostName = "app.thegeomapgame";

    public MainWindow()
    {
        InitializeComponent();
        Loaded += async (_, _) => await StartAsync();
    }

    private async Task StartAsync()
    {
        // website.html vem dentro do .exe (recurso embutido) e é extraído para uma pasta local
        string dataDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TheGeoMapGame");
        string siteDir = Path.Combine(dataDir, "site");

        try
        {
            Directory.CreateDirectory(siteDir);
            using var stream = typeof(MainWindow).Assembly.GetManifestResourceStream(PageName)
                ?? throw new FileNotFoundException($"Embedded resource \"{PageName}\" not found.");
            using var file = File.Create(Path.Combine(siteDir, PageName));
            stream.CopyTo(file);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not prepare \"{PageName}\".\n\n" + ex.Message,
                "The Geo Map Game", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
            return;
        }

        try
        {
            // dataDir = pasta de dados do WebView2 (guarda a coleção de bandeiras e as definições de som)
            Web.DefaultBackgroundColor = System.Drawing.Color.FromArgb(0x2A, 0x6F, 0xDB);
            var env = await CoreWebView2Environment.CreateAsync(null, dataDir);
            await Web.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "The WebView2 Runtime is required to run this game.\n" +
                "Install it from https://developer.microsoft.com/microsoft-edge/webview2/\n\n" + ex.Message,
                "The Geo Map Game", MessageBoxButton.OK, MessageBoxImage.Error);
            Close();
            return;
        }

        var core = Web.CoreWebView2;

        // O programa só mostra a página: sem menus, devtools, zoom ou atalhos do browser
        core.Settings.AreDefaultContextMenusEnabled = false;
        core.Settings.AreDevToolsEnabled = false;
        core.Settings.AreBrowserAcceleratorKeysEnabled = false;
        core.Settings.IsStatusBarEnabled = false;
        core.Settings.IsZoomControlEnabled = false;
        core.Settings.IsSwipeNavigationEnabled = false;
        core.Settings.IsGeneralAutofillEnabled = false;
        core.Settings.IsPasswordAutosaveEnabled = false;

        // website.html é servido por um endereço virtual (https), o que permite guardar dados da página
        core.SetVirtualHostNameToFolderMapping(HostName, siteDir, CoreWebView2HostResourceAccessKind.Allow);

        // Links externos (Discord, Website) abrem no browser do sistema
        core.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            OpenExternal(e.Uri);
        };
        core.NavigationStarting += (_, e) =>
        {
            if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) &&
                !string.Equals(uri.Host, HostName, StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
                OpenExternal(e.Uri);
            }
        };

        core.Navigate($"https://{HostName}/{PageName}");
    }

    private static void OpenExternal(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)) return;
        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) return;
        try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); }
        catch { /* sem browser disponível */ }
    }
}
