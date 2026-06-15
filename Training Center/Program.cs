using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TrainingCenter.Data;
using Microsoft.Extensions.Logging; 

// ========================================================
// Build configuration so the console app can read
// appsettings.json from the output folder
// ========================================================
IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(Directory.GetCurrentDirectory())              // Current output folder
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true) // Load appsettings.json
    .Build();

// ========================================================
// Read the connection string from appsettings.json
// ========================================================
string? connectionString = configuration.GetConnectionString("DefaultConnection");

// Validate that the connection string exists
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.WriteLine("Connection string 'DefaultConnection' was not found.");
    return;
}

// ========================================================
// Build DbContextOptions manually for AppDbContext
// ========================================================
var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlServer(connectionString)
    .LogTo(Console.WriteLine, LogLevel.Information)
    .EnableSensitiveDataLogging()
    .Options;

// ========================================================
// Create AppDbContext manually
// ========================================================
using var context = new AppDbContext(options);

// ========================================================
// Check whether the database connection works
// ========================================================
bool canConnect = context.Database.CanConnect();

if (!canConnect)
{
    Console.WriteLine("Could not connect to TrainingCenterDB.");
    return;
}

var students = context.Students
    .Where(s => s.Email.StartsWith("W") || s.FirstName.StartsWith("A"))
    .OrderByDescending(s => s.StudentId)
    .Select(s => new { s.FirstName, s.LastName })
    .ToList();

if (students.Count == 0)
{
    Console.WriteLine("No students found with the specified criteria.");
    return;
}

foreach (var student in students)
{
    Console.WriteLine($"Student: {student.FirstName} {student.LastName}");
}

bool anystudents = context.Students.Any(s => s.Status == "Active");

if (anystudents)
    Console.WriteLine("active students");
else
    Console.WriteLine("no Active students");
return;