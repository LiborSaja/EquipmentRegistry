using EquipmentRegistry.DataAccess.Options;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;

namespace EquipmentRegistry.E2ETests.Infrastructure;

// Starts the application on a free local port over a temp copy of the base data set, and a headless
// Chromium. Shared by the tests of one class and cleaned up after them.
public sealed class AppFixture : IAsyncLifetime
{
    private static readonly string BaseDataSetPath = Path.Combine(AppContext.BaseDirectory, "TestData", "BaseData");

    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private E2EApiFactory? _factory;

    public string DataDirectory { get; } =
        Path.Combine(Path.GetTempPath(), "EquipmentRegistryE2ETests", Guid.NewGuid().ToString("N"));

    public string BaseUrl { get; private set; } = string.Empty;

    // The data directory the running application really uses; the test checks it is the temp copy.
    public string ServerDataDirectory { get; private set; } = string.Empty;

    public IBrowser Browser
    {
        get
        {
            var browser = _browser ?? throw new InvalidOperationException("The fixture is not initialized.");
            return browser;
        }
    }

    public async Task InitializeAsync()
    {
        // The browser starts first: when it is not installed, Playwright's error says how to install it,
        // and no server has to be stopped.
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = true });

        Directory.CreateDirectory(DataDirectory);
        foreach (var file in Directory.GetFiles(BaseDataSetPath, "*.json"))
        {
            File.Copy(file, Path.Combine(DataDirectory, Path.GetFileName(file)));
        }

        _factory = new E2EApiFactory(DataDirectory);
        _factory.UseKestrel(0);
        _factory.StartServer();

        var addresses = _factory.Services.GetRequiredService<IServer>().Features
            .GetRequiredFeature<IServerAddressesFeature>().Addresses;
        BaseUrl = addresses.First();
        ServerDataDirectory = _factory.Services.GetRequiredService<IOptions<StorageOptions>>().Value.DataDirectory;
    }

    public async Task DisposeAsync()
    {
        if (_browser is not null)
        {
            await _browser.DisposeAsync();
        }

        _playwright?.Dispose();

        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }

        if (Directory.Exists(DataDirectory))
        {
            Directory.Delete(DataDirectory, recursive: true);
        }
    }
}
