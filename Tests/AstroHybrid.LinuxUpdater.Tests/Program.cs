using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AstroHybrid.App.Avalonia.Services;

if (!OperatingSystem.IsLinux())
    throw new PlatformNotSupportedException("Run this regression on Linux.");

if (UpdateService.LauncherVersion != "1.0.1" || UpdateService.IsNewer("1.0.1", UpdateService.LauncherVersion) ||
    UpdateService.IsNewer("1.0.1.0", UpdateService.LauncherVersion) || UpdateService.IsNewer("1.0.0", UpdateService.LauncherVersion) ||
    !UpdateService.IsNewer("v1.0.2", UpdateService.LauncherVersion) || !UpdateService.IsNewer("1.0.10", "1.0.9"))
    throw new Exception("Updater did not use the compiled package version");

foreach (var status in new[] { 403, 429, 500 })
foreach (var version in new[] { "1.0.1", "1.0.2" })
{
    using var client = new HttpClient(new ReleaseHandler(status, version));
    var update = await new UpdateService(client).CheckAsync();
    if ((update is not null) != (version == "1.0.2")) throw new Exception("Fallback version comparison failed");
    if (update is not null && (update.Asset.Name != $"AstroPlayroom-{version}-Linux-x64.tar.gz" || update.Asset.Size != 123))
        throw new Exception("Wrong fallback Linux asset");
}
using (var client = new HttpClient(new ReleaseHandler(200, "1.0.2")))
{
    var update = await new UpdateService(client).CheckAsync();
    if (update?.Asset.Name != "AstroPlayroom-1.0.2-Linux-x64.tar.gz") throw new Exception("API selected wrong platform");
}
if (Array.IndexOf(args, "--live") >= 0)
{
    if (await new UpdateService().CheckAsync() is not null) throw new Exception("Published release offered to installed 1.0.1");
    using var client = new HttpClient(new LiveFallbackHandler());
    client.DefaultRequestHeaders.UserAgent.ParseAdd("AstroPlayroom-Updater-Regression");
    if (await new UpdateService(client).CheckAsync() is not null) throw new Exception("Live fallback offered installed release");
    Console.WriteLine("Published API and forced-403 release-page checks passed.");
}

var dir = Directory.CreateTempSubdirectory("astrohybrid-updater-test-").FullName;
try
{
    var current = Path.Combine(dir, "AstroHybrid");
    var incoming = Path.Combine(dir, "incoming");
    File.Copy("/bin/sleep", current);
    File.Copy("/bin/true", incoming);
    var mode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
    File.SetUnixFileMode(current, mode);
    using var running = Process.Start(new ProcessStartInfo(current, "60") { UseShellExecute = false })
        ?? throw new Exception("Failed to launch test executable");
    try
    {
        UpdateService.ReplaceLauncher(incoming, current);
        if (running.HasExited) throw new Exception("Original process stopped");
        if (!File.ReadAllBytes(current).AsSpan().SequenceEqual(File.ReadAllBytes(incoming)))
            throw new Exception("New executable not installed");
        if (!File.ReadAllBytes(current + ".bak").AsSpan().SequenceEqual(File.ReadAllBytes("/bin/sleep")))
            throw new Exception("Backup incorrect");
        if (File.GetUnixFileMode(current) != mode) throw new Exception("Executable mode not preserved");
        using var next = Process.Start(new ProcessStartInfo(current) { UseShellExecute = false })
            ?? throw new Exception("Failed to launch replacement");
        if (!next.WaitForExit(5000) || next.ExitCode != 0) throw new Exception("Replacement failed to run");
        try
        {
            UpdateService.ReplaceLauncher(Path.Combine(dir, "missing"), current);
            throw new Exception("Missing input unexpectedly accepted");
        }
        catch (FileNotFoundException) { }
        if (!File.ReadAllBytes(current).AsSpan().SequenceEqual(File.ReadAllBytes(incoming)))
            throw new Exception("Failed update modified executable");

        var package = Path.Combine(dir, "package");
        Directory.CreateDirectory(Path.Combine(package, "Build", "runtime"));
        File.Copy(incoming, Path.Combine(package, "AstroHybrid"));
        File.WriteAllText(Path.Combine(package, "Build", "runtime", "dependency.so"), "updated dependency");
        File.WriteAllText(Path.Combine(dir, "settings.json"), "keep settings");
        UpdateService.ApplyPackage(package, current);
        if (File.ReadAllText(Path.Combine(dir, "Build", "runtime", "dependency.so")) != "updated dependency" ||
            File.ReadAllText(Path.Combine(dir, "settings.json")) != "keep settings")
            throw new Exception("Package installation lost dependencies or user settings");

        var packageIndex = Array.IndexOf(args, "--package");
        if (packageIndex >= 0)
        {
            var published = Path.GetFullPath(args[packageIndex + 1]);
            UpdateService.ApplyPackage(published, current);
            foreach (var file in Directory.GetFiles(published, "*", SearchOption.AllDirectories))
                if (!File.ReadAllBytes(file).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(dir, Path.GetRelativePath(published, file)))))
                    throw new Exception("Published package file not installed: " + file);
            Console.WriteLine("Published package installation verified byte for byte.");
        }
    }
    finally
    {
        if (!running.HasExited) running.Kill();
        running.WaitForExit();
    }
    Console.WriteLine("Linux updater replacement regression passed.");
}
finally { Directory.Delete(dir, true); }

sealed class ReleaseHandler(int status, string version) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!.AbsoluteUri;
        const string repo = "https://github.com/imnotsharingmyname/AstroPlayroom";
        if (url == "https://api.github.com/repos/imnotsharingmyname/AstroPlayroom/releases")
            return Task.FromResult(new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(
                "[{\"tag_name\":\"v" + version + "\",\"assets\":[{\"name\":\"AstroPlayroom-" + version + "-Windows-x64.zip\",\"size\":123}," +
                "{\"name\":\"AstroPlayroom-" + version + "-Linux-x64.tar.gz\",\"size\":123,\"browser_download_url\":\"" + repo + "/releases/download/v" + version + "/AstroPlayroom-" + version + "-Linux-x64.tar.gz\"}]}]") });
        if (url == repo + "/releases/latest")
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = new HttpRequestMessage(HttpMethod.Get, repo + "/releases/tag/v" + version) });
        if (request.Method == HttpMethod.Head && url == repo + "/releases/download/v" + version + "/AstroPlayroom-" + version + "-Linux-x64.tar.gz")
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[123]) });
        throw new Exception("Unexpected updater request: " + request);
    }
}

sealed class LiveFallbackHandler : DelegatingHandler
{
    public LiveFallbackHandler() : base(new HttpClientHandler()) { }
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        request.RequestUri!.Host == "api.github.com"
            ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden))
            : base.SendAsync(request, cancellationToken);
}
