// School Management System — original sample code by Ashish Kumar Singh.
// Written from scratch for demonstration; no copied code, no real student data.
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

// ---------- Models ----------
public class Teacher
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    [Required, StringLength(50)] public string Subject { get; set; } = "";
    [EmailAddress] public string? Email { get; set; }
    public string? Phone { get; set; }
}

public class SchoolClass
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string Name { get; set; } = "";      // e.g. "10"
    [Required, StringLength(5)] public string Section { get; set; } = "";    // e.g. "A"
    public int? ClassTeacherId { get; set; }
    public Teacher? ClassTeacher { get; set; }
    public List<Student> Students { get; set; } = new();
}

public class Student
{
    public int Id { get; set; }
    [Required, StringLength(100)] public string FullName { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public int ClassId { get; set; }
    public SchoolClass? Class { get; set; }
    public string? GuardianPhone { get; set; }
    public List<FeePayment> FeePayments { get; set; } = new();
}

public class FeePayment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    [Range(1, 1000000)] public decimal Amount { get; set; }
    public DateTime PaidOn { get; set; } = DateTime.UtcNow;
    [StringLength(20)] public string Mode { get; set; } = "Cash"; // Cash / UPI / Card
    [StringLength(30)] public string ReceiptNo { get; set; } = "";
}

// ---------- DbContext ----------
public class SchoolDbContext : DbContext
{
    public SchoolDbContext(DbContextOptions<SchoolDbContext> options) : base(options) { }
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<SchoolClass> Classes => Set<SchoolClass>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<FeePayment> FeePayments => Set<FeePayment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SchoolClass>()
            .HasIndex(c => new { c.Name, c.Section }).IsUnique();
        modelBuilder.Entity<FeePayment>()
            .HasIndex(f => f.ReceiptNo).IsUnique();
        modelBuilder.Entity<Student>()
            .HasIndex(s => s.ClassId);
    }
}

// ---------- DTOs ----------
public record StudentDto([Required, StringLength(100)] string FullName,
    DateTime DateOfBirth, int ClassId, string? GuardianPhone);
public record TeacherDto([Required, StringLength(100)] string FullName,
    [Required, StringLength(50)] string Subject, string? Email, string? Phone);
public record ClassDto([Required] string Name, [Required] string Section, int? ClassTeacherId);
public record FeePaymentDto(int StudentId, [Range(1, 1000000)] decimal Amount, string Mode);

// ---------- Students CRUD ----------
[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly SchoolDbContext _db;
    public StudentsController(SchoolDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? classId)
    {
        var query = _db.Students.AsNoTracking().AsQueryable();
        if (classId.HasValue) query = query.Where(s => s.ClassId == classId.Value);
        return Ok(await query.OrderBy(s => s.FullName).ToListAsync());
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var student = await _db.Students.FindAsync(id);
        return student is null ? NotFound() : Ok(student);
    }

    [HttpPost]
    public async Task<IActionResult> Create(StudentDto dto)
    {
        if (!await _db.Classes.AnyAsync(c => c.Id == dto.ClassId))
            return BadRequest("Class does not exist.");
        var student = new Student
        {
            FullName = dto.FullName.Trim(),
            DateOfBirth = dto.DateOfBirth,
            ClassId = dto.ClassId,
            GuardianPhone = dto.GuardianPhone
        };
        _db.Students.Add(student);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(GetById), new { id = student.Id }, student);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, StudentDto dto)
    {
        var student = await _db.Students.FindAsync(id);
        if (student is null) return NotFound();
        student.FullName = dto.FullName.Trim();
        student.DateOfBirth = dto.DateOfBirth;
        student.ClassId = dto.ClassId;
        student.GuardianPhone = dto.GuardianPhone;
        await _db.SaveChangesAsync();
        return Ok(student);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await _db.Students.FindAsync(id);
        if (student is null) return NotFound();
        _db.Students.Remove(student);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

// ---------- Teachers & Classes ----------
[ApiController]
[Route("api/teachers")]
public class TeachersController : ControllerBase
{
    private readonly SchoolDbContext _db;
    public TeachersController(SchoolDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Teachers.AsNoTracking().OrderBy(t => t.FullName).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(TeacherDto dto)
    {
        var teacher = new Teacher
        {
            FullName = dto.FullName.Trim(), Subject = dto.Subject.Trim(),
            Email = dto.Email, Phone = dto.Phone
        };
        _db.Teachers.Add(teacher);
        await _db.SaveChangesAsync();
        return Ok(teacher);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var teacher = await _db.Teachers.FindAsync(id);
        if (teacher is null) return NotFound();
        _db.Teachers.Remove(teacher);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}

[ApiController]
[Route("api/classes")]
public class ClassesController : ControllerBase
{
    private readonly SchoolDbContext _db;
    public ClassesController(SchoolDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> GetAll() =>
        Ok(await _db.Classes.AsNoTracking()
            .Select(c => new { c.Id, c.Name, c.Section, c.ClassTeacherId,
                StudentCount = c.Students.Count })
            .ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Create(ClassDto dto)
    {
        var schoolClass = new SchoolClass
        {
            Name = dto.Name.Trim(), Section = dto.Section.Trim().ToUpperInvariant(),
            ClassTeacherId = dto.ClassTeacherId
        };
        _db.Classes.Add(schoolClass);
        await _db.SaveChangesAsync();
        return Ok(schoolClass);
    }
}

// ---------- Fees ----------
[ApiController]
[Route("api/fees")]
public class FeesController : ControllerBase
{
    private readonly SchoolDbContext _db;
    public FeesController(SchoolDbContext db) => _db = db;

    [HttpPost]
    public async Task<IActionResult> RecordPayment(FeePaymentDto dto)
    {
        if (!await _db.Students.AnyAsync(s => s.Id == dto.StudentId))
            return NotFound("Student not found.");

        var payment = new FeePayment
        {
            StudentId = dto.StudentId,
            Amount = dto.Amount,
            PaidOn = DateTime.UtcNow,
            Mode = dto.Mode,
            ReceiptNo = $"RCPT-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid():N}"[..24]
        };
        _db.FeePayments.Add(payment);
        await _db.SaveChangesAsync();
        return Ok(payment);
    }

    // Pending dues = expected annual fee minus total paid (sample rule)
    [HttpGet("pending/{studentId:int}")]
    public async Task<IActionResult> Pending(int studentId,
        [FromQuery] decimal annualFee = 30000)
    {
        if (!await _db.Students.AnyAsync(s => s.Id == studentId))
            return NotFound("Student not found.");
        var paid = await _db.FeePayments
            .Where(f => f.StudentId == studentId)
            .SumAsync(f => (decimal?)f.Amount) ?? 0;
        return Ok(new { studentId, annualFee, paid, pending = annualFee - paid });
    }

    [HttpGet("monthly-summary")]
    public async Task<IActionResult> MonthlySummary()
    {
        var summary = await _db.FeePayments.AsNoTracking()
            .GroupBy(f => new { f.PaidOn.Year, f.PaidOn.Month })
            .Select(g => new { g.Key.Year, g.Key.Month,
                Payments = g.Count(), Total = g.Sum(f => f.Amount) })
            .OrderByDescending(x => x.Year).ThenByDescending(x => x.Month)
            .ToListAsync();
        return Ok(summary);
    }
}
