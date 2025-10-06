using iIpos_core.Data;
using iIpos_core.Dto.Order;
using iIpos_core.Dto.Pagination;
using iIpos_core.Service.Order;
using Microsoft.EntityFrameworkCore;

namespace ilpos_core.Service
{
    public class OrderService : IOrderService
    {
        private readonly MyDbContext _context;

        public OrderService(MyDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<OrderResultDto>> GetAllOrdersAsync(int branchId, int pageNumber, int pageSize)
        {
            var query = _context.Orders
                .Where(o => o.BranchId == branchId)
                .Include(o => o.TableInfo)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .OrderByDescending(o => o.OrderTime)
                .AsNoTracking();

            var totalCount = await query.CountAsync();
            var items = await query.Skip((pageNumber - 1) * pageSize)
                                   .Take(pageSize)
                                   .ToListAsync();

            var itemDtos = items.Select(order => new OrderResultDto
            {
                Id = order.Id,
                OrderTime = order.OrderTime,
                Status = order.Status,
                TableName = order.TableInfo?.Name,
                TotalAmount = order.TotalAmount,
                BranchId = order.BranchId,
                Items = order.OrderItems.Select(oi => new OrderItemResultDto
                {
                    ProductId = oi.ProductId,
                    ProductName = oi.Product?.Name,
                    Quantity = oi.Quantity,
                    Price = oi.PriceAtOrder
                }).ToList()
            }).ToList();

            return new PagedResult<OrderResultDto> { Items = itemDtos, TotalCount = totalCount };
        }

        public async Task<OrderResultDto?> GetOrderByIdAsync(int branchId, int orderId)
        {
            var order = await _context.Orders
                .Where(o => o.BranchId == branchId && o.Id == orderId)
                .Include(o => o.TableInfo)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (order == null) return null;

            return new OrderResultDto
            {
                Id = order.Id,
                OrderTime = order.OrderTime,
                Status = order.Status,
                TableName = order.TableInfo?.Name,
                TotalAmount = order.TotalAmount,
                BranchId = order.BranchId,
                Items = order.OrderItems.Select(oi => new OrderItemResultDto
                {
                    ProductId = oi.ProductId,
                    ProductName = oi.Product?.Name,
                    Quantity = oi.Quantity,
                    Price = oi.PriceAtOrder
                }).ToList()
            };
        }

        public async Task<OrderResultDto> CreateOrderAsync(int branchId, CreateOrderRequestDto requestDto)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var table = await _context.TableInfos.FindAsync(requestDto.TableInfoId);
                if (table == null)
                    throw new KeyNotFoundException($"Table with ID {requestDto.TableInfoId} not found.");

                if (table.BranchId != branchId)
                    throw new InvalidOperationException("Table does not belong to the specified branch.");

                decimal totalAmount = 0;
                var orderItems = new List<OrderItem>();
                var productIds = requestDto.OrderItems.Select(item => item.ProductId).ToList();
                var products = await _context.Products
                    .Where(p => productIds.Contains(p.Id))
                    .ToDictionaryAsync(p => p.Id);

                foreach (var itemDto in requestDto.OrderItems)
                {
                    if (!products.TryGetValue(itemDto.ProductId, out var product))
                        throw new KeyNotFoundException($"Product with ID {itemDto.ProductId} not found.");

                    var orderItem = new OrderItem
                    {
                        ProductId = product.Id,
                        Quantity = itemDto.Quantity,
                        PriceAtOrder = product.Price
                    };
                    orderItems.Add(orderItem);
                    totalAmount += orderItem.PriceAtOrder * orderItem.Quantity;
                }

                var newOrder = new Order
                {
                    TableInfoId = requestDto.TableInfoId,
                    BranchId = branchId,
                    OrderTime = DateTime.UtcNow,
                    TotalAmount = totalAmount,
                    Status = "Pending",
                    OrderItems = orderItems
                };

                _context.Orders.Add(newOrder);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return new OrderResultDto
                {
                    Id = newOrder.Id,
                    OrderTime = newOrder.OrderTime,
                    Status = newOrder.Status,
                    TableName = table.Name,
                    TotalAmount = newOrder.TotalAmount,
                    BranchId = newOrder.BranchId,
                    Items = newOrder.OrderItems.Select(oi => new OrderItemResultDto
                    {
                        ProductId = oi.ProductId,
                        ProductName = products[oi.ProductId].Name,
                        Quantity = oi.Quantity,
                        Price = oi.PriceAtOrder
                    }).ToList()
                };
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderResultDto?> UpdateOrderStatusAsync(int branchId, int orderId, string newStatus)
        {
            var order = await _context.Orders
                .Include(o => o.TableInfo)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.BranchId == branchId);

            if (order == null) return null;

            order.Status = newStatus;
            await _context.SaveChangesAsync();

            return new OrderResultDto
            {
                Id = order.Id,
                OrderTime = order.OrderTime,
                Status = order.Status,
                TableName = order.TableInfo?.Name,
                TotalAmount = order.TotalAmount,
                BranchId = order.BranchId,
                Items = order.OrderItems.Select(oi => new OrderItemResultDto
                {
                    ProductId = oi.ProductId,
                    ProductName = oi.Product?.Name,
                    Quantity = oi.Quantity,
                    Price = oi.PriceAtOrder
                }).ToList()
            };
        }
    }
}