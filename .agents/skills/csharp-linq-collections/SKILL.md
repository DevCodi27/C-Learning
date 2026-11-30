---
name: csharp-linq-collections
description: >-
  Day 3 Core Topic Skill: Modern C# 12 and LINQ — Generic Collections (List<T>, Dictionary<TKey, TValue>, HashSet<T>),
  Delegates (Func<T>, Action<T>, Predicate<T>), Lambdas, Closures, Events, LINQ Operators, Deferred vs Immediate
  Execution, IEnumerable<T> vs IQueryable<T>, Extension Methods, and Pattern Matching.
---

# Day 3: Modern C# and LINQ

## 1. Core Concepts & Enterprise Patterns

### Generic Collections & Big-O CLR Internals

Choosing the right collection directly impacts latency, memory layout, and algorithmic complexity in enterprise services.

| Collection | Underlying CLR Data Structure | Lookup | Insert (Amortized) | Ordering | Primary Use Case |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **`List<T>`** | Contiguous dynamic array (`T[]`), doubles capacity (`4 -> 8 -> 16...`) when full | $O(n)$ scan (or $O(\log n)$ if sorted + `BinarySearch`) | $O(1)$ at tail; $O(n)$ at index `0` | Insertion order | Ordered sequences, indexed access, cache-friendly iteration |
| **`Dictionary<TKey, TValue>`** | Open-addressed hash table with `buckets[]` and `entries[]` structs (`hashCode`, `next`, `key`, `value`) | **$O(1)$ average**; $O(n)$ worst case on hash collision | **$O(1)$ average** | Insertion order (until removals reuse slots) | Fast ID/code lookups (`EmployeeId -> Employee`), indexing, grouping |
| **`HashSet<T>`** | Hash table storing unique keys (no value payload) | **$O(1)$ average** | **$O(1)$ average** | Unordered | Deduplication, membership checks (`ValidDepartments`), set math (`UnionWith`, `IntersectWith`) |

#### CLR Memory & Resize Mechanics
- **`List<T>`**: Backed by a single managed array `T[] _items`. When `_size == _items.Length`, `List<T>` allocates a **new array of double size** and calls `Array.Copy`, leaving the old array for GC. If you know the approximate size upfront (e.g., mapping 1,000 DTOs), pass `new List<EmployeeDto>(capacity: employees.Count)` to avoid intermediate allocations and copies.
- **`Dictionary<TKey, TValue>` & `HashSet<T>`**:
  - Lookup computes `key.GetHashCode() & 0x7FFFFFFF`, maps into `buckets[hash % buckets.Length]`, and walks the `entries[]` collision chain calling `EqualityComparer<TKey>.Default.Equals(entry.key, key)`.
  - **Custom Key Contract**: If you override `Equals`, you **must** override `GetHashCode` so equal objects return identical hash codes. Mutable properties must **never** participate in `GetHashCode()` while the object is stored as a dictionary/set key—otherwise mutating the property strands the entry in the wrong bucket.
  - **String Comparison**: Always pass `StringComparer.OrdinalIgnoreCase` when indexing by department names, emails, or codes (`new HashSet<string>(StringComparer.OrdinalIgnoreCase)`).

```csharp
using EmployeeManagement.Models;

namespace EmployeeManagement.Services;

public sealed class EmployeeDirectory
{
    private readonly Dictionary<int, Employee> _byId = new();
    private readonly HashSet<string> _activeDepartments = new(StringComparer.OrdinalIgnoreCase)
    {
        "HR", "IT", "Finance", "Sales", "Marketing"
    };

    public bool TryRegister(Employee employee)
    {
        ArgumentNullException.ThrowIfNull(employee);

        if (!_activeDepartments.Contains(employee.Department))
            return false;

        // TryAdd avoids double-hashing (ContainsKey + Add)
        return _byId.TryAdd(employee.Id, employee);
    }

    public Employee? FindById(int id) =>
        _byId.TryGetValue(id, out var employee) ? employee : null;
}
```

> **Codebase Refactoring Note (`EmployeeService.cs` & `Employee.cs`)**:
> Replacing `_employees.Find(e => e.Id == id)` (an $O(n)$ list scan with a `Predicate<Employee>` closure capture of `id`) with `Dictionary<int, Employee>` makes lookups $O(1)$ with zero closure allocation. Replacing `string[] ValidDepartments` and `propertyName.ToLower()` with `HashSet<string>(StringComparer.OrdinalIgnoreCase)` and `string.Equals(..., StringComparison.OrdinalIgnoreCase)` eliminates both linear scans and per-call string heap allocations.

---

### Delegates, Lambdas, Closures, and Events

#### Delegates (`Func`, `Action`, `Predicate`)
A delegate is a **type-safe, immutable, multicast function pointer object** (`MulticastDelegate`) in the CLR holding a target instance reference (`_target`) and a method pointer (`_methodPtr`).
- **`Action<T1, ...>`**: Returns `void` (up to 16 parameters). Used for side-effects, logging, notifications.
- **`Func<T1, ..., TResult>`**: Returns `TResult` (last type argument is always the return type). Used for projections, filters, selectors.
- **`Predicate<T>`**: Legacy equivalent of `Func<T, bool>` used by `List<T>.Find` and `List<T>.Exists`. LINQ standardized on `Func<T, bool>`.

#### Lambdas & Closure Capture (CLR Warning)
When a lambda references a local variable from its enclosing scope, the C# compiler (**Roslyn**) generates a hidden **`<>c__DisplayClass` heap class** and hoists that local variable into a field on it so the variable outlives the stack frame.
- **Zero-Allocation `static` Lambdas (C# 9+)**: Mark lambdas `static` when they do not need outer variables (`employees.Where(static e => e.Salary > 5000m)`). The compiler guarantees no closure allocation and caches a single delegate instance.

#### Events (`event EventHandler<TEventArgs>`)
An `event` wraps a delegate with `add` / `remove` accessors so external subscribers can only attach (`+=`) or detach (`-=`), never overwrite (`=`) or invoke the delegate directly from outside the publisher.

```csharp
public sealed class EmployeePromotedEventArgs(int employeeId, decimal oldSalary, decimal newSalary) : EventArgs
{
    public int EmployeeId { get; } = employeeId;
    public decimal OldSalary { get; } = oldSalary;
    public decimal NewSalary { get; } = newSalary;
}

public sealed class PromotionPublisher
{
    public event EventHandler<EmployeePromotedEventArgs>? EmployeePromoted;

    public void Promote(Employee employee, decimal newSalary)
    {
        ArgumentNullException.ThrowIfNull(employee);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(newSalary, employee.Salary);

        decimal oldSalary = employee.Salary;
        employee.Salary = newSalary;

        // Thread-safe null-conditional invocation (copies delegate reference locally)
        EmployeePromoted?.Invoke(this, new EmployeePromotedEventArgs(employee.Id, oldSalary, newSalary));
    }
}
```

---

### LINQ Core Operators & Deferred vs. Immediate Execution

LINQ (Language Integrated Query) operates over `IEnumerable<T>` (in-memory LINQ to Objects) and `IQueryable<T>` (expression trees translated by providers like EF Core).

#### Deferred vs. Immediate Execution
- **Deferred (Streaming / Lazy)**: Operators like `Where`, `Select`, `SelectMany`, `OrderBy`, `Skip`, `Take` do **not** execute when called. They construct an iterator state machine object (`IEnumerable<T>`) that yields elements on demand when `foreach` or a materializing operator pulls from `MoveNext()`.
  - *Note on `OrderBy` / `GroupBy`*: Execution is still **deferred** until enumeration starts, but once pulled, they **buffer** the sequence internally before yielding the first element.
- **Immediate (Materializing)**: Operators that return a concrete scalar or collection execute **immediately**:
  - Collection materializers: `ToList()`, `ToArray()`, `ToDictionary()`, `ToHashSet()`, `ToLookup()`
  - Element/scalar operators: `First()`, `FirstOrDefault()`, `Single()`, `SingleOrDefault()`, `Any()`, `All()`, `Count()`, `Sum()`, `Average()`, `MaxBy()`, `MinBy()`

```csharp
// Modern Employee Management LINQ queries (.NET 8+)
public static class EmployeeAnalyticsExamples
{
    public static void Run(IReadOnlyList<Employee> employees)
    {
        // 1. Filter + Project + Sort (Deferred until materialized)
        var highEarners = employees
            .Where(static e => e.Salary >= 6000m)
            .OrderByDescending(static e => e.Salary)
            .ThenBy(static e => e.Name)
            .Select(static e => new { e.Id, e.Name, e.Department, e.Salary })
            .ToList();

        // 2. GroupBy + Aggregation per Department
        var departmentStats = employees
            .GroupBy(static e => e.Department, StringComparer.OrdinalIgnoreCase)
            .Select(g => new
            {
                Department = g.Key,
                Headcount = g.Count(),
                TotalPayroll = g.Sum(static e => e.Salary),
                AverageSalary = g.Average(static e => e.Salary),
                TopEarner = g.MaxBy(static e => e.Salary)?.Name ?? "N/A"
            })
            .OrderByDescending(static d => d.TotalPayroll)
            .ToList();

        // 3. Existential & Universal Quantifiers (short-circuit on first match/mismatch)
        bool hasUnassigned = employees.Any(static e => string.IsNullOrWhiteSpace(e.Department));
        bool allAboveMinWage = employees.All(static e => e.Salary >= 1500m);

        // 4. FirstOrDefault vs SingleOrDefault
        Employee? firstIt = employees.FirstOrDefault(
            static e => e.Department.Equals("IT", StringComparison.OrdinalIgnoreCase));
        Employee? exactEmp = employees.SingleOrDefault(static e => e.Id == 101);
    }
}
```

#### `IEnumerable<T>` vs. `IQueryable<T>`
| Dimension | `IEnumerable<T>` | `IQueryable<T>` |
| :--- | :--- | :--- |
| **Delegate / AST** | Takes compiled IL delegates (`Func<T, bool>`) | Takes **Expression Trees** (`Expression<Func<T, bool>>`) |
| **Where Execution Happens** | In-process (.NET CLR memory) | Out-of-process (translated to SQL/REST by provider like EF Core) |
| **Network/Memory Impact** | Calling `.ToList()` or casting to `IEnumerable` before `.Where()` pulls the **entire DB table** into RAM first | Filters/projects at the database level (`SELECT ... WHERE ...`) |

---

### Extension Methods & Pattern Matching

#### Extension Methods
Static methods inside a top-level non-generic `static class` whose first parameter has the `this` modifier. They are syntactic sugar compiled into static method calls (`EmployeeExtensions.WithBonus(emp)`), and **null-safe** if checked inside the method body.

```csharp
namespace EmployeeManagement.Extensions;

public static class EmployeeExtensions
{
    public static decimal TotalCompensation(this Employee employee)
    {
        ArgumentNullException.ThrowIfNull(employee);
        return employee.Salary + (employee.PerformanceBonus ?? 0m);
    }

    // Custom deferred-execution pipeline operator using yield return
    public static IEnumerable<Employee> InDepartment(this IEnumerable<Employee> source, string department)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(department);

        foreach (var employee in source)
        {
            if (employee.Department.Equals(department, StringComparison.OrdinalIgnoreCase))
                yield return employee;
        }
    }
}
```

#### Modern C# Pattern Matching (C# 8–12)
Combine **type**, **property**, **relational** (`<`, `>=`), **logical** (`and`, `or`, `not`), and **list** (`[first, .., last]`) patterns in `switch` expressions and `is` checks:

```csharp
public static string ClassifyCompensationTier(IPayrollCalculable payable) => payable switch
{
    FullTimeEmployee { BaseSalary: >= 10000m, BonusPercentage: >= 15m } fte
        => $"Executive FTE: {fte.Name}",
    FullTimeEmployee { BaseSalary: > 0m } fte
        => $"Standard FTE: {fte.Name}",
    Contractor { HoursWorked: 0 }
        => "Inactive Contractor (0 hrs)",
    Contractor c when c.CalculateMonthlyPayout() >= 10000m
        => $"High-Billing Contractor: {c.CompanyName}",
    Contractor c
        => $"Standard Contractor: {c.CompanyName}",
    null
        => throw new ArgumentNullException(nameof(payable)),
    _
        => "Other Payable Entity"
};
```

> **Inherited Property Matching**: Because `FullTimeEmployee` inherits `Id`, `Name`, and `BaseSalary` from `BaseEmployee : IPayrollCalculable`, property patterns (`FullTimeEmployee { BaseSalary: >= 10000m }`) match inherited properties directly, and `BaseEmployee` can serve as a shared fallback pattern arm before `_`.

---

## 2. Common Pitfalls & Anti-Patterns

- ❌ **Anti-Pattern 1: Multiple Enumeration of Deferred Queries (`CS1` / `CA1851`)**: Iterating an unmaterialized `IEnumerable<T>` twice (`if (query.Any()) foreach (var x in query) ...`) re-executes the filter, projection, or database query twice. **Fix**: Materialize once with `.ToList()` or `.ToArray()` when iterating multiple times.
- ❌ **Anti-Pattern 2: Calling `.Count() > 0` instead of `.Any()`**: `.Count()` on a non-`ICollection<T>` sequence walks every element ($O(n)$), whereas `.Any()` stops at the first element ($O(1)$ best case).
- ❌ **Anti-Pattern 3: `FirstOrDefault()` vs `SingleOrDefault()` Confusion**: Using `FirstOrDefault()` when uniqueness is a business invariant silently hides duplicate data bugs; using `SingleOrDefault()` on non-unique filters throws `InvalidOperationException` when >1 match exists.
- ❌ **Anti-Pattern 4: Mutating a Collection Inside `foreach`**: Calling `_employees.Remove(e)` while iterating throws `InvalidOperationException: Collection was modified`. **Fix**: Use `_employees.RemoveAll(predicate)` or collect IDs/items first.
- ❌ **Anti-Pattern 5: Captured Loop Variable / Closure Allocations in Hot Paths**: Capturing mutable variables inside lambdas creates unexpected shared state or heap allocations (`<>c__DisplayClass`). Use `static` lambdas where possible.
- ❌ **Anti-Pattern 6: Event Memory Leaks**: Subscribing to a long-lived publisher's `event` without unsubscribing (`-=`) keeps the subscriber alive via the delegate's `_target` reference, preventing GC collection.
- ❌ **Anti-Pattern 7: Multi-Pass Aggregation & Empty Sequence `.Average()`**: Calling `.Sum()` and `.Average()` separately on an unmaterialized `IEnumerable<T>` enumerates twice, and `.Average()` throws `InvalidOperationException` on an empty sequence. Guard for emptiness or compute summary totals in a single pass (or inside non-empty `GroupBy` buckets).

---

## 3. Interview Questions & Evaluation Rubric

1. **What is the difference between `IEnumerable<T>` and `IQueryable<T>`?**
   - *Model Answer*: `IEnumerable<T>` lives in `System.Linq`, accepts compiled `Func<T, bool>` delegates, and executes in-process in .NET memory. `IQueryable<T>` inherits `IEnumerable<T>`, accepts `Expression<Func<T, bool>>` expression trees, and lets a query provider (such as EF Core) translate the query into SQL so filtering and projection happen at the database instead of pulling all rows into memory.
2. **Explain Deferred Execution vs. Immediate Execution in LINQ. When can deferred execution cause bugs?**
   - *Model Answer*: Deferred operators (`Where`, `Select`, `OrderBy`) build an iterator pipeline and do not execute until enumerated (`foreach`, `ToList()`, `Count()`). Bugs happen when: (a) a query is enumerated multiple times (double DB/CPU work or inconsistent results if the underlying list mutated), (b) a captured local variable changes before enumeration, or (c) an underlying resource like a `DbContext` is disposed before enumeration occurs.
3. **Compare `List<T>`, `Dictionary<TKey, TValue>`, and `HashSet<T>` in terms of lookup complexity and internal mechanics.**
   - *Model Answer*: `List<T>` wraps a contiguous array with $O(1)$ index lookup and $O(n)$ linear search (`Find`/`Contains`). `Dictionary<TKey, TValue>` and `HashSet<T>` use hash buckets and entry arrays for $O(1)$ average lookup/insertion, requiring a proper `GetHashCode`/`Equals` contract and immutable keys.
4. **How do `First()`, `FirstOrDefault()`, `Single()`, and `SingleOrDefault()` differ?**
   - *Model Answer*: `First` returns the first match and throws on empty; `FirstOrDefault` returns `default(T)` on empty; `Single` requires *exactly* one element (throws on 0 or >1); `SingleOrDefault` allows 0 or 1 element (returns `default(T)` on 0, throws on >1).
5. **What is a closure in C#, and how does it behave under the hood?**
   - *Model Answer*: When a lambda captures an outer local variable, Roslyn generates a private heap-allocated display class (`<>c__DisplayClass`) and moves the local variable into a field on that object so the lambda can read/mutate it even after the original stack frame returns. Using `static` lambdas prevents accidental captures and heap allocations.

---

## 4. Trainee Doubts & Clarifications (Dynamically Updated)

*(Will be populated automatically whenever the trainee asks questions or requests CLR/runtime deep dives during Day 3.)*

---

## 5. Code Review Findings & Best Practices (Dynamically Updated)

*(Will be populated automatically from `csharp-reviewer` audits on Day 3 code and LeetCode submissions.)*
