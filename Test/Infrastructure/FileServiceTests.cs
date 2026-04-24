using FluentAssertions;
using Infrastructure.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Moq;

namespace Test.Infrastructure;

public class FileServiceTests
{
    [Fact]
    public async Task UploadFileAsync_writes_file_and_returns_relative_path()
    {
        var root = Path.Combine(Path.GetTempPath(), "filesvc_" + Guid.NewGuid());
        Directory.CreateDirectory(root);

        var env = new Mock<IWebHostEnvironment>();
        env.Setup(e => e.ContentRootPath).Returns(root);

        var http = new Mock<IHttpContextAccessor>();
        var ctx = new DefaultHttpContext();
        ctx.Request.Scheme = "https";
        ctx.Request.Host = new HostString("localhost");
        http.Setup(h => h.HttpContext).Returns(ctx);

        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["FileSettings:UploadsFolder"] = "wwwroot"
        }).Build();

        var svc = new FileService(env.Object, http.Object, config);

        var form = new Mock<IFormFile>(MockBehavior.Strict);
        form.Setup(f => f.FileName).Returns("pic.png");
        form.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns((Stream s, CancellationToken _) =>
            {
                s.WriteByte(1);
                return Task.CompletedTask;
            });

        var rel = await svc.UploadFileAsync(form.Object, "uploads/test");

        rel.Should().Contain("uploads/test/");
        rel.Should().EndWith(".png");

        var fullDir = Path.Combine(root, "wwwroot", "uploads", "test");
        Directory.Exists(fullDir).Should().BeTrue();

        try { Directory.Delete(root, true); } catch { /* ignore */ }
    }

    [Fact]
    public void GetFullUrl_empty_returns_empty()
    {
        var svc = new FileService(Mock.Of<IWebHostEnvironment>(), Mock.Of<IHttpContextAccessor>(), Mock.Of<IConfiguration>());
        svc.GetFullUrl(null).Should().BeEmpty();
        svc.GetFullUrl("").Should().BeEmpty();
    }

    [Fact]
    public void GetFullUrl_builds_absolute_url()
    {
        var env = Mock.Of<IWebHostEnvironment>();
        var ctx = new DefaultHttpContext();
        ctx.Request.Scheme = "http";
        ctx.Request.Host = new HostString("api.test");
        ctx.Request.PathBase = "/app";
        var http = new Mock<IHttpContextAccessor>();
        http.Setup(h => h.HttpContext).Returns(ctx);

        var svc = new FileService(env, http.Object, Mock.Of<IConfiguration>());
        svc.GetFullUrl("x/y.jpg").Should().Be("http://api.test/app/x/y.jpg");
    }
}
