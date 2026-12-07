using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using RealtorApi.Domain.Properties;
using RealtorApi.Features.Properties.DeleteProperty;
using RealtorApi.Infrastructure.Persistence;

namespace RealtorApiTests.Features.Properties.DeleteProperty;

public sealed class DeletePropertyImageStorageTests
{
    [Theory]
    [InlineData("/assets/properties/imagen.png")]
    [InlineData("assets/properties/imagen.png")]
    [InlineData("/assets/properties/../archivo-ajeno.png")]
    [InlineData("https://cdn.example.com/imagen.png")]
    [InlineData("/assets/otras/imagen.png")]
    public void TryResolveManagedImagePath_RechazaFueraDelDirectorioGestionado(string imageUrl)
    {
        using var workspace = new TestEnvironment();

        var resolved = DeletePropertyImageStorage.TryResolveManagedImagePath(
            workspace,
            imageUrl,
            out _);

        if (imageUrl == "/assets/properties/imagen.png")
        {
            Assert.True(resolved);
        }
        else
        {
            Assert.False(resolved);
        }
    }

    [Fact]
    public async Task IsExclusiveReferenceAsync_DistingueCompartidaYExclusiva()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        dbContext.Properties.AddRange(
            CreateProperty(Guid.NewGuid(), "/assets/properties/exclusiva.png"),
            CreateProperty(Guid.NewGuid(), "/assets/properties/exclusiva.png"),
            CreateProperty(Guid.NewGuid(), "/assets/properties/compartida.png"),
            CreateProperty(Guid.NewGuid(), "/assets/properties/compartida.png"));
        await dbContext.SaveChangesAsync();

        Assert.False(await DeletePropertyImageStorage.IsExclusiveReferenceAsync(
            dbContext,
            "/assets/properties/exclusiva.png",
            CancellationToken.None));
    }

    [Fact]
    public async Task IsExclusiveReferenceAsync_DetectaReferenciaExclusiva()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        await using var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        dbContext.Properties.Add(CreateProperty(Guid.NewGuid(), "/assets/properties/exclusiva.png"));
        await dbContext.SaveChangesAsync();

        Assert.True(await DeletePropertyImageStorage.IsExclusiveReferenceAsync(
            dbContext,
            "/assets/properties/exclusiva.png",
            CancellationToken.None));
    }

    private static Property CreateProperty(Guid id, string imageUrl)
    {
        return new Property
        {
            Id = id,
            Title = "Propiedad",
            Description = "Descripcion",
            Address = "Direccion",
            Price = 100000,
            Status = PropertyStatusValue.Available,
            BedroomCount = 2,
            BathroomCount = 1,
            AreaSquareMeters = 80,
            ImageUrl = imageUrl,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    private sealed class TestEnvironment : IWebHostEnvironment, IDisposable
    {
        public TestEnvironment()
        {
            var root = Path.Combine(Path.GetTempPath(), "realtor-delete-tests", Guid.NewGuid().ToString("N"));
            ContentRootPath = root;
            WebRootPath = Path.Combine(root, "wwwroot");
            Directory.CreateDirectory(WebRootPath);
        }

        public string ApplicationName { get; set; } = "RealtorApiTests";
        public IFileProvider WebRootFileProvider { get; set; } = default!;
        public string WebRootPath { get; set; }
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; }
        public IFileProvider ContentRootFileProvider { get; set; } = default!;

        public void Dispose()
        {
            if (Directory.Exists(ContentRootPath))
            {
                Directory.Delete(ContentRootPath, recursive: true);
            }
        }
    }
}
