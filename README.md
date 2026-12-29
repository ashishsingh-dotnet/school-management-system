# School Management System

An original sample project by **Ashish Kumar Singh** showing a school management system built with **ASP.NET Core** and **SQL Server** — CRUD for **students, teachers, classes and fees**.

> All code in this repository was written from scratch for this sample. It does not copy any other project's code, and it contains no confidential, client or real student data — only generic sample records.

## Features

- **Students** — add, list, search by class, update and delete student records
- **Teachers** — manage teacher profiles and subject allocation
- **Classes** — create classes/sections and assign a class teacher
- **Fees** — record fee payments, check pending dues per student, monthly collection summary
- Model validation, async EF Core queries and proper `404` handling
- SQL schema with primary/foreign keys, unique constraints and indexes

## Tech stack

C# · ASP.NET Core Web API · Entity Framework Core · SQL Server (T-SQL) · Swagger/OpenAPI

## Repository contents

| File | Description |
|---|---|
| [`SchoolManagement.cs`](./SchoolManagement.cs) | Models, DbContext and CRUD controllers (students, teachers, classes, fees) |
| [`school-schema.sql`](./school-schema.sql) | SQL Server schema, indexes and sample queries |

## Database design

```text
Classes (Id, Name, Section, ClassTeacherId -> Teachers.Id)
Teachers (Id, FullName, Subject, Email, Phone)
Students (Id, FullName, DateOfBirth, ClassId -> Classes.Id, GuardianPhone)
FeePayments (Id, StudentId -> Students.Id, Amount, PaidOn, Mode, ReceiptNo)
```

## Run locally

```bash
dotnet new webapi -n SchoolApi
cd SchoolApi
dotnet add package Microsoft.EntityFrameworkCore.SqlServer
# Add SchoolManagement.cs, set the connection string, then:
dotnet ef migrations add Init
dotnet ef database update
dotnet run
# Open https://localhost:<port>/swagger
```

## Example endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/api/students?classId=1` | List students (optionally by class) |
| POST | `/api/students` | Add a student |
| PUT | `/api/students/{id}` | Update a student |
| DELETE | `/api/students/{id}` | Delete a student |
| GET | `/api/teachers` | List teachers |
| POST | `/api/classes` | Create a class/section |
| POST | `/api/fees` | Record a fee payment |
| GET | `/api/fees/pending/{studentId}` | Pending dues for a student |

## Example: recording a fee payment

```csharp
[HttpPost]
public async Task<IActionResult> RecordPayment(FeePaymentDto dto)
{
    var studentExists = await _db.Students.AnyAsync(s => s.Id == dto.StudentId);
    if (!studentExists) return NotFound("Student not found.");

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
```

## Author

Ashish Kumar Singh — .NET & React Developer, Greater Noida, India.
GitHub: [@ashishsingh-dotnet](https://github.com/ashishsingh-dotnet)
