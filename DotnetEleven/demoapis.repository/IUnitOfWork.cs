
namespace demoapis.repositories;

public interface IUnitOfWork : IDisposable
{
    IRepository<User> Users { get; }
    Task<int> CompleteAsync();
}