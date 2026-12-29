-- School Management System — SQL Server schema
-- Original sample by Ashish Kumar Singh. Generic sample data only;
-- no real student, teacher or client information.

CREATE TABLE dbo.Teachers (
    Id       INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Subject  NVARCHAR(50)  NOT NULL,
    Email    NVARCHAR(150) NULL,
    Phone    NVARCHAR(20)  NULL
);

CREATE TABLE dbo.Classes (
    Id             INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Name           NVARCHAR(20) NOT NULL,   -- e.g. '10'
    Section        NVARCHAR(5)  NOT NULL,   -- e.g. 'A'
    ClassTeacherId INT NULL REFERENCES dbo.Teachers(Id),
    CONSTRAINT UQ_Classes_Name_Section UNIQUE (Name, Section)
);

CREATE TABLE dbo.Students (
    Id            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    FullName      NVARCHAR(100) NOT NULL,
    DateOfBirth   DATE NOT NULL,
    ClassId       INT NOT NULL REFERENCES dbo.Classes(Id),
    GuardianPhone NVARCHAR(20) NULL
);
CREATE INDEX IX_Students_ClassId ON dbo.Students (ClassId);

CREATE TABLE dbo.FeePayments (
    Id        INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    StudentId INT NOT NULL REFERENCES dbo.Students(Id),
    Amount    DECIMAL(10,2) NOT NULL CHECK (Amount > 0),
    PaidOn    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Mode      NVARCHAR(20) NOT NULL DEFAULT 'Cash',
    ReceiptNo NVARCHAR(30) NOT NULL,
    CONSTRAINT UQ_FeePayments_ReceiptNo UNIQUE (ReceiptNo)
);
CREATE INDEX IX_FeePayments_StudentId ON dbo.FeePayments (StudentId);
CREATE INDEX IX_FeePayments_PaidOn ON dbo.FeePayments (PaidOn);

-- Sample data (fictional)
INSERT INTO dbo.Teachers (FullName, Subject) VALUES
    ('Sample Teacher One', 'Mathematics'),
    ('Sample Teacher Two', 'Science');

INSERT INTO dbo.Classes (Name, Section, ClassTeacherId) VALUES ('10', 'A', 1), ('9', 'B', 2);

INSERT INTO dbo.Students (FullName, DateOfBirth, ClassId) VALUES
    ('Sample Student One', '2010-05-14', 1),
    ('Sample Student Two', '2011-09-02', 2);

-- Students with their class and class teacher
SELECT s.FullName AS Student, c.Name + '-' + c.Section AS Class,
       t.FullName AS ClassTeacher
FROM dbo.Students s
JOIN dbo.Classes c ON c.Id = s.ClassId
LEFT JOIN dbo.Teachers t ON t.Id = c.ClassTeacherId
ORDER BY c.Name, c.Section, s.FullName;

-- Pending fees per student (annual fee passed as a parameter)
DECLARE @AnnualFee DECIMAL(10,2) = 30000;
SELECT s.Id, s.FullName,
       @AnnualFee AS AnnualFee,
       ISNULL(SUM(f.Amount), 0) AS Paid,
       @AnnualFee - ISNULL(SUM(f.Amount), 0) AS Pending
FROM dbo.Students s
LEFT JOIN dbo.FeePayments f ON f.StudentId = s.Id
GROUP BY s.Id, s.FullName
ORDER BY Pending DESC;

-- Monthly fee collection summary
SELECT YEAR(PaidOn) AS [Year], MONTH(PaidOn) AS [Month],
       COUNT(*) AS Payments, SUM(Amount) AS TotalCollected
FROM dbo.FeePayments
GROUP BY YEAR(PaidOn), MONTH(PaidOn)
ORDER BY [Year] DESC, [Month] DESC;
