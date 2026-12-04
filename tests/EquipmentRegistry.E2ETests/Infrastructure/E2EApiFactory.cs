using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace EquipmentRegistry.E2ETests.Infrastructure;

// Runs the whole application (API + Blazor client) over the given data directory. The fixture switches
// it to a real Kestrel server, because the browser cannot reach the in-memory test server.
public sealed class E2EApiFactory(string dataDirectory) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The client's files are served from the build output of the Client project, which ASP.NET Core
        // does only in the Development environment (otherwise they must be published).
        builder.UseEnvironment(Environments.Development);
        builder.UseSetting("Storage:DataDirectory", dataDirectory);
    }
}
