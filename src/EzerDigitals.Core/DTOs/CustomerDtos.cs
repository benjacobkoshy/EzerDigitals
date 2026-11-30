namespace EzerDigitals.Core.DTOs;

/// <summary>Search criteria for the customer list. Matches code, name or either mobile number.</summary>
public sealed record CustomerListQuery(string? SearchText, int Page = 1, int PageSize = 50);

public sealed record CustomerListItem(
    int Id,
    string CustomerCode,
    string Name,
    string MobileNumber,
    string? AlternateMobileNumber,
    string? Address,
    int JobCount,
    DateTime CreatedAt);

public sealed record CustomerDetails(
    int Id,
    string CustomerCode,
    string Name,
    string MobileNumber,
    string? AlternateMobileNumber,
    string? Address);

/// <summary>Create (when <see cref="Id"/> is null) or update a customer.</summary>
public sealed record SaveCustomerRequest
{
    public int? Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public string MobileNumber { get; init; } = string.Empty;

    public string? AlternateMobileNumber { get; init; }

    public string? Address { get; init; }
}
