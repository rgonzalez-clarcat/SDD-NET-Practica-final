using System.Net;
using Microsoft.AspNetCore.Components;
using Refit;
using RealtorWeb.Services.Api.Properties;

namespace RealtorWeb.Features.Properties.Detail;

public partial class PropertyDetail : ComponentBase, IAsyncDisposable
{
    private CancellationTokenSource? cancellationTokenSource;
    private PropertyDetailResponse? detail;
    private PropertyDetailStateType state = PropertyDetailStateType.Loading;
    private string? errorMessage;
    private string? deleteErrorMessage;
    private bool isDeleteInProgress;
    private bool showDeleteConfirmation;
    private long requestVersion;

    [Parameter]
    public string Id { get; set; } = default!;

    [Inject] private IPropertiesApi PropertiesApi { get; set; } = default!;

    [Inject] private NavigationManager Navigation { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        await LoadAsync();
    }

    private async Task LoadAsync()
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

        state = PropertyDetailStateType.Loading;
        errorMessage = null;
        detail = null;
        StateHasChanged();

        try
        {
            var response = await PropertiesApi.GetPropertyByIdAsync(Id, cancellationToken);

            if (version != requestVersion)
            {
                return;
            }

            detail = response;
            state = PropertyDetailStateType.Success;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (ApiException apiException) when (apiException.StatusCode == HttpStatusCode.NotFound)
        {
            if (version != requestVersion)
            {
                return;
            }

            state = PropertyDetailStateType.NotFound;
        }
        catch (Exception)
        {
            if (version != requestVersion)
            {
                return;
            }

            state = PropertyDetailStateType.Error;
            errorMessage = "No fue posible cargar el detalle de la propiedad. Intenta nuevamente.";
        }
        finally
        {
            if (version == requestVersion)
            {
                StateHasChanged();
            }
        }
    }

    private Task ReloadAsync() => LoadAsync();

    private void BackToList() => Navigation.NavigateTo("/");

    private void RequestDelete()
    {
        if (isDeleteInProgress)
        {
            return;
        }

        deleteErrorMessage = null;
        showDeleteConfirmation = true;
        StateHasChanged();
    }

    private void CancelDelete()
    {
        if (isDeleteInProgress)
        {
            return;
        }

        showDeleteConfirmation = false;
    }

    private async Task ConfirmDeleteAsync()
    {
        if (isDeleteInProgress || detail is null)
        {
            return;
        }

        isDeleteInProgress = true;
        deleteErrorMessage = null;
        StateHasChanged();

        try
        {
            await PropertiesApi.DeletePropertyAsync(detail.Id.ToString("D"));
            showDeleteConfirmation = false;
            Navigation.NavigateTo("/?propertyDeleted=true");
        }
        catch (ApiException apiException) when (apiException.StatusCode == HttpStatusCode.NotFound)
        {
            showDeleteConfirmation = false;
            deleteErrorMessage = "La propiedad ya no existe o fue eliminada por otra solicitud.";
        }
        catch (Exception)
        {
            showDeleteConfirmation = false;
            deleteErrorMessage = "No fue posible eliminar la propiedad. Intenta nuevamente.";
        }
        finally
        {
            isDeleteInProgress = false;
            StateHasChanged();
        }
    }

    private void DismissDeleteError()
    {
        if (deleteErrorMessage?.Contains("otra solicitud", StringComparison.Ordinal) == true)
        {
            Navigation.NavigateTo("/");
            return;
        }

        deleteErrorMessage = null;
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
