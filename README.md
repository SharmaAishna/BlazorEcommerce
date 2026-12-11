# BlazorEcommerce

It is a Clothing e-commerce website.

# Prerequisites

You need to install Visual Studio 2026, or the .NET 10 SDK with any editor. This project is built on .NET 10.
# Private settings
Passwords and keys are never kept in this repository. Set them on your own computer with
[user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), and on Azure under
**App Service > Environment variables**. Azure names use `__` instead of `:`, for example `APISettings__SecretKey`.

| Setting | Used by | What it is |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | Admin app, API | Database connection string. On Azure, add it as `DefaultConnection` on the **Connection strings** tab |
| `APISettings:SecretKey` | API | Random text of 32 or more characters that signs customer logins |
| `Stripe:ApiKey` | Admin app, API | Stripe secret key |
| `AdminUser:Email` and `AdminUser:Password` | Admin app | First admin account. Only used when the database has no admin yet |
| `Syncfusion:LicenseKey` | Admin app | Syncfusion licence key |
| `Email:UserName` and `Email:Password` | API | Mail account. Only needed if email sending is switched on |

Example, from the `Blazor_Ecommerce_WebAPI` folder:

    dotnet user-secrets set "APISettings:SecretKey" "your own long random text"

# Visit it
- This website is hosted on Azure and Database is also hosted on Azure.
- to visit the Admin app please visit https://blazorecommerceserver.azurewebsites.net
- to visit the client app please visit https://blazorecommerceclient.azurewebsites.net
# What do you get?
- Web App using ASP.NET, C#.NET, Blazor, Azure SQL Server, APIs
- Stripe Integration 
- CRUD operations on the products, and categories, and set the price according to the size of the clothes 
- Manage Orders. 
- Features Order Cancellation, Refund, and Shipping. 
- Consuming data using API's.
- Microsoft Identity for Authorization and Authentication.




