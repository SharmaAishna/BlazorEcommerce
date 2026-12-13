using BlazorEcommerce_Client.Service.IService;
using EcommerceModel;
using Microsoft.AspNetCore.Components;

namespace BlazorEcommerce_Client.Pages.Authentication
{
    public partial class Login
    {
        private SignInRequestDTO signInRequestDTO = new();
        public bool IsProcessing { get; set; } = false;
        public bool ShowSignInErrors { get; set; }
        public string? Errors { get; set; }
        [SupplyParameterFromQuery(Name = "returnUrl")]
        public string? ReturnUrl { get; set; }

        private string RegisterUrl => string.IsNullOrEmpty(ReturnUrl)
            ? "/register"
            : $"/register?returnUrl={Uri.EscapeDataString(ReturnUrl)}";

        [Inject]
        public IAuthenticationService _authService { get; set; } = default!;

        [Inject]
        public NavigationManager _navigationManager { get; set; } = default!;

        private async Task LogInUser()
        {
            ShowSignInErrors = false;
            IsProcessing = true;
            var result = await _authService.Login(signInRequestDTO);
            if (result.IsAuthSuccessful)
            {
                //Registeration is successful
                //Trim the slashes, so the link can only lead to a page of this shop
                _navigationManager.NavigateTo("/" + ReturnUrl?.TrimStart('/', '\\'));

            }
            
            else
            {
                //failure
                Errors = result.ErrorMessage;
                ShowSignInErrors = true;
            }
            IsProcessing = false;
        }
    }
}

