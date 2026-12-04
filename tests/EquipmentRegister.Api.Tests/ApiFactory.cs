using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EquipmentRegister.Api.Tests;

// Each factory gets its own copy of the base data set, so a test class that changes data can't
// affect another one.
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public string DataDirectory { get; } = Directory.CreateTempSubdirectory("EquipmentRegister.Tests.").FullName;

    public ApiFactory()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "data")))
        {
            File.Copy(file, Path.Combine(DataDirectory, Path.GetFileName(file)));
        }
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Storage:DataDirectory", DataDirectory);

        // The tests that stop the app at startup log an error, which on Windows also goes to the Event
        // Log. Where the Event Log can't be written, the logger throws and those tests fail.
        builder.UseSetting("Logging:EventLog:LogLevel:Default", "None");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();

        if (Directory.Exists(DataDirectory))
        {
            Directory.Delete(DataDirectory, recursive: true);
        }
    }
}
