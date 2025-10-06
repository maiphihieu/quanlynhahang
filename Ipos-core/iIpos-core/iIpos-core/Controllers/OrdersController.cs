using iIpos_core.Dto.Order;
using iIpos_core.Service.Order;
using Microsoft.AspNetCore.Mvc;

namespace ilpos_core.Controllers
{
    [Route("api/branches/{branchId}/orders")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrdersController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(int branchId, [FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            var result = await _orderService.GetAllOrdersAsync(branchId, pageNumber, pageSize);
            return Ok(result);
        }

        [HttpGet("{orderId}")]
        public async Task<IActionResult> GetById(int branchId, int orderId)
        {
            var order = await _orderService.GetOrderByIdAsync(branchId, orderId);
            if (order == null) return NotFound();
            return Ok(order);
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int branchId, [FromBody] CreateOrderRequestDto requestDto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            try
            {
                var result = await _orderService.CreateOrderAsync(branchId, requestDto);
                return Ok(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPatch("{orderId}/status")]
        public async Task<IActionResult> UpdateStatus(int branchId, int orderId, [FromBody] UpdateOrderStatusDto statusDto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var updatedOrder = await _orderService.UpdateOrderStatusAsync(branchId, orderId, statusDto.Status);
            if (updatedOrder == null) return NotFound();
            return Ok(updatedOrder);
        }
    }
}