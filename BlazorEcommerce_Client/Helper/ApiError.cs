using EcommerceModel;
using Newtonsoft.Json;
using System.Net;

namespace BlazorEcommerce_Client.Helper
{
    public static class ApiError
    {
        /// <summary>
        /// A message for the customer when the API refuses a request
        /// </summary>
        public static string Message(HttpStatusCode statusCode, string body)
        {
            if (statusCode == HttpStatusCode.Unauthorized)
            {
                return "Your login has expired. Please log out and sign in again.";
            }
            try
            {
                var message = JsonConvert.DeserializeObject<ErrorModelDTO>(body)?.ErrorMessage;
                if (!string.IsNullOrEmpty(message))
                {
                    return message;
                }
            }
            catch (JsonException)
            {
                //the answer was not an error message from our API
            }
            return "Something went wrong. Please try again.";
        }
    }
}
