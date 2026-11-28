using OrderTracking.Domain;
using OrderTracking.Infrastructure.Dto;

namespace OrderTracking.Infrastructure.Interface
{
    public interface ICustomerService
    {
        Task<Customer> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken ct = default);
        Task<Customer?> GetCustomerByEmailAsync(string email, CancellationToken ct = default);
        Task<Customer?> GetCustomerByIdAsync(Guid id, CancellationToken ct = default);
        Task<IReadOnlyList<Customer>> GetCustomers(string? searchTerm, int limit = 25, CancellationToken ct = default);
    }
}
