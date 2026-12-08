using Microsoft.Extensions.DependencyInjection;
using VibeRe.Client.Application;
using VibeRe.Client.Infrastructure;
using VibeRe.Client.Infrastructure.Configuration;

namespace VibeRe.Client.Tests;

public class ArchitectureTests
{
    [Fact]
    public void ApplicationDependsOnlyOnRuntimeLibrariesAndPresentationToolkit()
    {
        var application = typeof(ConnectionSettingsViewModel).Assembly;
        Assert.All(application.GetReferencedAssemblies(), dependency => Assert.True(
            dependency.Name!.StartsWith("System.", StringComparison.Ordinal) ||
            dependency.Name == "CommunityToolkit.Mvvm", $"Unexpected application dependency: {dependency.Name}"));
        Assert.Contains(typeof(ServerConnector).Assembly.GetReferencedAssemblies(),
            dependency => dependency.Name == application.GetName().Name);
    }

    [Fact]
    public void NativeHostsResolveTheSharedConnectionViewModel()
    {
        using var services = new ServiceCollection()
            .AddVibeReClient(Path.Combine(Path.GetTempPath(), "unused-client.db"))
            .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        Assert.NotNull(services.GetRequiredService<ConnectionSettingsViewModel>());
    }
}
