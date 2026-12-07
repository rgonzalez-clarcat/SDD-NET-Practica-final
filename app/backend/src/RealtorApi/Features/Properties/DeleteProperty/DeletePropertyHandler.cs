using Microsoft.EntityFrameworkCore;
using RealtorApi.Infrastructure.Handlers;
using RealtorApi.Infrastructure.Persistence;

namespace RealtorApi.Features.Properties.DeleteProperty;

public sealed class DeletePropertyHandler(
    AppDbContext dbContext,
    IWebHostEnvironment environment,
    ILogger<DeletePropertyHandler> logger) : IHandler
{
    internal async Task<DeletePropertyHandlerResult> HandleAsync(
        DeletePropertyCommand command,
        CancellationToken cancellationToken)
    {
        if (command.Id is null)
        {
            throw new InvalidOperationException("DeletePropertyHandler recibio un id no parseado.");
        }

        var property = await dbContext.Properties
            .AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == command.Id.Value, cancellationToken);

        if (property is null)
        {
            logger.LogInformation(
                "Eliminacion de propiedad: no encontrada. PropertyId={PropertyId}",
                command.Id.Value);

            return DeletePropertyHandlerResult.PropertyNotFound();
        }

        var hasExclusiveManagedImage =
            DeletePropertyImageStorage.TryResolveManagedImagePath(
                environment,
                property.ImageUrl,
                out var physicalImagePath)
            && await DeletePropertyImageStorage.IsExclusiveReferenceAsync(
                dbContext,
                property.ImageUrl,
                cancellationToken);

        var deletedRows = await dbContext.Properties
            .Where(item => item.Id == command.Id.Value)
            .ExecuteDeleteAsync(cancellationToken);

        if (deletedRows == 0)
        {
            logger.LogInformation(
                "Eliminacion concurrente de propiedad: no habia fila. PropertyId={PropertyId}",
                command.Id.Value);

            return DeletePropertyHandlerResult.PropertyNotFound();
        }

        if (hasExclusiveManagedImage && physicalImagePath is not null)
        {
            try
            {
                DeletePropertyImageStorage.TryDelete(physicalImagePath);
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "Propiedad eliminada pero fallo la limpieza de imagen local exclusiva. PropertyId={PropertyId}, ImagePath={ImagePath}",
                    command.Id.Value,
                    physicalImagePath);

                return DeletePropertyHandlerResult.StorageFailure();
            }
        }

        logger.LogInformation(
            "Propiedad eliminada correctamente. PropertyId={PropertyId}",
            command.Id.Value);

        return DeletePropertyHandlerResult.Success();
    }
}

internal sealed record DeletePropertyHandlerResult(
    bool Succeeded,
    bool NotFound,
    bool StorageFailed)
{
    public static DeletePropertyHandlerResult Success()
        => new(true, false, false);

    public static DeletePropertyHandlerResult PropertyNotFound()
        => new(false, true, false);

    public static DeletePropertyHandlerResult StorageFailure()
        => new(false, false, true);
}
