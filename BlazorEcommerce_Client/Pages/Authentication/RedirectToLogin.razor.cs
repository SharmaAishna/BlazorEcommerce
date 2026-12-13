using BlazorEcommerce_Client.Service.IService;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;

namespace BlazorEcommerce_Client.Pages.Authentication
{
    public partial class RedirectToLogin
    {
        [CascadingParameter]
        public Task<AuthenticationState> _authState { get; set; } = null!;
       
        [Inject]
        public NavigationManager _navigationManager { get; set; } = default!;
        bool notAuthorized {  get; set; }=false;
        protected override async Task OnInitializedAsync()
        {
            var authState = await _authState;
            if(authState?.User?.Identity is null || !authState.User.Identity.IsAuthenticated)
            {
                var returnUrl = _navigationManager.ToBaseRelativePath(_navigationManager.Uri);
                if(string.IsNullOrEmpty(returnUrl))
                {
                    _navigationManager.NavigateTo("login");

                }
                else
                { 
                    _navigationManager.NavigateTo($"login?returnUrl={Uri.EscapeDataString(returnUrl)}");
                }
            }
            else
            {
                notAuthorized = true;
            }
        }
    }
}
