using BlazorEcommerce_Business.Repository.IRepository;
using BlazorEcommerce_Common;
using EcommerceModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Blazor_Ecommerce_WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductController : ControllerBase
    {
        private readonly IProductRepository _productRepository;
        public ProductController(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        /// <summary>
        /// Get All
        /// </summary>
        /// <returns></returns>

        [HttpGet]
       // [Authorize(Roles =StaticDetails.Role_Customer)]
        public async Task<IActionResult> GetAll(CancellationToken ct)
        {
            return Ok(await _productRepository.GetAll(ct));
        }

        /// <summary>
        /// Get By Id
        /// </summary>
        /// <param name="ProductId"></param>
        /// <returns></returns>

        [HttpGet("{productId}")]
        public async Task<IActionResult> GetById(int? ProductId, CancellationToken ct)
        {
            if (ProductId == null || ProductId == 0)
            {
                return BadRequest(new ErrorModelDTO()
                {
                    ErrorMessage = "Invalid Id",
                    StatusCode = StatusCodes.Status400BadRequest
                });

            }
            var product =await _productRepository.GetById(ProductId.Value, ct);
            if (product == null)
            {
                return BadRequest(new ErrorModelDTO()
                {
                    ErrorMessage = "Invalid Id",
                    StatusCode = StatusCodes.Status404NotFound
                });
            }
            return Ok(product);
        }
    }
}
