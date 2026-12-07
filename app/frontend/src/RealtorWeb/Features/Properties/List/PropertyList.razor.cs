using Microsoft.AspNetCore.Components;
using Refit;
using System.Net;
using RealtorWeb.Services.Api.Properties;

namespace RealtorWeb.Features.Properties.List;

public enum PropertyListStateType
{
    Loading,
    Empty,
    Error
}

public partial class PropertyList : ComponentBase, IAsyncDisposable
{
    private const int DefaultPageSize = 9;

    private CancellationTokenSource? cancellationTokenSource;
    private PagedPropertyListResponse? response;
    private string? errorMessage;
    private string? feedbackMessage;
    private bool isLoading = true;
    private bool isDeleteInProgress;
    private PropertyListItem? propertyPendingDeletion;
    private int currentPage = 1;
    private long requestVersion;

    [SupplyParameterFromQuery(Name = "propertyDeleted")]
    public bool PropertyDeleted { get; set; }

    [Inject] private IPropertiesApi PropertiesApi { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        if (PropertyDeleted)
        {
            feedbackMessage = "Propiedad eliminada correctamente.";
        }

        await LoadPageAsync(currentPage);
    }

    private bool CanGoNext => response?.HasNext == true;

    private bool CanGoPrevious => response?.HasPrevious == true;

    private async Task LoadPageAsync(int page)
    {
        requestVersion++;
        var version = requestVersion;

        if (cancellationTokenSource is not null)
        {
            await cancellationTokenSource.CancelAsync();
            cancellationTokenSource.Dispose();
        }

        cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;

        isLoading = true;
        errorMessage = null;
        StateHasChanged();

        try
        {
            var pageResponse = await PropertiesApi.GetPropertiesAsync(page, DefaultPageSize, cancellationToken);

            if (version != requestVersion)
            {
                return;
            }

            response = pageResponse;
            currentPage = pageResponse.Page;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception)
        {
            if (version != requestVersion)
            {
                return;
            }

            response = null;
            errorMessage = "No fue posible recuperar las propiedades. Intenta nuevamente.";
        }
        finally
        {
            if (version == requestVersion)
            {
                isLoading = false;
                StateHasChanged();
            }
        }
    }

    private Task ReloadAsync() => LoadPageAsync(currentPage);

    private void RequestDelete(PropertyListItem property)
    {
        if (isDeleteInProgress)
        {
            return;
        }

        propertyPendingDeletion = property;
        feedbackMessage = null;
        StateHasChanged();
    }

    private void CancelDelete()
    {
        if (isDeleteInProgress)
        {
            return;
        }

        propertyPendingDeletion = null;
    }

    private async Task ConfirmDeleteAsync()
    {
        if (isDeleteInProgress || propertyPendingDeletion is null)
        {
            return;
        }

        var property = propertyPendingDeletion;
        isDeleteInProgress = true;
        StateHasChanged();

        try
        {
            await PropertiesApi.DeletePropertyAsync(property.Id.ToString("D"));
            propertyPendingDeletion = null;
            feedbackMessage = "Propiedad eliminada correctamente.";
            await LoadPageAsync(currentPage);
        }
        catch (ApiException apiException) when (apiException.StatusCode == HttpStatusCode.NotFound)
        {
            propertyPendingDeletion = null;
            feedbackMessage = "La propiedad ya no existe o fue eliminada por otra solicitud.";
            await LoadPageAsync(currentPage);
        }
        catch (Exception)
        {
            propertyPendingDeletion = null;
            feedbackMessage = "No fue posible eliminar la propiedad. Intenta nuevamente.";
        }
        finally
        {
            isDeleteInProgress = false;
            StateHasChanged();
        }
    }

    private Task NextAsync()
    {
        if (!CanGoNext)
        {
            return Task.CompletedTask;
        }

        return LoadPageAsync(currentPage + 1);
    }

    private Task PreviousAsync()
    {
        if (!CanGoPrevious)
        {
            return Task.CompletedTask;
        }

        return LoadPageAsync(currentPage - 1);
    }

    public async ValueTask DisposeAsync()
    {
        if (cancellationTokenSource is not null)
        {
            await cancellationTokenSource.CancelAsync();
            cancellationTokenSource.Dispose();
        }
    }
}
