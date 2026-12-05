using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using AstroHybrid.App.Models;
using AstroHybrid.App.Services;
using Xunit;

namespace AstroHybrid.App.Tests
{
    public sealed class UpdaterTests : IDisposable
    {
        private readonly string _root = Path.Combine(Path.GetTempPath(), "playroom-update-test-" + Guid.NewGuid().ToString("N"));
        public UpdaterTests() => Directory.CreateDirectory(_root);
        public void Dispose() => Directory.Delete(_root, true);

        [Theory]
        [InlineData("1.0.1", "1.0.1.0", 0)]
        [InlineData("v1.0.1+build", "1.0.1.0", 0)]
        [InlineData("1.0.10", "1.0.9", 1)]
        [InlineData("1.0.0", "1.0.1.0", -1)]
        public void ComparesInstalledVersions(string candidate, string current, int expected) =>
            Assert.Equal(expected, Math.Sign(UpdateInfo.CompareVersions(candidate, current)));

        [Theory]
        [InlineData(403, "1.0.1", false)]
        [InlineData(429, "1.0.2", true)]
        [InlineData(500, "1.0.2", true)]
        public async Task ReleasePageFallbackUsesCorrectRepositoryAndWindowsAsset(int status, string version, bool available)
        {
            using var client = new HttpClient(new Handler(request =>
            {
                const string repo = "https://github.com/imnotsharingmyname/AstroPlayroom";
                var url = request.RequestUri.AbsoluteUri;
                if (url == "https://api.github.com/repos/imnotsharingmyname/AstroPlayroom/releases")
                    return new HttpResponseMessage((HttpStatusCode)status);
                if (url == repo + "/releases/latest")
                    return new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = new HttpRequestMessage(HttpMethod.Get, repo + "/releases/tag/v" + version) };
                Assert.Equal(HttpMethod.Head, request.Method);
                Assert.Equal(repo + "/releases/download/v" + version + "/AstroPlayroom-" + version + "-Windows-x64.zip", url);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[123]) };
            }));
            var updater = new UpdateService(_root, new SettingsManager(_root), client);
            var state = await updater.CheckForUpdatesAsync();
            Assert.Null(state.ErrorMessage);
            Assert.Equal(available, state.UpdateAvailable);
            Assert.Equal("1.0.1.0", state.CurrentVersion);
        }

        [Fact]
        public void RequiresPlayroomLauncherInFlatOrWrappedPackage()
        {
            File.WriteAllText(Path.Combine(_root, "unrelated.exe"), "");
            Assert.Null(UpdateService.FindLauncherExe(_root));
            File.Delete(Path.Combine(_root, "unrelated.exe"));
            var wrapper = Directory.CreateDirectory(Path.Combine(_root, "package")).FullName;
            var launcher = Path.Combine(wrapper, "AstroPlayroom.exe");
            File.WriteAllText(launcher, "");
            Assert.Equal(launcher, UpdateService.FindLauncherExe(_root));
            Assert.Equal(wrapper, UpdateService.PackageRoot(_root));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DownloadVerifiesClosedFileAndRejectsTruncation(bool truncated)
        {
            var bytes = new byte[] { 1, 2, 3, 4 };
            using var sha = SHA256.Create();
            var hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
            using var client = new HttpClient(new Handler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) }));
            var updater = new UpdateService(_root, new SettingsManager(_root), client);
            Assert.Equal(!truncated, await updater.DownloadUpdateAsync(new UpdateInfo {
                Version = "1.0.2", FileName = "update.zip", DownloadUrl = "https://example.invalid/update.zip",
                FileSize = truncated ? 5 : 4, Sha256 = hash }));
        }

        private sealed class Handler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _respond;
            public Handler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _respond = respond;
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token) => Task.FromResult(_respond(request));
        }
    }
}
