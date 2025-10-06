using iIpos_core.Dto.Order;
using iIpos_core.Dto.Pagination;

namespace iIpos_core.Service.Order
{
    public interface IOrderService
    {
        Task<OrderResultDto> CreateOrderAsync(int branchId, CreateOrderRequestDto requestDto);
        Task<OrderResultDto?> UpdateOrderStatusAsync(int branchId, int orderId, string newStatus);
        Task<PagedResult<OrderResultDto>> GetAllOrdersAsync(int branchId, int pageNumber, int pageSize);
        Task<OrderResultDto?> GetOrderByIdAsync(int branchId, int orderId);
    }
}
