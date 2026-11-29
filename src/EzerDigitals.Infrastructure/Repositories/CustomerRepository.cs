using EzerDigitals.Core.DTOs;
using EzerDigitals.Core.Entities;
using EzerDigitals.Core.Interfaces;
using EzerDigitals.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EzerDigitals.Infrastructure.Repositories;

internal sealed class CustomerRepository(ApplicationDbContext context) : ICustomerRepository
{
    public Task<Customer?> FindByMobileAsync(string mobileNumber, CancellationToken cancellationToken) =>
        context.Customers.FirstOrDefaultAsync(c => c.MobileNumber == mobileNumber, cancellationToken);

    public Task<Customer?> GetForUpdateAsync(int id, CancellationToken cancellationToken) =>
        context.Customers.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<PagedResult<CustomerListItem>> SearchAsync(CustomerListQuery query, CancellationToken cancellationToken)
    {
        var customers = Filter(query.SearchText);

        var pageSize = Math.Clamp(query.PageSize, 1, TechnicianJobRepository.MaxPageSize);
        var totalCount = await customers.CountAsync(cancellationToken).ConfigureAwait(false);
        var lastPage = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var page = Math.Clamp(query.Page, 1, lastPage);

        var items = await Project(Order(customers).Skip((page - 1) * pageSize).Take(pageSize))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResult<CustomerListItem>(items, totalCount, page, pageSize);
    }

    public async Task<IReadOnlyList<CustomerListItem>> ListForExportAsync(CustomerListQuery query, CancellationToken cancellationToken) =>
        await Project(Order(Filter(query.SearchText))).ToListAsync(cancellationToken).ConfigureAwait(false);

    public void Add(Customer customer) => context.Customers.Add(customer);

    private IQueryable<Customer> Filter(string? searchText)
    {
        var customers = context.Customers.AsNoTracking();
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return customers;
        }

        var term = searchText.Trim();
        var pattern = SearchPatterns.Contains(term);
        var mobilePattern = SearchPatterns.MobileContains(term) ?? pattern;
        const string escape = SearchPatterns.EscapeCharacter;

        return customers.Where(c =>
            EF.Functions.Like(c.CustomerCode, pattern, escape)
            || EF.Functions.Like(c.Name, pattern, escape)
            || EF.Functions.Like(c.MobileNumber, mobilePattern, escape)
            || (c.AlternateMobileNumber != null && EF.Functions.Like(c.AlternateMobileNumber, mobilePattern, escape)));
    }

    private static IOrderedQueryable<Customer> Order(IQueryable<Customer> customers) =>
        customers.OrderBy(c => c.Name).ThenBy(c => c.Id);

    private static IQueryable<CustomerListItem> Project(IQueryable<Customer> customers) =>
        customers.Select(c => new CustomerListItem(
            c.Id,
            c.CustomerCode,
            c.Name,
            c.MobileNumber,
            c.AlternateMobileNumber,
            c.Address,
            c.Jobs.Count,
            c.CreatedAt));
}
