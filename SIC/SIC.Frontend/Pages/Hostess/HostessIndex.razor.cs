using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components;
using SIC.Frontend.Repositories;
using SIC.Shared.Entities;
using System.Net;
using System.Security.Claims;

namespace SIC.Frontend.Pages.Hostess
{
    [Authorize(Roles = "Admin,WeddingPlanner")]
    public partial class HostessIndex
    {
        [Inject] private IRepository repository { get; set; } = default!;
        [Inject] private SweetAlertService SweetAlertService { get; set; } = default!;
        [Inject] private NavigationManager NavigationManager { get; set; } = default!;
        [Inject] private AuthenticationStateProvider AuthenticationStateProvider { get; set; } = default!;

        [Parameter, SupplyParameterFromQuery] public string Page { get; set; } = string.Empty;
        [Parameter, SupplyParameterFromQuery] public string Filter { get; set; } = string.Empty;
        [Parameter, SupplyParameterFromQuery] public DateTime? DateSelectd { get; set; } = null;
        [Parameter, SupplyParameterFromQuery] public int? SelectedEventType { get; set; }
        [Parameter, SupplyParameterFromQuery] public string OrderBy { get; set; } = "";
        [Parameter, SupplyParameterFromQuery] public int? RecordsNumber { get; set; }

        private List<Event>? Events;
        private List<EventType>? EventTypes;

        private string? _userId;

        private int currentPage = 1;
        private int totalPages;

        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            var authState = await AuthenticationStateProvider.GetAuthenticationStateAsync();
            var user = authState.User;
            if (user.Identity is not null && user.Identity.IsAuthenticated)
            {
                var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                _userId = userId;

            }
            RecordsNumber ??= 15;
            if (!string.IsNullOrWhiteSpace(Page) && int.TryParse(Page, out var pageFromQuery))
            {
                currentPage = pageFromQuery;
            }
            await LoadEventTypes();
            await LoadEvents(currentPage);
        }

        private async Task LoadEventTypes()
        {
            var response = await repository.GetAsync<List<EventType>>("api/EventTypes");
            if (!response.Error)
                EventTypes = response.Response;
        }

        private async Task LoadEvents(int page = 1)
        {
            var ok = await LoadListAsync(page);
            if (ok)
            {
                await LoadPagesAsync();
            }
        }

        private async Task LoadPagesAsync()
        {
            var url = $"api/Events/totalRecords?PageSize={RecordsNumber ?? 15}&UserId={_userId}";

            if (!string.IsNullOrWhiteSpace(Filter))
            {
                url += $"&Filter={Filter}";
            }

            if (DateSelectd != null)
            {
                url += $"&Date={DateSelectd}";
            }
            if (SelectedEventType != null)
            {
                url += $"&EventTypeId={SelectedEventType}";
            }

            var responseHttp = await repository.GetAsync<int>(url);
            if (responseHttp.Error)
            {
                var message = await responseHttp.GetErrorMessageAsync();
                await SweetAlertService.FireAsync("Error", message, SweetAlertIcon.Error);
                return;
            }

            totalPages = responseHttp.Response;
        }

        private async Task<bool> LoadListAsync(int page)
        {
            var url = $"api/Events/paginated?UserId={_userId}&PageNumber={page}&PageSize={RecordsNumber ?? 15}";
            if (!string.IsNullOrWhiteSpace(Filter))
            {
                url += $"&Filter={Filter}";
            }
            if (DateSelectd != null)
            {
                url += $"&Date={DateSelectd}";
            }
            if (SelectedEventType != null)
            {
                url += $"&EventTypeId={SelectedEventType}";
            }
            if (!string.IsNullOrWhiteSpace(OrderBy))
            {
                url += $"&OrderBy={OrderBy}";
            }
            var responseHttp = await repository.GetAsync<List<Event>>(url);

            if (responseHttp.Error)
            {
                if (responseHttp.HttpResponseMessage.StatusCode == HttpStatusCode.NotFound)
                {
                    NavigationManager.NavigateTo("/events");
                    var message = await responseHttp.GetErrorMessageAsync();
                    await SweetAlertService.FireAsync("Error", message, SweetAlertIcon.Error);
                    return false;
                }
            }

            Events = responseHttp?.Response ?? new List<Event>();
            return true;
        }

        private async Task SelectedPageAsync(int page)
        {
            currentPage = page;
            await LoadEvents(page);
        }

        private async Task ApplyFilterAsync()
        {
            int page = 1;
            await LoadEvents(page);
        }

        private async Task CleanFilterAsync()
        {
            Filter = string.Empty;
            await LoadEvents(1);
        }
    }
}