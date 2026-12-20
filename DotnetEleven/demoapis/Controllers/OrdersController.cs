using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using demoapis.repositories;
using demoapis.Data;
namespace demoapis.Controllers;

[ApiController]
[Route("[controller]")]
public class OrdersController : ControllerBase
{
    int orderid = 3;
    private readonly AppDbContext _context;
    private readonly IUnitOfWork _unitOfWork;

    // Constructor Injection
    public OrdersController(AppDbContext context, IUnitOfWork unitOfWork)
    {
        _context = context;
        _unitOfWork = unitOfWork;
    }

    [HttpPost("CreateOrder")]
    public async Task<ActionResult<int>> CreateOrder([FromBody] OrderProductsDTO orderDTO)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        
        List<Product> products = new List<Product>();
        foreach(var orderProduct in orderDTO.OrderProducts)
        {
            var product = await unitOfWork.Products.GetByIdAsync(orderProduct.ProductId);
            if (product == null)
            {
                return NotFound($"Product with ID {orderProduct.ProductId} not found.");
            }
            products.Add(product);
        }

        // TODO - move business logic to a service layer instead of keeping it in the controller
        Order order = new Order
        {
            TotalPrice = orderDTO.OrderProducts.Sum(op => op.Quantity * products.Find(p => p.Id == op.ProductId)?.Price ?? 0),
            OrderDate = DateTime.UtcNow,
            OrderProducts = orderDTO.OrderProducts.Select(op => new OrderProduct
            {
                Product = _context.Products.Find(op.ProductId),
                Quantity = op.Quantity
            }).ToList()
        };

        await unitOfWork.Orders.AddAsync(order);
        await unitOfWork.CompleteAsync();
        return Ok(order.Id);
    }


    [HttpPost()]
    public async Task<ActionResult<int>> AddOrder([FromBody] OrderDTO orderDTO)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        Order order = orderDTO.FromDTO();
        if (orderDTO.Id != -1)
        {
            return BadRequest("Order Id should be -1 for new orders.");
        }
        order.Id = orderid++;
        await unitOfWork.Orders.AddAsync(order);
        await unitOfWork.CompleteAsync();
        return Ok(order.Id);
    }


    [HttpGet("GetOrderProducts")]
    [ProducesResponseType(typeof(List<OrderProductDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<OrderProductDTO>>> GetOrderProducts()
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var orders = await unitOfWork.Orders.GetAllAsync();
        var orderDTOs = orders.Select(o => o.ToOrderProductsDTO()).ToList();
        return Ok(orderDTOs);
    }

    [HttpGet()]
    [ProducesResponseType(typeof(List<OrderDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<OrderDTO>>> GetOrders()
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var orders = await unitOfWork.Orders.GetAllAsync();
        var orderDTOs = orders.Select(o => o.ToDTO()).ToList();
        return Ok(orderDTOs);
    }

    [HttpGet()]
    public async Task<ActionResult<OrderProductDTO>> GetOrder(int id)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var order = await unitOfWork.Orders.GetByIdAsync(id);
        if (order == null)
        {
            return NotFound();
        }
        return Ok(order.ToDTO());
    }

    [HttpDelete()]
    public async Task<ActionResult<bool>> DeleteOrder(int id)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var order = await unitOfWork.Orders.GetByIdAsync(id);
        if (order == null)
        {
            return NotFound();
        }
        // To do - check password and if it matches, only then delete the user
        unitOfWork.Orders.Delete(order);
        await unitOfWork.CompleteAsync();
        return Ok(true);
    }
}