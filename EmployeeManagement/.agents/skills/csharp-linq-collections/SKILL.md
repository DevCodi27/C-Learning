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

> **Codebase Refactoring Note (`EmployeeService.cs`, `Employee.cs` & `Program.cs`)**:
> Replacing `_employees.Find(e => e.Id == id)` (an $O(n)$ list scan with a `Predicate<Employee>` closure capture of `id`) and `Delete(int id)` (`FindById` + `_employees.Remove(emp)`, two $O(n)$ scans plus a backing-array shift) with `Dictionary<int, Employee>` (`TryGetValue`, `Remove(id)`) makes lookups and deletions $O(1)$ with zero closure allocation. Replacing `string[] ValidDepartments` (`Array.Find` with closure capture in `Program.cs`) and `propertyName.ToLower()` with `HashSet<string>(StringComparer.OrdinalIgnoreCase)` and `string.Equals(..., StringComparison.OrdinalIgnoreCase)` eliminates both linear scans and per-call string heap allocations.

---

### Delegates, Lambdas, Closures, and Events

#### Delegates (`Func`, `Action`, `Predicate`)
A delegate is a **type-safe, immutable, multicast function pointer object** (`MulticastDelegate`) in the CLR holding a target instance reference (`_target`) and a method pointer (`_methodPtr`). Chaining with `+=` allocates a new combined delegate via `Delegate.Combine` rather than mutating the existing instance.
- **`Action<T1, ...>`**: Returns `void` (up to 16 parameters). Used for side-effects, logging, notifications.
- **`Func<T1, ..., TResult>`**: Returns `TResult` (last type argument is always the return type). Used for projections, filters, selectors.
- **`Predicate<T>`**: Legacy equivalent of `Func<T, bool>` used by `List<T>.Find`, `List<T>.Exists`, and `Array.Find`. LINQ standardized on `Func<T, bool>`. Note that `Predicate<T>` and `Func<T, bool>` are **nominally incompatible** delegate types — you cannot pass a `Func<T, bool>` variable directly where a `Predicate<T>` is expected.

#### Lambdas & Closure Capture (CLR Warning)
When a lambda references a local variable from its enclosing scope, the C# compiler (**Roslyn**) generates a hidden **`<>c__DisplayClass` heap class** and hoists that local variable into a field on it so the variable outlives the stack frame.
- **Zero-Allocation `static` Lambdas (C# 9+)**: Mark lambdas `static` when they do not need outer variables (`employees.Where(static e => e.Salary > 5000m)`). The compiler guarantees no closure allocation and caches a single delegate instance.
- **`for`-Loop vs `foreach` Capture**: A `for` loop shares one loop-variable storage slot across iterations (`for (int i = 0; ...)`), so lambdas created inside it all see the final mutated `i` unless copied into a loop-scoped local (`int copy = i;`). Since C# 5, `foreach` creates a fresh per-iteration variable automatically.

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
- **Deferred (Streaming / Lazy)**: Operators like `Where`, `Select`, `SelectMany`, `Take`, `Skip` compile to `yield return` iterator state machines (`IEnumerable<T>`) that do **not** allocate an intermediate `List<T>` or execute when called — they yield elements one at a time on `MoveNext()`. (Contrast this with eager helpers like `EmployeeService.ProcessMatchingEmployees` that allocate `new List<Employee>()` upfront.)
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

    // Eager argument validation + local iterator function for deferred streaming
    public static IEnumerable<Employee> InDepartment(this IEnumerable<Employee> source, string department)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(department);

        return Core();

        IEnumerable<Employee> Core()
        {
            foreach (var employee in source)
            {
                if (employee.Department.Equals(department.Trim(), StringComparison.OrdinalIgnoreCase))
                    yield return employee;
            }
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

```csharp
// C# 11+ List Pattern matching over sorted salaries
public static string DescribeSalaryRange(decimal[] sortedSalaries) => sortedSalaries switch
{
    [] => "No employees",
    [var only] => $"Single salary: {only:C}",
    [var highest, .., var lowest] => $"Range: {lowest:C} - {highest:C}"
};
```

---

## 2. Common Pitfalls & Anti-Patterns

- ❌ **Anti-Pattern 1: Multiple Enumeration of Deferred Queries (`CS1` / `CA1851`)**: Iterating an unmaterialized `IEnumerable<T>` twice (`if (query.Any()) foreach (var x in query) ...`) re-executes the filter, projection, or database query twice. **Fix**: Materialize once with `.ToList()` or `.ToArray()` when iterating multiple times.
- ❌ **Anti-Pattern 2: Calling `.Count() > 0` instead of `.Any()`**: `.Count()` on a non-`ICollection<T>` sequence walks every element ($O(n)$), whereas `.Any()` stops at the first element ($O(1)$ best case).
- ❌ **Anti-Pattern 3: `FirstOrDefault()` vs `SingleOrDefault()` Confusion**: Using `FirstOrDefault()` when uniqueness is a business invariant silently hides duplicate data bugs; using `SingleOrDefault()` on non-unique filters throws `InvalidOperationException` when >1 match exists.
- ❌ **Anti-Pattern 4: Mutating a Collection Inside `foreach`**: Calling `_employees.Remove(e)` while iterating throws `InvalidOperationException: Collection was modified`. **Fix**: Use `_employees.RemoveAll(predicate)` or collect IDs/items first.
- ❌ **Anti-Pattern 5: Captured Loop Variable / Closure Allocations in Hot Paths**: Capturing mutable variables inside lambdas creates unexpected shared state or heap allocations (`<>c__DisplayClass`). Use `static` lambdas where possible.
- ❌ **Anti-Pattern 6: Event Memory Leaks**: Subscribing to a long-lived publisher's `event` without unsubscribing (`-=`) keeps the subscriber alive via the delegate's `_target` reference, preventing GC collection.
- ❌ **Anti-Pattern 7: Multi-Pass Aggregation & Empty Sequence `.Average()`**: Calling `.Sum()` and `.Average()` separately on an unmaterialized `IEnumerable<T>` enumerates twice, and `.Average()` throws `InvalidOperationException` on an empty sequence. Guard for emptiness or compute summary totals in a single pass (or inside non-empty `GroupBy` buckets).
- ❌ **Anti-Pattern 8: Chaining `.OrderBy().OrderBy()`**: Calling `OrderBy` a second time overwrites the primary sort rather than adding a secondary key. **Fix**: Chain `.ThenBy(...)` / `.ThenByDescending(...)` after `OrderBy`/`OrderByDescending`.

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

### Q&A: DTOs, `List<T>` Resizing, Hash Lookup Mechanics, and Mutable Keys

- **What is a DTO (Data Transfer Object) and why not return `Employee` directly?**
  - Domain models (like `Models/Employee.cs`) carry sensitive fields (`Salary`, `PerformanceBonus`) and internal state. A **DTO** (e.g., `public sealed record EmployeeDirectoryDto(int Id, string Name, string Position, string Department);`) is an immutable, purpose-built projection returned across API/UI boundaries for security, payload minimization, and contract decoupling.
- **Why does `new List<EmployeeDto>(employees.Count)` outperform `new List<EmployeeDto>()`?**
  - `List<T>` starts backed by `Array.Empty<T>()` (`Capacity = 0`), allocates `T[4]` on the first `Add`, and then doubles capacity (`4 -> 8 -> 16 -> 32 ...`) on overflow, calling `Array.Copy` each time and leaving old backing arrays for Gen 0 GC. Pre-sizing via `capacity` allocates the exact `T[]` array once with zero intermediate copies.
- **How does `Dictionary<TKey, TValue>` resolve a lookup internally?**
  1. Computes `uint hash = (uint)(key.GetHashCode() & 0x7FFFFFFF)` (the bitwise AND clears the MSB sign bit of a signed 32-bit `int` so modulo bucket indexing is always non-negative).
  2. Maps to `buckets[hash % buckets.Length]` (stores `entryIndex + 1`, where `0` means empty).
  3. Walks the `entries[]` collision chain (`{ hashCode, next, key, value }`), fast-comparing `entry.hashCode == hash` first and then confirming true equality via `EqualityComparer<TKey>.Default.Equals(entry.key, key)` (required because distinct keys can collide into the same bucket or even the same 32-bit hash code).
- **Why is `EmployeeService.Delete(int id)` $O(n)$ on `List<Employee>`, and why do mutable `{ get; set; }` keys break `Dictionary`?**
  - In `Services/EmployeeService.cs`, `Delete(int id)` calls `FindById(id)` ($O(n)$ scan + closure capture) followed by `_employees.Remove(emp)` (a second $O(n)$ `IndexOf` scan + $O(n)$ `Array.Copy` shift). Replacing this with `Dictionary<int, Employee>.Remove(id)` cuts it to $O(1)$ average.
  - Using mutable `{ get; set; }` properties (like `Employee.Department` or `Employee.Id` in `Models/Employee.cs`) inside `GetHashCode()` violates the CLR hash contract: mutating the property after insertion strands the entry in its old bucket ("ghost entry") so `ContainsKey` / `Remove` hash to a different bucket and return `false`. Key dictionaries by immutable primitives (`int` ID) or `{ get; init; }` identity properties (as in `Models/BaseEmployee.cs`).
- **How do you look up the canonical casing from a case-insensitive `HashSet<string>` without `Array.Find`, and how do you iterate values in `Dictionary<int, Employee>`?**
  - Use `ValidDepartments.TryGetValue(input.Trim(), out string? matched)` instead of `Array.Find(...)`. It finds `"IT"` from `"it"` in $O(1)$ with zero closure allocation and returns the canonical element stored in the set.
  - Iterating a `Dictionary<int, Employee>` directly yields `KeyValuePair<int, Employee>` (`.Key` / `.Value`). Iterate `_employeesById.Values` (or use `_employeesById.Values.Sum(static e => e.Salary)` and divide by `_employeesById.Count` for single-pass aggregation).
- **Why choose a `static` method over an instance ("normal") method, and when should you avoid `static`?**
  - **CLR Mechanics:** A `static` method belongs to the type itself (`ContainsDuplicateSolver.ContainsDuplicate`, `TaxCalculator.CalculateAnnualTax`), so callers avoid allocating a stateless object on the managed heap (`new`), skip passing the hidden `this` pointer as arg 0, and emit a direct IL `call` (no `callvirt` `this` null-check or virtual dispatch), making JIT inlining trivial.
  - **Delegate / LINQ Advantage:** Passing a `static` method or `static` lambda to `Func`/`Action` sets the delegate's `_target = null`, allowing Roslyn to cache one delegate instance with zero closure heap allocation.
  - **Purity Signal vs. Week 2 DI Caveat:** `static` signals a pure, parameter-only operation (algorithms, `PayrollService`, `TaxCalculator`, `EmployeeService.IsValidDepartment`, extension methods). Keep methods **instance-based** (and behind interfaces like `IPayrollCalculable` or Week 2 repository/service interfaces) whenever a class holds state (`EmployeeService._employeesById`), requires polymorphism, or needs Dependency Injection and mocking in unit tests.
- **Why does `.ThenBy(static e => e, StringComparer.OrdinalIgnoreCase)` fail type inference (`CS0411`)?**
  - `Enumerable.ThenBy<TSource, TKey>(..., Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)` requires `TKey` returned by `keySelector` to match the `IComparer<TKey>` parameter. Returning `static e => e` infers `TKey = Employee`, whereas `StringComparer.OrdinalIgnoreCase` implements `IComparer<string>` (`string?`), causing a type mismatch. Project the `string` property (`static e => e.Name`) so `TKey` is inferred as `string`.
- **Why does `.All(...)` need a "non-empty" guard (`Count > 0` / `Any()`)?**
  - **Vacuous Truth:** `Enumerable.All` returns `true` when the sequence has 0 elements (because no element violated the predicate). A sequence is **non-empty** when it is not `null` and contains at least one element.
  - **Single-Enumeration Tip:** On an `IEnumerable<T>`, calling `.Any()` followed by `.All(...)` enumerates twice. Materialize once (or reuse an existing collection via `var list = employees as IReadOnlyCollection<Employee> ?? employees.ToList();`) and check `list.Count > 0 && list.All(...)`.
- **Why do some LINQ queries in `EmployeeAnalyticsService` use `static` lambdas and others don't?**
  - A `static` lambda (C# 9+) forbids capturing outer locals, method parameters, or `this` (`CS8820`), guaranteeing zero `<>c__DisplayClass` closure heap allocations and a cached delegate instance.
  - Queries that only read the lambda parameter (`static e => e.Salary`, `static e => e.Position`) **can** be `static`. Queries that capture a method parameter (`minSalary` in `GetHighEarners` / `AllMeetMinimumSalary`, `department` in `FindFirstInDepartment`, `id` in `FindUniqueById`) **cannot** be `static`.

---

## 5. Code Review Findings & Best Practices (Dynamically Updated)

- **LeetCode 217 (`Practise/ContainDuplicateSolution.cs`) — `HashSet<T>.Add` Single-Lookup Pattern & `CS0236` Field Initializer Trap:**
  - ✅ **Optimal `HashSet<T>` Usage:** Pre-sizing `new HashSet<int>(nums.Length)` + checking `if (!seen.Add(num))` performs a single hash lookup and insertion in one step ($O(n)$ time / $O(n)$ space) with early exit, avoiding double-hashing (`Contains` + `Add`).
  - ❌ **Avoid Executable Code in Class Body (`CS0236`):** Writing `public class Main () { ... }` with statements inside the class body turns variables into **instance field initializers**, which cannot reference sibling instance fields (`sol`, `nums`). Put runner/demo logic inside a `static void RunDemo()` method (or an xUnit test), not in class-level fields, since `Program.cs` already owns the top-level entry point.
  - ✅ **Modern C# 12+ Hygiene:** Always declare a file-scoped `namespace` (e.g., `namespace EmployeeManagement.Practise;`), mark stateless helper methods `static`, verify spelling/API names (`ContainsDuplicate`), and use C# 12 collection expressions (`int[] nums = [1, 2, 3];`).
- **LINQ Analytics Queries (`Services/EmployeeAnalyticsService.cs`):**
  - ❌ **Querying the Original `IEnumerable<T>` After Materializing (`AllMeetMinimumSalary`):** Materializing into `employeeList` and then calling `employees.All(...)` instead of `employeeList.All(...)` defeats single-pass materialization and re-enumerates deferred sequences.
  - ❌ **Passing a Lambda to `.Take(...)` (`GetTopEarners`):** `Enumerable.Take(int count)` accepts an `int` (or `Range`), not a predicate lambda; use `.Take(count)` directly (use `.TakeWhile(predicate)` only when stopping by condition).
  - ❌ **Passing a Comparer to `.Select(...)` or a Key Selector to `.Distinct(...)` (`GetDistinctPositions`):** `.Select(...)` only projects values (never accepts an `IEqualityComparer`), and `.Distinct(IEqualityComparer<T>?)` takes only an optional comparer (use `.DistinctBy(keySelector, comparer)` when deduplicating whole objects by a property). Also materialize `.ToList()` to satisfy `IReadOnlyList<T>`.
