using EmployeeManagement.Extensions;
using EmployeeManagement.Models;

namespace EmployeeManagement.Services;

/// <summary>
/// In-memory LINQ analytics queries over <see cref="Employee"/> records.
/// </summary>
public static class EmployeeAnalyticsService
{
    /// <summary>
    /// Query 1 (Where): Returns employees whose salary is at least <paramref name="minSalary"/>.
    /// </summary>
    public static IReadOnlyList<Employee> GetHighEarners(IEnumerable<Employee> employees, decimal minSalary)
    {
        ArgumentNullException.ThrowIfNull(employees);

        return employees
            .Where(e => e.Salary >= minSalary)
            .ToList();
    }

    /// <summary>
    /// Query 2 (Select): Projects employees into <see cref="EmployeeSummaryDto"/> using TotalCompensation() and GetBonusTier().
    /// </summary>
    public static IReadOnlyList<EmployeeSummaryDto> GetEmployeeSummaries(IEnumerable<Employee> employees)
    {
        ArgumentNullException.ThrowIfNull(employees);

        return employees
            .Select(static e => new EmployeeSummaryDto(
                e.Id,
                e.Name,
                e.Department,
                e.Position,
                e.Salary,
                e.TotalCompensation(),
                e.GetBonusTier()))
            .ToList();
    }

    /// <summary>
    /// Query 3 (OrderByDescending + ThenBy): Sorts employees by Salary descending, then Name ascending (OrdinalIgnoreCase).
    /// </summary>
    public static IReadOnlyList<Employee> GetSortedEmployees(IEnumerable<Employee> employees)
    {
        ArgumentNullException.ThrowIfNull(employees);

        // TODO: Sort with .OrderByDescending(...).ThenBy(..., StringComparer.OrdinalIgnoreCase).ToList()
        return employees.OrderByDescending(static e => e.Salary).ThenBy(static e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// Query 4 (GroupBy + Count/Sum/Average/MaxBy): Computes per-department payroll statistics ordered by TotalPayroll descending.
    /// </summary>
    public static IReadOnlyList<DepartmentStatsDto> GetDepartmentStats(IEnumerable<Employee> employees)
    {
        ArgumentNullException.ThrowIfNull(employees);

        // TODO: Group by Department (StringComparer.OrdinalIgnoreCase), project to DepartmentStatsDto, order by TotalPayroll descending
        return employees
        .GroupBy(static e => e.Department, StringComparer.OrdinalIgnoreCase)
        .Select(static g => new DepartmentStatsDto(
            Department: g.Key,
            Headcount: g.Count(),
            TotalPayroll: g.Sum(static e => e.Salary),
            AverageSalary: g.Average(static e => e.Salary),
            TopEarner: g.MaxBy(static e => e.Salary)?.Name ?? "N/A"))
        .OrderByDescending(static dept => dept.TotalPayroll).ToList();
    }

    /// <summary>
    /// Query 5a (Any): Returns true if any employee has a positive performance bonus.
    /// </summary>
    public static bool HasAnyWithBonus(IEnumerable<Employee> employees)
    {
        ArgumentNullException.ThrowIfNull(employees);

        // TODO: Use .Any(...)
        return employees.Any(static e => e.PerformanceBonus > 0);
    }

    /// <summary>
    /// Query 5b (All): Returns true if employees is non-empty and all employees earn at least <paramref name="minSalary"/>.
    /// </summary>
    public static bool AllMeetMinimumSalary(IEnumerable<Employee> employees, decimal minSalary)
    {
        ArgumentNullException.ThrowIfNull(employees);

        // TODO: Materialize or guard empty sequence, then check .All(...)
        var employeeList = employees as IReadOnlyCollection<Employee> ?? employees.ToList();
        return employeeList.Count > 0 && employeeList.All(e => e.Salary >= minSalary);
    }

    /// <summary>
    /// Query 6a (FirstOrDefault): Finds the first employee in <paramref name="department"/> (case-insensitive), or null.
    /// </summary>
    public static Employee? FindFirstInDepartment(IEnumerable<Employee> employees, string department)
    {
        ArgumentNullException.ThrowIfNull(employees);
        ArgumentException.ThrowIfNullOrWhiteSpace(department);

        // TODO: Use .FirstOrDefault(...)
        return employees.FirstOrDefault(e => e.Department.Equals(department, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Query 6b (SingleOrDefault): Finds the unique employee matching <paramref name="id"/>, or null (throws if duplicates exist).
    /// </summary>
    public static Employee? FindUniqueById(IEnumerable<Employee> employees, int id)
    {
        ArgumentNullException.ThrowIfNull(employees);

        // TODO: Use .SingleOrDefault(...)
        return employees.SingleOrDefault(e => e.Id == id);
    }

    /// <summary>
    /// Query 7 (OrderByDescending + Take): Returns the top <paramref name="count"/> highest-paid employees.
    /// </summary>
    public static IReadOnlyList<Employee> GetTopEarners(IEnumerable<Employee> employees, int count = 3)
    {
        ArgumentNullException.ThrowIfNull(employees);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(count);

        // TODO: OrderByDescending(Salary).Take(count).ToList()
        return employees.OrderByDescending(e => e.Salary).Take(count).ToList();
    }

    /// <summary>
    /// Query 8 (Select + Distinct): Returns distinct non-empty job positions (case-insensitive).
    /// </summary>
    public static IReadOnlyList<string> GetDistinctPositions(IEnumerable<Employee> employees)
    {
        ArgumentNullException.ThrowIfNull(employees);

        // TODO: Select Position, filter non-whitespace, Distinct(StringComparer.OrdinalIgnoreCase), ToList()
        return employees.Select(static e => e.Position).Where(static postion => !string.IsNullOrWhiteSpace(postion))
        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
