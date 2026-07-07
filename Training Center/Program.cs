using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using EFCore.BulkExtensions;
using System.Diagnostics;
using TrainingCenter.Data;
using TrainingCenter.Entities;


// Configuration setup
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();


// Read connection string
string? connectionString =
    configuration.GetConnectionString("DefaultConnection");


// Validate values
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.WriteLine("Connection string 'DefaultConnection' was not found.");
    return;
}


// Create options
var options =
    new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(connectionString)
        .LogTo(Console.WriteLine, LogLevel.Information)
        .EnableSensitiveDataLogging()
        .Options;


// Create context
using var context = new AppDbContext(options);


// Test connection if relevant
if (!context.Database.CanConnect())
{
    Console.WriteLine("Could not connect to TrainingCenterDB.");
    return;
}

Console.WriteLine("Connected successfully to TrainingCenterDB.");
Console.WriteLine();


// Call main methods
//CompareCount(context);
//PrintSeparator();

//CompareAverage(context);
//PrintSeparator();

//CompareSum(context);

//ShowMinMax(context);

//ShowReports(context);

//ShowStudentsPerStatusHaving(context);

// very important for joining entities and loading related data
//CompareIncludeApproaches(context);

// using Include() and ThenInclude() to load related data in multiple levels
//ShowStudentsWithEnrollmentsAndCourses(context);

// using Inner Join() to combine data from Courses and Instructors
//ShowCourseReport(context);

// using Left Join to show students with or without profiles
//ShowStudentsWithProfiles(context);

// using SelectMany() to flatten Students -> Enrollments
//ShowStudentEnrollments(context);

// using subquery to show courses priced above the average course price
//ShowExpensiveCourses(context);

// Comparing bad vs good pagination using Skip() and Take()
//ComparePagination(context);

// Comparing bad vs good update approaches in EF Core
//UpdateStudent(context);

// Demonstrating INSERT and DELETE operations in EF Core
int newStudentId = InsertStudent(context); PrintSeparator();
DeleteStudent(context, newStudentId);

// Demonstrating three bulk insert approaches and comparing their performance
//bulkInsertsComparison(context);


/// <summary>
/// calls the three bulk insert approaches and compares their performance.
/// </summary>
static void bulkInsertsComparison(AppDbContext context)
{
    long badTime = RunBadBulkInsert(context);
    PrintSeparator();
    long goodTime = RunGoodBulkInsert(context);
    PrintSeparator();
    long bulkTime = RunBestBulkInsertUsingBulkExtensions(context);
    PrintSeparator();
    ShowComparison(badTime, goodTime, bulkTime);
}

/// <summary>
/// Demonstrates the bad bulk insert approach by calling SaveChanges() inside the loop.
/// </summary>
static long RunBadBulkInsert(AppDbContext context)
{
    Console.WriteLine("BAD BULK INSERT - SaveChanges() Inside Loop");
    Console.WriteLine("-------------------------------------------");
    Console.WriteLine();

    var stopwatch = Stopwatch.StartNew();

    for (int i = 1; i <= 10; i++)
    {
        var student = new Student
        {
            FirstName = "Bad",
            LastName = $"Student{i}",
            Email = $"bad{i}@test.com",
            Status = "Active",
            RegisteredAt = DateTime.Now
        };

        context.Students.Add(student);

        // BAD: SaveChanges() inside the loop creates many database calls
        int affectedRows = context.SaveChanges();

        Console.WriteLine(
            $"Inserted Student {i} | Generated ID: {student.StudentId} | Affected Rows: {affectedRows}");
    }

    stopwatch.Stop();

    Console.WriteLine();
    Console.WriteLine($"Time Taken - BAD: {stopwatch.ElapsedMilliseconds} ms");
    Console.WriteLine("Result: Many database calls were executed.");
    Console.WriteLine();

    return stopwatch.ElapsedMilliseconds;
}

/// <summary>
/// Demonstrates the good bulk insert approach by adding all entities first,
/// then calling SaveChanges() only once.
/// </summary>
static long RunGoodBulkInsert(AppDbContext context)
{
    Console.WriteLine("GOOD BULK INSERT - Single SaveChanges()");
    Console.WriteLine("---------------------------------------");
    Console.WriteLine();

    var stopwatch = Stopwatch.StartNew();

    var students = new List<Student>();

    for (int i = 1; i <= 10; i++)
    {
        students.Add(new Student
        {
            FirstName = "Good",
            LastName = $"Student{i}",
            Email = $"good{i}@test.com",
            Status = "Active",
            RegisteredAt = DateTime.Now
        });
    }

    context.Students.AddRange(students);

    Console.WriteLine("Students added to Change Tracker as Added.");
    Console.WriteLine("INSERT does not support ToQueryString().");
    Console.WriteLine("Runtime logging will show the actual executed INSERT SQL.");
    Console.WriteLine();

    int affectedRows = context.SaveChanges();

    stopwatch.Stop();

    Console.WriteLine($"Affected Rows: {affectedRows}");
    Console.WriteLine($"Time Taken - GOOD: {stopwatch.ElapsedMilliseconds} ms");
    Console.WriteLine("Result: One SaveChanges() call was executed.");
    Console.WriteLine();

    return stopwatch.ElapsedMilliseconds;
}

/// <summary>
/// Demonstrates the best bulk insert approach using EFCore.BulkExtensions.
/// it is used for optimized bulk operations and is usually the fastest for ***large*** datasets.
/// the best for very large datasets is to use BulkInsertAsync() with a batch size, but for simplicity, this example uses BulkInsert().
/// </summary>
static long RunBestBulkInsertUsingBulkExtensions(AppDbContext context)
{
    Console.WriteLine("BEST BULK INSERT - EFCore.BulkExtensions");
    Console.WriteLine("----------------------------------------");
    Console.WriteLine();

    var stopwatch = Stopwatch.StartNew();

    var students = new List<Student>();

    for (int i = 1; i <= 10; i++)
    {
        students.Add(new Student
        {
            FirstName = "Bulk",
            LastName = $"Student{i}",
            Email = $"bulk{i}@test.com",
            Status = "Active",
            RegisteredAt = DateTime.Now
        });
    }

    Console.WriteLine("Students prepared in memory.");
    Console.WriteLine("BulkInsert() performs optimized database bulk operation.");
    Console.WriteLine("BulkInsert() does not use SaveChanges().");
    Console.WriteLine();

    context.BulkInsert(students);

    stopwatch.Stop();

    Console.WriteLine($"Inserted Rows: {students.Count}");
    Console.WriteLine($"Time Taken - BULK: {stopwatch.ElapsedMilliseconds} ms");
    Console.WriteLine("Result: Optimized bulk insert operation was executed.");
    Console.WriteLine();

    return stopwatch.ElapsedMilliseconds;
}

/// <summary>
/// Shows a simple performance comparison between the bad, good, and bulk approaches.
/// </summary>
static void ShowComparison(long badTime, long goodTime, long bulkTime)
{
    Console.WriteLine("COMPARISON");
    Console.WriteLine("----------");
    Console.WriteLine($"BAD  Time : {badTime} ms");
    Console.WriteLine($"GOOD Time : {goodTime} ms");
    Console.WriteLine($"BULK Time : {bulkTime} ms");
    Console.WriteLine();
    Console.WriteLine("Fewer SaveChanges() calls usually means better performance.");
    Console.WriteLine("BulkExtensions is usually best for large datasets.");
}

/// <summary>
/// Inserts a new student and returns the generated StudentId.
/// </summary>
static int InsertStudent(AppDbContext context)
{
    Console.WriteLine("INSERT EXAMPLE");
    Console.WriteLine("--------------");
    Console.WriteLine();

    // Create a new Student entity in memory
    var newStudent = new Student
    {
        FirstName = "Ali",
        LastName = "Hassan",
        Email = "ali.hassan@example.com",
        Status = "Active",
        RegisteredAt = DateTime.Now
    };

    // Add() tells EF Core to track this entity as Added
    context.Students.Add(newStudent);

    Console.WriteLine("Student added to Change Tracker as Added.");
    Console.WriteLine("INSERT does not support ToQueryString().");
    Console.WriteLine("Runtime logging will show the actual executed INSERT SQL.");
    Console.WriteLine();

    // Execute INSERT
    int affectedRows = context.SaveChanges();

    Console.WriteLine($"Affected Rows       : {affectedRows}");
    Console.WriteLine($"Generated Student ID: {newStudent.StudentId}");
    Console.WriteLine("Student inserted successfully.");
    Console.WriteLine();

    return newStudent.StudentId;
}

/// <summary>
/// Deletes a student by StudentId.
/// </summary>
static void DeleteStudent(AppDbContext context, int studentId)
{
    Console.WriteLine("DELETE EXAMPLE");
    Console.WriteLine("--------------");
    Console.WriteLine();

    // Build query first
    var query =
        context.Students
               .Where(s => s.StudentId == studentId);

    // Preview SELECT SQL before execution
    PreviewSQLUsingToQueryString(query.ToQueryString());

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for FirstOrDefault().
    var student = query.FirstOrDefault();

    if (student == null)
    {
        Console.WriteLine($"No student found with ID = {studentId}");
        return;
    }

    Console.WriteLine(
        $"Deleting Student: {student.FirstName} {student.LastName} (ID = {student.StudentId})");

    // Remove() tells EF Core to track this entity as Deleted
    context.Students.Remove(student);

    Console.WriteLine();
    Console.WriteLine("Student marked as Deleted in Change Tracker.");
    Console.WriteLine("DELETE does not support ToQueryString().");
    Console.WriteLine("Runtime logging will show the actual executed DELETE SQL.");
    Console.WriteLine();

    // Execute DELETE
    int affectedRows = context.SaveChanges();

    Console.WriteLine($"Affected Rows: {affectedRows}");
    Console.WriteLine("Student deleted successfully.");
    Console.WriteLine();
}

/// <summary>
/// Demonstrates bad and good update approaches in EF Core.
/// </summary>
static void UpdateStudent(AppDbContext context)
{
    ShowBadUpdateUsingAsNoTracking(context);

    PrintSeparator();

    ShowGoodUpdateUsingTrackedEntity(context);
}

/// <summary>
/// Demonstrates why AsNoTracking() should not be used when you want EF Core to track updates.
/// </summary>
static void ShowBadUpdateUsingAsNoTracking(AppDbContext context)
{
    Console.WriteLine("BAD APPROACH - Update Using AsNoTracking()");
    Console.WriteLine("------------------------------------------");
    Console.WriteLine();

    // Build query first
    var badQuery =
        context.Students
               .AsNoTracking()
               .Where(s => s.StudentId == 1);

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(badQuery.ToQueryString());

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for FirstOrDefault().
    var badStudent = badQuery.FirstOrDefault();

    if (badStudent == null)
    {
        Console.WriteLine("Student not found.");
        return;
    }

    Console.WriteLine($"Original Name: {badStudent.FirstName}");

    // Modify property in memory only
    badStudent.FirstName = "UpdatedName";

    Console.WriteLine($"Changed Name In Memory: {badStudent.FirstName}");

    // SaveChanges() will not update this entity because it is not tracked
    int affectedRows = context.SaveChanges();

    Console.WriteLine();
    Console.WriteLine($"Affected Rows: {affectedRows}");
    Console.WriteLine("Nothing was updated because the entity was loaded using AsNoTracking().");
    Console.WriteLine();
}

/// <summary>
/// Demonstrates the correct update approach using a tracked entity.
/// </summary>
static void ShowGoodUpdateUsingTrackedEntity(AppDbContext context)
{
    Console.WriteLine("GOOD APPROACH - Update Using Tracked Entity");
    Console.WriteLine("-------------------------------------------");
    Console.WriteLine();

    // Build query first
    var goodQuery =
        context.Students
               .Where(s => s.StudentId == 1);

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(goodQuery.ToQueryString());

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for FirstOrDefault().
    var student = goodQuery.FirstOrDefault();

    if (student == null)
    {
        Console.WriteLine("Student not found.");
        return;
    }

    Console.WriteLine($"Before Update: {student.FirstName}");

    // Modify property while entity is tracked by EF Core
    student.FirstName = "Ali Updated";
    student.LastName = "Updated";

    Console.WriteLine($"After Change In Memory: {student.FirstName}");

    // Save changes
    // Runtime logging shows the actual executed UPDATE SQL.
    int affectedRows = context.SaveChanges();

    Console.WriteLine();
    Console.WriteLine($"Affected Rows: {affectedRows}");
    Console.WriteLine("Changes saved to database.");
    Console.WriteLine();
}

/// <summary>
/// Demonstrates bad vs good pagination using Skip() and Take().
/// </summary>
static void ComparePagination(AppDbContext context)
{
    int pageNumber = 2;
    int pageSize = 5;

    ShowBadPaginationApproach(context, pageNumber, pageSize);

    PrintSeparator();

    ShowGoodPaginationApproach(context, pageNumber, pageSize);
}

/// <summary>
/// Demonstrates bad pagination by loading all rows first,
/// then applying pagination in memory.
/// </summary>
static void ShowBadPaginationApproach(AppDbContext context, int pageNumber, int pageSize)
{
    Console.WriteLine("BAD APPROACH - Load Everything, Then Paginate");
    Console.WriteLine("--------------------------------------------");
    Console.WriteLine();

    // Build query first
    var badQuery =
        context.Students;

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(badQuery.ToQueryString());

    // Execute query and load ALL students into memory
    var allStudents = badQuery.ToList();

    Console.WriteLine($"Total Loaded Rows: {allStudents.Count}");
    Console.WriteLine("All rows were loaded into memory.");
    Console.WriteLine();

    // Pagination happens in memory here, not in SQL Server
    var badPage =
        allStudents
            .OrderBy(s => s.StudentId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

    Console.WriteLine($"Page {pageNumber} Results - BAD:");
    Console.WriteLine("--------------------------");

    Console.WriteLine();
    foreach (var student in badPage)
    {
        Console.WriteLine(
            $"{student.StudentId} - {student.FirstName} {student.LastName}");
    }

    Console.WriteLine();
    Console.WriteLine(
        "Only a few records are displayed, but the entire table was loaded first.");
    Console.WriteLine();
}

/// <summary>
/// Demonstrates good pagination by applying OrderBy(), Skip(),
/// and Take() directly in the database query.
/// </summary>
static void ShowGoodPaginationApproach(AppDbContext context, int pageNumber, int pageSize)
{
    Console.WriteLine("GOOD APPROACH - Paginate In The Database");
    Console.WriteLine("----------------------------------------");
    Console.WriteLine();

    // Build query first
    var goodQuery =
        context.Students
               .OrderBy(s => s.StudentId)
               .Skip((pageNumber - 1) * pageSize)
               .Take(pageSize);

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(goodQuery.ToQueryString());

    // Execute query and load ONLY the required page
    var goodPage = goodQuery.ToList();

    Console.WriteLine($"Page {pageNumber} Results - GOOD:");
    Console.WriteLine("---------------------------");

    Console.WriteLine();
    foreach (var student in goodPage)
    {
        Console.WriteLine(
            $"{student.StudentId} - {student.FirstName} {student.LastName}");
    }

    Console.WriteLine();
    Console.WriteLine($"Loaded Rows: {goodPage.Count}");
    Console.WriteLine("Only the required page rows were loaded from the database.");
    Console.WriteLine();
}

/// <summary>
/// Shows courses priced above the average course price using a subquery.
/// </summary>
static void ShowExpensiveCourses(AppDbContext context)
{
    Console.WriteLine("Courses Priced Above Average");
    Console.WriteLine("----------------------------");
    Console.WriteLine();

    // Build query first
    var query =
        context.Courses
               .Where(c =>
                   c.Price >
                   context.Courses.Average(x => x.Price))
               .OrderBy(c => c.Price);

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(query.ToQueryString());

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Average().
    var courses = query.ToList();

    // Print readable output
    Console.WriteLine("\nExpensive Courses:");
    Console.WriteLine("------------------");


    Console.WriteLine();
    foreach (var course in courses)
    {
        Console.WriteLine(
            $"{course.Code} - {course.Title} - {course.Price}");
    }

    Console.WriteLine();
    Console.WriteLine($"Total Courses: {courses.Count}");
}

/// <summary>
/// Shows student enrollments by flattening Students -> Enrollments using SelectMany().
/// </summary>
static void ShowStudentEnrollments(AppDbContext context)
{
    Console.WriteLine("Student Enrollments Using SelectMany()");
    Console.WriteLine("--------------------------------------");
    Console.WriteLine();

    // Build query first
    var query =
        context.Students
               .SelectMany(
                   student => student.Enrollments,
                   (student, enrollment) => new
                   {
                       student.StudentId,
                       StudentName =
                           student.FirstName + " " + student.LastName,
                       enrollment.CourseId,
                       enrollment.Status
                   })
               .OrderBy(x => x.StudentId);

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(query.ToQueryString());

    // Execute query
    var report = query.ToList();

    Console.WriteLine("Student Course Registrations:");
    Console.WriteLine("-----------------------------");
    Console.WriteLine();

    foreach (var row in report)
    {
        Console.WriteLine(
            $"{row.StudentId} - {row.StudentName} - Course: {row.CourseId} - {row.Status}");
    }

    Console.WriteLine();
    Console.WriteLine($"Total Registrations: {report.Count}");
}

/// <summary>
/// Shows students with or without profiles using Left Join.
/// </summary>
static void ShowStudentsWithProfiles(AppDbContext context)
{
    Console.WriteLine("Students With Profiles - Left Join");
    Console.WriteLine("----------------------------------");
    Console.WriteLine();

    // Build query first
    var report =
        from s in context.Students
        join p in context.StudentProfiles
            on s.StudentId equals p.StudentId
            into profileGroup
        from p in profileGroup.DefaultIfEmpty()
        select new
        {
            s.StudentId,
            StudentName = s.FirstName + " " + s.LastName,
            City = p != null ? p.City : "No Profile",
            Country = p != null ? p.Country : "No Profile"
        };

    // Apply sorting
    var query =
        report.OrderBy(x => x.StudentId);

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(query.ToQueryString());

    // Execute query
    var result = query.ToList();

    // Print readable output
    Console.WriteLine("Student Report:");
    Console.WriteLine("---------------");

    Console.WriteLine();
    foreach (var row in result)
    {
        Console.WriteLine(
            $"{row.StudentId} - {row.StudentName} - {row.City} - {row.Country}");
    }

    Console.WriteLine();
    Console.WriteLine($"Total Students: {result.Count}");
}

/// <summary>
/// Shows a course report by joining Courses with Instructors.
/// </summary>
static void ShowCourseReport(AppDbContext context)
{
    Console.WriteLine("Course Report Using Join()");
    Console.WriteLine("--------------------------");
    Console.WriteLine();

    // Build query first
    var query =
        context.Courses
               .Join(
                   context.Instructors,
                   course => course.InstructorId,
                   instructor => instructor.InstructorId,
                   (course, instructor) => new
                   {
                       course.Title,
                       course.Code,
                       InstructorName =
                           instructor.FirstName + " " + instructor.LastName
                   })
               .OrderBy(x => x.Title);

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(query.ToQueryString());

    // Execute query
    var report = query.ToList();

    // Print readable output
    Console.WriteLine("Courses With Instructors:");
    Console.WriteLine("-------------------------");

    Console.WriteLine();
    foreach (var row in report)
    {
        Console.WriteLine(
            $"{row.Code} - {row.Title} - {row.InstructorName}");
    }

    Console.WriteLine();
    Console.WriteLine($"Total Courses: {report.Count}");
}

/// <summary>
/// Loads students with their enrollments and related courses.
/// </summary>
static void ShowStudentsWithEnrollmentsAndCourses(AppDbContext context)
{
    // Build query first
    var query = context.Students
        .Include(s => s.Enrollments)
            .ThenInclude(e => e.Course)
        .OrderBy(s => s.StudentId);

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(query.ToQueryString());

    // Execute query
    var students = query.ToList();

    Console.WriteLine("\nStudents With Enrollments and Courses:");
    Console.WriteLine("--------------------------------------");

    foreach (var student in students)
    {
        Console.WriteLine($"{student.StudentId} - {student.FirstName} {student.LastName}");

        foreach (var enrollment in student.Enrollments)
        {
            Console.WriteLine(
                $"   Course: {enrollment.Course.Title}, " +
                $"Status: {enrollment.Status}, " +
                $"Progress: {enrollment.ProgressPercent}%");
        }

        Console.WriteLine();
    }
}

/// <summary>
/// Compares bad vs good COUNT approach.
/// </summary>
static void CompareCount(AppDbContext context)
{
    Console.WriteLine("COUNT EXAMPLE");
    Console.WriteLine();

    Console.WriteLine("BAD WAY:");
    Console.WriteLine();

    // Build query first
    var badQuery =
        context.Students;

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(badQuery.ToQueryString());

    // Execute query and load all rows into memory
    var students = badQuery.ToList();

    // Count happens in memory after data is already loaded
    int badCount =
        students.Count(s => s.Status == "Active");

    Console.WriteLine($"Bad Count (calculated in memory): {badCount}");
    Console.WriteLine();

    Console.WriteLine("GOOD WAY:");
    Console.WriteLine();

    // Build query first
    var goodQuery =
        context.Students
               .Where(s => s.Status == "Active");

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(goodQuery.ToQueryString());

    // Execute COUNT in the database
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Count().
    int goodCount =
        goodQuery.Count();

    Console.WriteLine($"Good Count (calculated in database): {goodCount}");
    Console.WriteLine();
}


/// <summary>
/// Compares bad vs good AVERAGE approach.
/// </summary>
static void CompareAverage(AppDbContext context)
{
    Console.WriteLine("AVERAGE EXAMPLE");
    Console.WriteLine();

    Console.WriteLine("BAD WAY:");
    Console.WriteLine();

    // Build query first
    var badQuery =
        context.Enrollments;

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(badQuery.ToQueryString());

    // Execute query and load all rows into memory
    var enrollments = badQuery.ToList();

    // Average happens in memory after data is already loaded
    decimal badAverage =
        enrollments.Average(e => e.ProgressPercent);

    Console.WriteLine($"Bad Average (calculated in memory): {badAverage}");
    Console.WriteLine();

    Console.WriteLine("GOOD WAY:");
    Console.WriteLine();

    // Build query first
    var goodQuery =
        context.Enrollments
               .Select(e => e.ProgressPercent);

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(goodQuery.ToQueryString());

    // Execute AVERAGE in the database
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Average().
    decimal goodAverage =
        goodQuery.Average();

    Console.WriteLine($"Good Average (calculated in database): {goodAverage}");
    Console.WriteLine();
}


/// <summary>
/// Compares bad vs good SUM approach.
/// </summary>
static void CompareSum(AppDbContext context)
{
    Console.WriteLine("SUM EXAMPLE");
    Console.WriteLine();

    Console.WriteLine("BAD WAY:");
    Console.WriteLine();

    // Build query first
    var badQuery =
        context.Courses;

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(badQuery.ToQueryString());

    // Execute query and load all rows into memory
    var courses = badQuery.ToList();

    // Sum happens in memory after data is already loaded
    int badSum =
        courses.Sum(c => c.DurationHours);

    Console.WriteLine($"Bad Sum (calculated in memory): {badSum}");
    Console.WriteLine();

    Console.WriteLine("GOOD WAY:");
    Console.WriteLine();

    // Build query first
    var goodQuery =
        context.Courses
               .Select(c => c.DurationHours);

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(goodQuery.ToQueryString());

    // Execute SUM in the database
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Sum().
    int goodSum =
        goodQuery.Sum();

    Console.WriteLine($"Good Sum (calculated in database): {goodSum}");
    Console.WriteLine();
}


/// <summary>
/// Prints a separator between examples.
/// </summary>
static void PrintSeparator()
{
    Console.WriteLine(new string('-', 60));
    Console.WriteLine();
}

/// <summary>
/// Demonstrates Min() and Max() using TrainingCenterDB.
/// </summary>
static void ShowMinMax(AppDbContext context)
{
    Console.WriteLine("Min() and Max() Example");
    Console.WriteLine("-----------------------");
    Console.WriteLine();

    // --------------------------------------------------
    // Lowest Course Price
    // --------------------------------------------------

    // Build query first
    var coursePricesQuery =
        context.Courses
               .Select(c => c.Price);

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(coursePricesQuery.ToQueryString());

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Min().
    decimal lowestPrice =
        coursePricesQuery.Min();

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Max().
    decimal highestPrice =
        coursePricesQuery.Max();

    // --------------------------------------------------
    // Earliest Registration Date
    // --------------------------------------------------

    // Build query first
    var registrationDatesQuery =
        context.Students
               .Select(s => s.RegisteredAt);

    // Preview SQL query shape
    PreviewSQLUsingToQueryString(registrationDatesQuery.ToQueryString());

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Min().
    DateTime earliestRegistration =
        registrationDatesQuery.Min();

    // Print readable output
    Console.WriteLine($"Lowest Course Price     : {lowestPrice}");
    Console.WriteLine($"Highest Course Price    : {highestPrice}");
    Console.WriteLine($"Earliest Registration   : {earliestRegistration:d}");
    Console.WriteLine();
}

/// <summary>
/// Demonstrates Distinct() and GroupBy() reporting queries.
/// </summary>
static void ShowReports(AppDbContext context)
{
    ShowDistinctStudentStatuses(context);

    Console.WriteLine();

    ShowStudentsPerStatusReport(context);
}


/// <summary>
/// Shows unique student statuses using Distinct().
/// </summary>
static void ShowDistinctStudentStatuses(AppDbContext context)
{
    Console.WriteLine("Unique Student Statuses");
    Console.WriteLine("-----------------------");

    // Build query first
    var query =
        context.Students
               .Select(s => s.Status)
               .Distinct();

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(query.ToQueryString());

    // Execute query
    var statuses = query.ToList();

    Console.WriteLine();
    // Print readable output
    foreach (var status in statuses)
    {
        Console.WriteLine(status);
    }
}


/// <summary>
/// Shows number of students grouped by status.
/// </summary>
static void ShowStudentsPerStatusReport(AppDbContext context)
{
    Console.WriteLine("Students Per Status");
    Console.WriteLine("-------------------");

    // Build query first
    var query =
        context.Students
               .GroupBy(s => s.Status)
               .Select(g => new // Create a new object for each group
               {
                   Status = g.Key,
                   TotalStudents = g.Count()
               })
               .OrderBy(x => x.Status);
    /* 
    [
        { Status = "Active",   TotalStudents = 3 },
        { Status = "Inactive", TotalStudents = 2 }
    ]
     */

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(query.ToQueryString());

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Count().
    var report = query.ToList();

    Console.WriteLine();
    // Print readable output
    foreach (var row in report)
    {
        Console.WriteLine($"{row.Status} : {row.TotalStudents}");
    }
}

/// <summary>
/// Displays generated SQL before execution.
/// </summary>
static void PreviewSQLUsingToQueryString(string SQLString)
{
    Console.WriteLine("\nPreview SQL using ToQueryString():");
    Console.WriteLine("----------------------------------");
    Console.WriteLine(SQLString);
    Console.WriteLine();
}

/// <summary>
/// Shows statuses having more than 2 students.
/// </summary>
static void ShowStudentsPerStatusHaving(AppDbContext context)
{
    Console.WriteLine("Statuses With More Than 2 Students");
    Console.WriteLine("----------------------------------");

    // Build query first
    var query =
        context.Students
               .GroupBy(s => s.Status)
               .Where(g => g.Count() > 2)
               .Select(g => new
               {
                   Status = g.Key,
                   TotalStudents = g.Count()
               })
               .OrderBy(x => x.Status);
    /*
        ✅ General rule:
        ✔️ Where before "GroupBy"  → Convert to [Where]
        ✔️ Where after "GroupBy"  → mostly Convert to [Having]
    */

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(
        query.ToQueryString());

    // Execute query
    var report = query.ToList();

    Console.WriteLine();

    foreach (var row in report)
    {
        Console.WriteLine(
            $"{row.Status} : {row.TotalStudents}");
    }
}

/// <summary>
/// Compares N+1, Include(), and Projection approaches.
/// </summary>
static void CompareIncludeApproaches(AppDbContext context)
{
    ShowBadNPlusOneApproach(context);

    PrintSeparator();

    ShowBetterIncludeApproach(context);

    PrintSeparator();

    ShowBestProjectionApproach(context);
}

/// <summary>
/// Demonstrates the bad N+1 approach by loading students first,
/// then running one additional count query per student.
/// </summary>
static void ShowBadNPlusOneApproach(AppDbContext context)
{
    Console.WriteLine("BAD APPROACH - N+1 Problem");
    Console.WriteLine("--------------------------");
    Console.WriteLine();

    // Build query first
    var studentsQuery =
        context.Students;

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(studentsQuery.ToQueryString());

    // Execute first query: load all students
    var students = studentsQuery.ToList();

    Console.WriteLine();

    foreach (var student in students)
    {
        // Build query first for each student
        var enrollmentsQuery =
            context.Enrollments
                   .Where(e => e.StudentId == student.StudentId);

        // Preview SQL query shape
        PreviewSQLUsingToQueryString(enrollmentsQuery.ToQueryString());

        // Execute Count() for each student
        // ToQueryString previews query shape,
        // runtime logging shows actual executed SQL for Count().
        int enrollmentsCount =
            enrollmentsQuery.Count();

        Console.WriteLine(
            $"{student.FirstName} {student.LastName} - Enrollments: {enrollmentsCount}");
    }

    Console.WriteLine();
    Console.WriteLine("Problem: One query for students + one query per student.");
    Console.WriteLine();
}

/// <summary>
/// Demonstrates the better approach using Include() to load related enrollments.
/// </summary>
static void ShowBetterIncludeApproach(AppDbContext context)
{
    Console.WriteLine("BETTER APPROACH - Include()");
    Console.WriteLine("---------------------------");
    Console.WriteLine();

    // Build query first
    var includeQuery =
        context.Students
               .Include(s => s.Enrollments);

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(includeQuery.ToQueryString());

    // Execute query
    var studentsWithEnrollments = includeQuery.ToList();

    Console.WriteLine();
    foreach (var student in studentsWithEnrollments)
    {
        Console.WriteLine(
            $"{student.FirstName} {student.LastName} - {student.Enrollments.Count}");
    }

    Console.WriteLine();
    Console.WriteLine("Result: One query, but it loads full related enrollment data.");
    Console.WriteLine();
}


/// <summary>
/// Demonstrates the best approach using projection to retrieve only required data.
/// </summary>
static void ShowBestProjectionApproach(AppDbContext context)
{
    Console.WriteLine("BEST APPROACH - Projection");
    Console.WriteLine("--------------------------");
    Console.WriteLine();

    // Build query first
    var projectionQuery =
        context.Students
               .Select(s => new
               {
                   s.FirstName,
                   s.LastName,
                   EnrollmentsCount = s.Enrollments.Count()
               });

    // Preview SQL before execution
    PreviewSQLUsingToQueryString(projectionQuery.ToQueryString());

    // Execute query
    // ToQueryString previews query shape,
    // runtime logging shows actual executed SQL for Count().
    var result = projectionQuery.ToList();

    Console.WriteLine();
    foreach (var student in result)
    {
        Console.WriteLine(
            $"{student.FirstName} {student.LastName} - {student.EnrollmentsCount}");
    }

    Console.WriteLine();
    Console.WriteLine("Result: One query, minimal data, best performance.");
    Console.WriteLine();
}