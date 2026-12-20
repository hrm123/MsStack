using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using demoapis.repositories;
using demoapis.Data;
namespace demoapis.Controllers;

[ApiController]
[Route("[controller]")]
public class ProductsController : ControllerBase
{
    int productid = 3;
    private readonly AppDbContext _context;
    private readonly IUnitOfWork _unitOfWork;

    // Constructor Injection
    public ProductsController(AppDbContext context, IUnitOfWork unitOfWork)
    {
        _context = context;
        _unitOfWork = unitOfWork;
    }

    [HttpPost()]
    public async Task<ActionResult<int>> AddProduct([FromBody] ProductDTO productDTO)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        Product product = productDTO.FromDTO();
        if (productDTO.Id != -1)
        {
            return BadRequest("Product Id should be -1 for new products.");
        }
        product.Id = productid++;
        await unitOfWork.Products.AddAsync(product);
        await unitOfWork.CompleteAsync();
        return Ok(product.Id);
    }

    [HttpGet()]
    [ProducesResponseType(typeof(List<ProductDTO>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ProductDTO>>> GetProducts()
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var products = await unitOfWork.Products.GetAllAsync();
        var productDTOs = products.Select(p => p.ToDTO()).ToList();
        return Ok(productDTOs);
    }

    [HttpGet()]
    public async Task<ActionResult<ProductDTO>> GetProduct(int id)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var product = await unitOfWork.Products.GetByIdAsync(id);
        if (product == null)
        {
            return NotFound();
        }
        return Ok(product.ToDTO());
    }

    [HttpDelete()]
    public async Task<ActionResult<bool>> DeleteProduct(int id)
    {
        IUnitOfWork unitOfWork = _unitOfWork ?? new UnitOfWork(_context);
        var product = await unitOfWork.Products.GetByIdAsync(id);
        if (product == null)
        {
            return NotFound();
        }
        // To do - check password and if it matches, only then delete the user
        unitOfWork.Products.Delete(product);
        await unitOfWork.CompleteAsync();
        return Ok(true);
    }
}