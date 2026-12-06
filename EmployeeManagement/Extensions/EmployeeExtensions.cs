using EmployeeManagement.Models;

namespace EmployeeManagement.Extensions;

/// <summary>
/// Domain extension methods for <see cref="Employee"/> and employee sequences.
/// </summary>
public static class EmployeeExtensions
{
    /// <summary>
    /// Returns base salary plus performance bonus (treating null bonus as 0).
    /// </summary>
    public static decimal TotalCompensation(this Employee employee)
    {
        ArgumentNullException.ThrowIfNull(employee);

        // TODO: Return employee.Salary + (employee.PerformanceBonus ?? 0m)
        return employee.Salary;
    }

    /// <summary>
    /// Streams employees belonging to the specified department (case-insensitive).
    /// </summary>
    public static IEnumerable<Employee> InDepartment(this IEnumerable<Employee> source, string department)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(department);

        return Core();

        IEnumerable<Employee> Core()
        {
            // TODO: Loop over source and `yield return` employees matching `department.Trim()` (OrdinalIgnoreCase)
            yield break;
        }
    }

    /// <summary>
    /// Classifies an employee's performance bonus tier using property/relational pattern matching.
    /// </summary>
    public static string GetBonusTier(this Employee employee)
    {
        ArgumentNullException.ThrowIfNull(employee);

        // TODO: Replace with a `switch` expression using property & relational patterns:
        // null or 0m -> "No Bonus", > 0m and < 1000m -> "Standard Bonus", >= 1000m -> "High Bonus", _ -> "Invalid Bonus"
        return "TODO";
    }
}
