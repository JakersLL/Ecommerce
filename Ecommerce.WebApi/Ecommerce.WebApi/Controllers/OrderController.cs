using Ecommerce.WebApi.Business;
using Ecommerce.WebApi.Dtos;
using Ecommerce.WebApi.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class OrderController(OrderBusiness _service) : ControllerBase
    {
        [HttpPost]
        [Route("create")]
        public async Task<IActionResult> Create([FromBody] CreateOrderRequest request)
        {
            return Ok(await _service.Create(request, User.GetUserId()));
        }

        // Admin: todas las órdenes. Cliente: solo las suyas (se filtra por el token).
        [HttpGet]
        [Route("getAll")]
        public async Task<IActionResult> GetAll()
        {
            var url = $"{Request.Scheme}://{Request.Host}";
            return Ok(await _service.GetAll(url, User.GetUserId(), User.IsAdmin()));
        }
    }
}
