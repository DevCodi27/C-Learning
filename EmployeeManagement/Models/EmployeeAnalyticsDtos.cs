namespace EmployeeManagement.Models;

/// <summary>
/// Read-only projection of an employee for analytics and directory reports.
/// </summary>
public sealed record EmployeeSummaryDto(
    int Id,
    string Name,
    string Department,
    string Position,
    decimal BaseSalary,
    decimal? TotalCompensation,
    string? BonusTier);

/// <summary>
/// Aggregated payroll statistics for a single department.
/// </summary>
public sealed record DepartmentStatsDto(
    string Department,
    int Headcount,
    decimal TotalPayroll,
    decimal AverageSalary,
    string TopEarner);
