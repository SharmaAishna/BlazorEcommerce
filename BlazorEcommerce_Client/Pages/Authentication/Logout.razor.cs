using BlazorEcommerce_Client.Service.IService;
using Microsoft.AspNetCore.Components;
using System.Runtime.CompilerServices;

namespace BlazorEcommerce_Client.Pages.Authentication
{
    public partial class Logout
    {
        [Inject]
        public IAuthenticationService _authService { get; set; } = default!;

        [Inject]
        public NavigationManager _navigationManager { get; set; } = default!;
        protected async override Task OnInitializedAsync()
        {
            await _authService.Logout();
            _navigationManager.NavigateTo("/");
        }
    }
}
