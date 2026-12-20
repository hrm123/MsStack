using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace demoapis.repositories;

public class OrderRepository : Repository<Order>, IOrderRepository
{

    public OrderRepository(AppDbContext context):base(context)
    {
    }

    public async Task<IEnumerable<Order>> GetAllWithFirstLevelIncludesAsync() => await _dbSet.Include(o => o.OrderProducts).ToListAsync();

}