using OrderTracking.Application.Interface;
using OrderTracking.Domain;
using OrderTracking.Infrastructure.Dto;
using OrderTracking.Infrastructure.Interface;

namespace OrderTracking.Application.Service
{
    public class CustomerService(ICustomerRepository customerRepository) : ICustomerService
    {
        private readonly ICustomerRepository _customerRepository = customerRepository;

        public async Task<IReadOnlyList<Customer>> GetCustomers(string? searchTerm, int limit = 25, CancellationToken ct = default)
        {
            return await _customerRepository.SearchAsync(searchTerm, limit, ct);
        }
        public async Task<Customer> CreateCustomerAsync(CreateCustomerRequest request, CancellationToken ct = default)
        {
            var existingCustomer = await _customerRepository.GetByEmailAsync(request.Email, ct);
            if (existingCustomer != null)
            {
                throw new InvalidOperationException($"A customer with email '{request.Email}' already exists.");
            }
            var customer = new Customer(request.Name, request.Email.Trim().ToLowerInvariant());
            await _customerRepository.AddAsync(customer, ct);
            return customer;
        }
        public async Task<Customer?> GetCustomerByIdAsync(Guid id, CancellationToken ct = default)
        {
            return await _customerRepository.GetByIdAsync(id, ct);
        }
        public async Task<Customer?> GetCustomerByEmailAsync(string email, CancellationToken ct = default)
        {
            return await _customerRepository.GetByEmailAsync(email, ct);
        }
    }
}
