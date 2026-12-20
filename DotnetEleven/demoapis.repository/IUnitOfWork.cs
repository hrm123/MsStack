
namespace demoapis.repositories;

public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    IRepository<Product> Products { get; }
    IRepository<Order> Orders { get; }
    IRepository<OrderProduct> OrderProducts { get; }
    Task<int> CompleteAsync();
}