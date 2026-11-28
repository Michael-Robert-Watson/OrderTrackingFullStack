using OrderTracking.Domain;

namespace OrderTracking.Application.Interface;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Customer?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<IReadOnlyList<Customer>> SearchAsync(string? searchTerm, int limit = 25, CancellationToken ct = default);
    Task AddAsync(Customer customer, CancellationToken ct = default);
}