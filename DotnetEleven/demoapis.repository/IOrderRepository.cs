using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace demoapis.repositories;

public interface IOrderRepository : IRepository<Order>
{
    Task<IEnumerable<Order>> GetAllWithFirstLevelIncludesAsync();
}