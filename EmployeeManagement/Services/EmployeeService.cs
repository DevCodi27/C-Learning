using System.Globalization;
using EmployeeManagement.Models;

namespace EmployeeManagement.Services;

public class EmployeeService
{
    private readonly Dictionary<int, Employee> _employeesById = new();
    private int _nextId = 0;

    public static readonly HashSet<string> ValidDepartments = new(StringComparer.OrdinalIgnoreCase)
    {
        "HR", "IT", "Finance", "Sales", "Marketing"
    };


    public static bool IsValidDepartment(string? department) => !string.IsNullOrWhiteSpace(department) && ValidDepartments.Contains(department.Trim());

    public IReadOnlyCollection<Employee> GetAll() => _employeesById.Values;

    public int GetCount() => _employeesById.Count;

    public Employee Add(string name, string position, string department, decimal salary, decimal? performanceBonus)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (!IsValidDepartment(department)) throw new ArgumentException($"Invalid department: '{department}'.", nameof(department));

        _nextId++;
        var employee = new Employee
        {
            Id = _nextId,
            Name = name.Trim(),
            Position = position.Trim(),
            Department = department.Trim(),
            Salary = salary,
            PerformanceBonus = performanceBonus
        };

        if(!_employeesById.TryAdd(employee.Id, employee)) throw new InvalidOperationException($"Duplicate employee ID {employee.Id}");
        return employee;
    }

    public Employee? FindById(int id) => _employeesById.TryGetValue(id, out var employee) ? employee: null;

    public bool Delete(int id) => _employeesById.Remove(id);

    public (decimal TotalPayroll, decimal AverageSalary) GetPayrollSummary()
    {
        if (_employeesById.Count == 0) return (0m, 0m);

        decimal total = _employeesById.Values.Sum(static e => e.Salary);
        decimal average = total/_employeesById.Count;

        return (total, average);
    }

    public static IEnumerable<Employee> ProcessMatchingEmployees( IEnumerable<Employee> employees, Func<Employee, bool> filter,
        Action<Employee>? auditAction = null)
    {
        var matches = new List<Employee>();
        foreach (var emp in employees)
        {
            if(filter(emp))
            {
                auditAction?.Invoke(emp);
                matches.Add(emp);
            }
        }
        return matches;
    }


}
