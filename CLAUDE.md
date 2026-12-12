# BlazorEcommerce: notes for Claude

A clothing shop (Viva Clothing) built with .NET 10:

| Project | What it is | Azure app |
|---|---|---|
| `BlazorEcommerce_Client` | Shop, Blazor WebAssembly | BlazorEcommerceClient |
| `Blazor_Ecommerce_WebAPI` | API used by the shop | BlazorEcommerceWebAPI |
| `BlazorEcommerce_Server` | Admin site, Blazor Server | BlazorEcommerceServer |
| `BlazorEcommerce_Business`, `BlazorEcommerce_DataAccessLayer`, `EcommerceModel`, `BlazorEcommerce_Common` | Shared code | |
| `BlazorEcommerce.Tests` | xUnit tests: `dotnet test BlazorEcommerce.Tests` | |

## Private settings
Passwords and keys are never kept in this repository, not even as examples. Set them on your own
computer with [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), and on Azure
under **App Service > Environment variables**. Azure names use `__` instead of `:`, for example
`APISettings__SecretKey`. Code and settings files only hold placeholders.

| Setting | Used by | What it is |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | Admin app, API | Database connection string. On Azure, add it as `DefaultConnection` on the **Connection strings** tab |
| `APISettings:SecretKey` | API | Random text of 32 or more characters that signs customer logins |
| `Stripe:ApiKey` | Admin app, API | Stripe secret key (sandbox `sk_test_` only) |
| `Stripe:WebhookSecret` | API | Signing secret (`whsec_`) of the Stripe webhook at `/api/stripewebhook` |
| `AdminUser:Email` and `AdminUser:Password` | Admin app | First admin account. Only used when the database has no admin yet |
| `Email:UserName` and `Email:Password` | API | Mail account for order emails. Optional |
| `ExchangeRates:Url` | API | Optional override of the exchange-rate source (frankfurter.dev) |

Example, from the `Blazor_Ecommerce_WebAPI` folder:

    dotnet user-secrets set "APISettings:SecretKey" "your own long random text"

## How to work in this repository
- One branch and one pull request per feature. Split commits sensibly inside it.
- Conventional commit messages, such as `fix(checkout): calculate order prices on the server`,
  ending with the `Co-Authored-By: Claude ...` line.
- Merge commits get a descriptive subject with the PR number, such as
  `feat(currency): local currency pricing and checkout (#5)`, never "Merge pull request #N".
- Ask the owner before any push, pull request, merge or deployment.
- Stripe is a sandbox account for learning. Never use live keys; test card `4242 4242 4242 4242`.
- Testing the live site: use accounts that already exist, and let the owner sign in.
  Do not register new accounts or type passwords or card numbers on the live site.
- Do not read or change the live database, except through the apps themselves.

## Prices and currencies
Prices are stored in GBP. The shop picks the visitor's country from the browser time zone (then the
browser language), which sets the currency and the phone dialling code. The API converts prices with
its own daily rate and charges Stripe in that currency; orders stay in GBP.
