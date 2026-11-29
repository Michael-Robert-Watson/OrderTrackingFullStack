using Microsoft.EntityFrameworkCore;
using OrderTracking.Application.Interface;
using OrderTracking.Domain;

namespace OrderTracking.Infrastructure;

public class EfCustomerRepository : ICustomerRepository
{
    private readonly OrderDbContext _db;

    public EfCustomerRepository(OrderDbContext db) => _db = db;

    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Customers.FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<Customer?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return await _db.Customers.FirstOrDefaultAsync(c => c.Email == normalized, ct);
    }

    public async Task<IReadOnlyList<Customer>> SearchAsync(string? searchTerm, int limit = 25, CancellationToken ct = default)
    {
        var query = _db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim().ToLower();
            query = query.Where(c => c.Name.ToLower().Contains(term) || c.Email.ToLower().Contains(term));
        }

        return await query
            .OrderBy(c => c.Name)
            .Take(Math.Clamp(limit, 1, 100))
            .ToListAsync(ct);
    }

    public async Task AddAsync(Customer customer, CancellationToken ct = default)
    {
        await _db.Customers.AddAsync(customer, ct);
        await _db.SaveChangesAsync(ct);
    }
}
