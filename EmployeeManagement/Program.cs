using EmployeeManagement.Extensions;
using EmployeeManagement.Models;
using EmployeeManagement.Services;

var employeeService = new EmployeeService();
SeedSampleEmployees(employeeService);
bool isContinue = true;
List<IPayrollCalculable> payrollItems =
[
    new FullTimeEmployee(1, "Alice Johnson", 5000m, 10m),
    new Contractor("Acme Consulting", 75m) { HoursWorked = 160 }
];

while (isContinue)
{
    Console.WriteLine("================================");
    Console.WriteLine("EMPLOYEE MANAGEMENT SYSTEM");
    Console.WriteLine("1. Add Employee");
    Console.WriteLine("2. View All Employees");
    Console.WriteLine("3. Search Employees");
    Console.WriteLine("4. Update Employee");
    Console.WriteLine("5. Delete Employee");
    Console.WriteLine("6. Calculate Salary");
    Console.WriteLine("7. Calculate Annual Tax");
    Console.WriteLine("8. Polymorphic Payroll (FTE & Contractor)");
    Console.WriteLine("9. LINQ Analytics Dashboard");
    Console.WriteLine("10. Exit");
    Console.Write("Enter your choice (1-10): ");

    if (!int.TryParse(Console.ReadLine(), out int choice))
    {
        Console.WriteLine("Invalid input. Please enter a valid number.");
        continue;
    }

    switch (choice)
    {
        case 1:
            AddEmployee(employeeService);
            break;
        case 2:
            ViewAllEmployees(employeeService);
            break;
        case 3:
            SearchEmployees(employeeService);
            break;
        case 4:
            UpdateEmployee(employeeService);
            break;
        case 5:
            DeleteEmployee(employeeService);
            break;
        case 6:
            CalculateSalary(employeeService);
            break;
        case 7:
            AnnualTax();
            break;
        case 8:
            RunPolymorphicPayroll(payrollItems);
            break;
        case 9:
            RunAnalyticsDashboard(employeeService);
            break;
        case 10:
            Console.WriteLine("Exiting the program. Goodbye!");
            isContinue = false;
            break;
        default:
            Console.WriteLine("Invalid choice. Please select a number between 1 and 10.");
            break;
    }
}

void RunPolymorphicPayroll(List<IPayrollCalculable> items)
{
    Console.WriteLine("\n--- Polymorphic Payroll (FTE & Contractor) ---");
    Console.WriteLine("1. View Payroll Summary");
    Console.WriteLine("2. Add Full-Time Employee");
    Console.WriteLine("3. Add Contractor");
    Console.Write("Enter option (1-3): ");

    string option = Console.ReadLine() ?? string.Empty;

    if (option == "2")
    {
        Console.Write("Enter Employee ID: ");
        if (!int.TryParse(Console.ReadLine(), out int id)) { Console.WriteLine("Invalid ID."); return; }

        Console.Write("Enter Name: ");
        string name = Console.ReadLine() ?? string.Empty;

        Console.Write("Enter Base Salary: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal baseSalary)) { Console.WriteLine("Invalid salary."); return; }

        Console.Write("Enter Bonus Percentage: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal bonusPct)) { Console.WriteLine("Invalid bonus percentage."); return; }

        try
        {
            items.Add(new FullTimeEmployee(id, name, baseSalary, bonusPct));
            Console.WriteLine("Full-time employee added to payroll!");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"Validation error: {ex.Message}");
        }
        return;
    }

    if (option == "3")
    {
        Console.Write("Enter Company Name: ");
        string companyName = Console.ReadLine() ?? string.Empty;

        Console.Write("Enter Hourly Rate: ");
        if (!decimal.TryParse(Console.ReadLine(), out decimal hourlyRate)) { Console.WriteLine("Invalid hourly rate."); return; }

        Console.Write("Enter Hours Worked: ");
        if (!int.TryParse(Console.ReadLine(), out int hoursWorked)) { Console.WriteLine("Invalid hours worked."); return; }

        try
        {
            var contractor = new Contractor(companyName, hourlyRate) { HoursWorked = hoursWorked };
            items.Add(contractor);
            Console.WriteLine("Contractor added to payroll!");
        }
        catch (ArgumentException ex)
        {
            Console.WriteLine($"Validation error: {ex.Message}");
        }
        return;
    }

    if (option != "1")
    {
        Console.WriteLine("Invalid option.");
        return;
    }

    decimal totalPayout = 0m;

    foreach (var item in items)
    {
        decimal payout = item.CalculateMonthlyPayout();
        totalPayout += payout;

        string label = item switch
        {
            FullTimeEmployee fte => $"FTE #{fte.Id} {fte.Name}",
            Contractor c => $"Contractor ({c.CompanyName}, {c.HoursWorked} hrs)",
            _ => "Unknown"
        };

        Console.WriteLine($"{label} => Monthly Payout: {payout:C}");
    }

    Console.WriteLine($"Total Monthly Payout: {totalPayout:C}");
}

string GetDepartment()
{
    while (true)
    {
        Console.Write($"Enter Employee Department ({string.Join(", ", EmployeeService.ValidDepartments)}): ");
        string department = (Console.ReadLine() ?? string.Empty).Trim();

        if (EmployeeService.ValidDepartments.TryGetValue(department, out string? matched))
        {
            return matched;
        }

        Console.WriteLine("You entered an invalid department. Please choose from the list.");
    }
}

void AddEmployee(EmployeeService service)
{
    Console.WriteLine("\n--- Adding New Employee ---");

    Console.Write("Enter Employee Name: ");
    string name = Console.ReadLine() ?? string.Empty;

    Console.Write("Enter Employee Position: ");
    string position = Console.ReadLine() ?? string.Empty;

    string department = GetDepartment();

    Console.Write("Enter Employee Salary: ");
    if (!decimal.TryParse(Console.ReadLine(), out decimal salary))
    {
        Console.WriteLine("Invalid input for Salary.");
        return;
    }

    Console.Write("Enter Performance Bonus (press Enter to skip): ");
    string bonusInput = Console.ReadLine() ?? string.Empty;
    decimal? bonus = decimal.TryParse(bonusInput, out decimal parsedBonus) ? parsedBonus : null;

    try
    {
        var added = service.Add(name, position, department, salary, bonus);
        Console.WriteLine($"Employee #{added.Id} ({added.Name}) added successfully!");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Validation error: {ex.Message}");
    }
}

void ViewAllEmployees(EmployeeService service)
{
    Console.WriteLine("\n--- All Employees ---");
    var employees = service.GetAll();

    if (employees.Count == 0)
    {
        Console.WriteLine("No employees found.");
        return;
    }

    foreach (var emp in employees)
    {
        Console.WriteLine($"ID: {emp.Id} | Name: {emp.Name} | Position: {emp.Position} | Dept: {emp.Department} | Salary: {emp.Salary:C}");
    }
}

void SearchEmployees(EmployeeService service)
{
    Console.WriteLine("\n--- Search Employees ---");
    Console.WriteLine("1. Search by Employee ID");
    Console.WriteLine("2. Search by Department");
    Console.WriteLine("3. Search by Position");
    Console.WriteLine("4. Search by Name");
    Console.Write("Enter option (1-4): ");

    if (!int.TryParse(Console.ReadLine(), out int option))
    {
        Console.WriteLine("Invalid option.");
        return;
    }

    switch (option)
    {
        case 1:
            SearchById(service);
            break;
        case 2:
            SearchByCriteria(service, "Department", static (emp, term) =>
                emp.Department.Equals(term, StringComparison.OrdinalIgnoreCase));
            break;
        case 3:
            SearchByCriteria(service, "Position", static (emp, term) =>
                emp.Position.Contains(term, StringComparison.OrdinalIgnoreCase));
            break;
        case 4:
            SearchByCriteria(service, "Name", static (emp, term) =>
                emp.Name.Contains(term, StringComparison.OrdinalIgnoreCase));
            break;
        default:
            Console.WriteLine("Invalid option. Please choose 1-4.");
            break;
    }
}

void SearchById(EmployeeService service)
{
    Console.Write("\nEnter Employee ID to search: ");
    if (!int.TryParse(Console.ReadLine(), out int searchId))
    {
        Console.WriteLine("Invalid Employee ID.");
        return;
    }

    var emp = service.FindById(searchId);
    if (emp != null)
    {
        Console.WriteLine($"Found:\nID: {emp.Id} | Name: {emp.Name} | Position: {emp.Position} | Dept: {emp.Department} | Salary: {emp.Salary:C}");
    }
    else
    {
        Console.WriteLine("Employee not found.");
    }
}

void SearchByCriteria(EmployeeService service, string label, Func<Employee, string, bool> matcher)
{
    Console.Write($"\nEnter {label} to search: ");
    string term = (Console.ReadLine() ?? string.Empty).Trim();
    if (string.IsNullOrWhiteSpace(term))
    {
        Console.WriteLine($"{label} cannot be empty.");
        return;
    }

    var matches = EmployeeService.ProcessMatchingEmployees(
        service.GetAll(),
        emp => matcher(emp, term)).ToList();

    if (matches.Count == 0)
    {
        Console.WriteLine("No matching employees found.");
        return;
    }

    foreach (var emp in matches)
    {
        Console.WriteLine($"ID: {emp.Id} | Name: {emp.Name} | Position: {emp.Position} | Dept: {emp.Department} | Salary: {emp.Salary:C}");
    }
}
void UpdateEmployee(EmployeeService service)
{
    Console.Write("\nEnter Employee ID to update: ");
    if (!int.TryParse(Console.ReadLine(), out int updateId))
    {
        Console.WriteLine("Invalid Employee ID.");
        return;
    }

    var emp = service.FindById(updateId);
    if (emp == null)
    {
        Console.WriteLine("Employee not found.");
        return;
    }

    Console.Write($"Enter new Name (current: {emp.Name}, leave blank to keep): ");
    string newName = Console.ReadLine() ?? string.Empty;
    if (!string.IsNullOrWhiteSpace(newName)) emp.Name = newName;

    Console.Write($"Enter new Position (current: {emp.Position}, leave blank to keep): ");
    string newPos = Console.ReadLine() ?? string.Empty;
    if (!string.IsNullOrWhiteSpace(newPos)) emp.Position = newPos;

    Console.Write($"Enter new Department (current: {emp.Department}, leave blank to keep): ");
    string newDept = Console.ReadLine() ?? string.Empty;
    if (!string.IsNullOrWhiteSpace(newDept))
    {
        if (EmployeeService.ValidDepartments.TryGetValue(newDept.Trim(), out string? matched))
        {
            emp.Department = matched;
        }
        else Console.WriteLine("Invalid department entered, keeping current.");
    }

    Console.Write($"Enter new Salary (current: {emp.Salary}, leave blank to keep): ");
    string newSalaryInput = Console.ReadLine() ?? string.Empty;
    if (decimal.TryParse(newSalaryInput, out decimal newSalary))
    {
        emp.Salary = newSalary;
    }

    Console.WriteLine("Employee updated successfully!");
}

void DeleteEmployee(EmployeeService service)
{
    Console.Write("\nEnter Employee ID to delete: ");
    if (!int.TryParse(Console.ReadLine(), out int deleteId))
    {
        Console.WriteLine("Invalid Employee ID.");
        return;
    }

    if (service.Delete(deleteId))
    {
        Console.WriteLine("Employee deleted successfully!");
    }
    else
    {
        Console.WriteLine("Employee not found.");
    }
}

void CalculateSalary(EmployeeService service)
{
    if (service.GetCount() == 0)
    {
        Console.WriteLine("No employees found.");
        return;
    }

    Console.WriteLine("\n1. Calculate Net Salary for an Individual Employee");
    Console.WriteLine("2. View Total and Average Payroll of all Employees");
    Console.Write("Enter option (1-2): ");
    string option = Console.ReadLine() ?? string.Empty;

    if (option == "1")
    {
        Console.Write("Enter Employee ID: ");
        if (!int.TryParse(Console.ReadLine(), out int empId))
        {
            Console.WriteLine("Invalid Employee ID.");
            return;
        }

        var emp = service.FindById(empId);
        if (emp == null)
        {
            Console.WriteLine("Employee not found.");
            return;
        }

        Console.Write("Enter Bonus Amount: ");
        decimal.TryParse(Console.ReadLine(), out decimal bonus);

        Console.Write("Enter Deduction Amount: ");
        decimal.TryParse(Console.ReadLine(), out decimal deductions);

        var breakdown = PayrollService.CalculateNetSalary(emp.Salary, bonus, deductions);
        Console.WriteLine($"\n--- Salary Breakdown for {emp.Name} (ID: {emp.Id}) ---");
        Console.WriteLine($"Base Salary:  {emp.Salary:C}");
        Console.WriteLine($"Bonus:       +{breakdown.Bonus:C}");
        Console.WriteLine($"Deductions:  -{breakdown.Deductions:C}");
        Console.WriteLine("----------------------------------");
        Console.WriteLine($"Net Salary:   {breakdown.NetSalary:C}");
    }
    else if (option == "2")
    {
        var (total, avg) = service.GetPayrollSummary();
        Console.WriteLine("\n--- Company Payroll Summary ---");
        Console.WriteLine($"Total Employees: {service.GetCount()}");
        Console.WriteLine($"Total Payroll:   {total:C}");
        Console.WriteLine($"Average Salary:  {avg:C}");
    }
    else
    {
        Console.WriteLine("Invalid option.");
    }
}

void AnnualTax()
{
    Console.Write("\nEnter Gross Salary: ");
    if (!decimal.TryParse(Console.ReadLine(), out decimal grossSalary))
    {
        Console.WriteLine("Error: Please enter a valid numeric salary.");
        return;
    }

    Console.Write("Are you a remote worker? (Yes/No): ");
    string userRes = Console.ReadLine() ?? string.Empty;
    bool isRemote = string.Equals(userRes.Trim(), "yes", StringComparison.OrdinalIgnoreCase);

    decimal tax = TaxCalculator.CalculateAnnualTax(grossSalary, isRemote);
    Console.WriteLine($"\nAnnual Tax Liability: {tax:C}\n");
}

void SeedSampleEmployees(EmployeeService service)
{
    service.Add("Alice Johnson", "Senior Engineer", "IT", 9500m, 1500m);
    service.Add("Bob Smith", "Junior Engineer", "IT", 5200m, 500m);
    service.Add("Carol Davis", "HR Manager", "HR", 7200m, null);
    service.Add("David Lee", "Financial Analyst", "Finance", 6800m, 800m);
    service.Add("Eva Patel", "Account Executive", "Sales", 6100m, 1200m);
}

void RunAnalyticsDashboard(EmployeeService service)
{
    var employees = service.GetAll();
    if (employees.Count == 0)
    {
        Console.WriteLine("No employees available for analytics.");
        return;
    }

    Console.WriteLine("\n=== LINQ Analytics Dashboard ===");

    Console.WriteLine("\n1. High Earners (>= $6,500):");
    foreach (var emp in EmployeeAnalyticsService.GetHighEarners(employees, 6500m))
        Console.WriteLine($"   - {emp.Name} ({emp.Department}): {emp.Salary:C}");

    Console.WriteLine("\n2. Employee Summaries (DTO + TotalCompensation + BonusTier):");
    foreach (var dto in EmployeeAnalyticsService.GetEmployeeSummaries(employees))
        Console.WriteLine($"   - #{dto.Id} {dto.Name} | {dto.Department} | Base: {dto.BaseSalary:C} | Total: {dto.TotalCompensation:C} | Tier: {dto.BonusTier}");

    Console.WriteLine("\n3. Sorted by Salary Desc, Name Asc:");
    foreach (var emp in EmployeeAnalyticsService.GetSortedEmployees(employees))
        Console.WriteLine($"   - {emp.Name}: {emp.Salary:C}");

    Console.WriteLine("\n4. Department Stats:");
    foreach (var dept in EmployeeAnalyticsService.GetDepartmentStats(employees))
        Console.WriteLine($"   - {dept.Department}: {dept.Headcount} staff | Total: {dept.TotalPayroll:C} | Avg: {dept.AverageSalary:C} | Top: {dept.TopEarner}");

    Console.WriteLine("\n5. Quantifiers:");
    Console.WriteLine($"   - Any employee has bonus: {EmployeeAnalyticsService.HasAnyWithBonus(employees)}");
    Console.WriteLine($"   - All earn >= $5,000: {EmployeeAnalyticsService.AllMeetMinimumSalary(employees, 5000m)}");

    Console.WriteLine("\n6. Element Operators:");
    var firstIt = EmployeeAnalyticsService.FindFirstInDepartment(employees, "it");
    var uniqueEmp = EmployeeAnalyticsService.FindUniqueById(employees, 1);
    Console.WriteLine($"   - First in IT: {firstIt?.Name ?? "None"}");
    Console.WriteLine($"   - Unique ID #1: {uniqueEmp?.Name ?? "None"}");

    Console.WriteLine("\n7. Top 3 Earners:");
    foreach (var emp in EmployeeAnalyticsService.GetTopEarners(employees, 3))
        Console.WriteLine($"   - {emp.Name}: {emp.Salary:C}");

    Console.WriteLine("\n8. Distinct Positions:");
    Console.WriteLine($"   - {string.Join(", ", EmployeeAnalyticsService.GetDistinctPositions(employees))}");

    Console.WriteLine("\n9. Extension InDepartment(\"IT\"):");
    foreach (var emp in employees.InDepartment("IT"))
        Console.WriteLine($"   - {emp.Name} ({emp.Position})");
}
