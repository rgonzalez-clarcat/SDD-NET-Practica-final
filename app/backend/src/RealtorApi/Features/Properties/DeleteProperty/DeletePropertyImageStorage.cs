using Microsoft.EntityFrameworkCore;
using RealtorApi.Infrastructure.Persistence;

namespace RealtorApi.Features.Properties.DeleteProperty;

public static class DeletePropertyImageStorage
{
    public static bool TryResolveManagedImagePath(
        IWebHostEnvironment environment,
        string? imageUrl,
        out string? physicalPath)
    {
        physicalPath = null;

        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return false;
        }

        if (!Uri.TryCreate(imageUrl, UriKind.RelativeOrAbsolute, out var uri))
        {
            return false;
        }

        if (uri.IsAbsoluteUri)
        {
            return false;
        }

        var normalizedUrl = imageUrl.Replace('\\', '/');
        const string prefix = "/assets/properties/";

        if (!normalizedUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var relativeFile = normalizedUrl[prefix.Length..];
        if (relativeFile.Length == 0 || relativeFile.Contains('/'))
        {
            return false;
        }

        var webRootPath = environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRootPath))
        {
            webRootPath = Path.Combine(environment.ContentRootPath, "wwwroot");
        }

        var assetsDirectory = Path.GetFullPath(Path.Combine(webRootPath, "assets", "properties"));
        var candidatePath = Path.GetFullPath(Path.Combine(assetsDirectory, relativeFile));
        var assetsPrefix = assetsDirectory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!candidatePath.StartsWith(assetsPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        physicalPath = candidatePath;
        return true;
    }

    public static async Task<bool> IsExclusiveReferenceAsync(
        AppDbContext dbContext,
        string? imageUrl,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return false;
        }

        var referenceCount = await dbContext.Properties
            .CountAsync(property => property.ImageUrl == imageUrl, cancellationToken);

        return referenceCount == 1;
    }

    public static void TryDelete(string physicalPath)
    {
        if (File.Exists(physicalPath))
        {
            File.Delete(physicalPath);
        }
    }
}
