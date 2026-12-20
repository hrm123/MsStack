
namespace demoapis.repositories;

public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<Product> Products { get; }
    IOrderRepository Orders { get; }
    IRepository<OrderProduct> OrderProducts { get; }
    Task<int> CompleteAsync();
}