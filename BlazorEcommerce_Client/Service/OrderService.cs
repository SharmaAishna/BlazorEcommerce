using BlazorEcommerce_Client.Helper;
using BlazorEcommerce_Client.Service.IService;
using EcommerceModel;
using Newtonsoft.Json;
using System.Text;

namespace BlazorEcommerce_Client.Service
{
    public class OrderService : IOrderService
    {
        private readonly HttpClient _httpClient;
        private IConfiguration _configuration;
        private string BaseServerUrl;

        public OrderService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            BaseServerUrl = _configuration.GetSection("BaseServerUrl").Value ?? string.Empty;
        }

        public async Task<OrderDTO> Create(StripePaymentDTO paymentDTO)
        {
            var content = JsonConvert.SerializeObject(paymentDTO);
            var bodyContent = new StringContent(content, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("api/order/create", bodyContent);
            string responseResult = response.Content.ReadAsStringAsync().Result;
            if (response.IsSuccessStatusCode)
            {
                var result = JsonConvert.DeserializeObject<OrderDTO>(responseResult)
                    ?? throw new InvalidOperationException("The server sent an empty answer");
                return result;
            }
            throw new Exception(ApiError.Message(response.StatusCode, responseResult));
        }

        public async Task<IEnumerable<OrderDTO>> GetAll(string? userId = null)
        {
            var response = await _httpClient.GetAsync("/api/order");
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var orders = JsonConvert.DeserializeObject<IEnumerable<OrderDTO>>(content) ?? [];

                return orders;
            }
            return new List<OrderDTO>();
        }

        public async Task<OrderDTO> GetById(int orderHeaderId)
        {
            var response = await _httpClient.GetAsync($"/api/order/{orderHeaderId}");
            var content = await response.Content.ReadAsStringAsync();
            if (response.IsSuccessStatusCode)
            {
                var order = JsonConvert.DeserializeObject<OrderDTO>(content)
                    ?? throw new InvalidOperationException("The server sent an empty answer");

                return order;
            }
            else
            {
                var errorModel = JsonConvert.DeserializeObject<ErrorModelDTO>(content);
                throw new Exception($"Error: {errorModel?.ErrorMessage ?? content}");
            }

        }

        public async Task<OrderHeaderDTO> MarkPaymentSuccessful(OrderHeaderDTO orderHeaderDTO)
        {
            var content = JsonConvert.SerializeObject(orderHeaderDTO);
            var bodyContent = new StringContent(content, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync("api/order/paymentsuccessful", bodyContent);
            string responseResult = response.Content.ReadAsStringAsync().Result;
            if (response.IsSuccessStatusCode)
            {
                var result = JsonConvert.DeserializeObject<OrderHeaderDTO>(responseResult)
                    ?? throw new InvalidOperationException("The server sent an empty answer");
                return result;
            }
            throw new Exception(ApiError.Message(response.StatusCode, responseResult));
        }
    }
}

