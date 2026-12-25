-- Create the pharmacy database if it does not exist.
IF DB_ID(N'PharmacyManagement') IS NULL
    CREATE DATABASE PharmacyManagement;
GO

-- Select the pharmacy database.
USE PharmacyManagement;
GO

-- Stop setup if the wrong database is selected.
IF DB_NAME() <> N'PharmacyManagement'
    THROW 50001, 'Select PharmacyManagement before running setup.', 1;

SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Store user accounts and roles.
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
    CREATE TABLE dbo.Users (
        userKey INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        staffId NVARCHAR(32) NOT NULL UNIQUE,
        staffName NVARCHAR(100) NOT NULL,
        passwordHash NVARCHAR(200) NOT NULL,
        mobile NVARCHAR(32) NOT NULL DEFAULT N'',
        type NVARCHAR(32) NOT NULL,
        gender NVARCHAR(16) NOT NULL DEFAULT N''
    );

-- Store medicine prices and stock levels for each shop.
IF OBJECT_ID(N'dbo.Medicines', N'U') IS NULL
    CREATE TABLE dbo.Medicines (
        medicineKey INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        medicineId NVARCHAR(32) NOT NULL UNIQUE,
        medicineName NVARCHAR(100) NOT NULL,
        pricePerPiece DECIMAL(18,2) NOT NULL,
        ownerId NVARCHAR(32) NULL,
        category NVARCHAR(50) NOT NULL DEFAULT N'General',
        stock INT NOT NULL DEFAULT 0 CHECK (stock >= 0),
        minimumStock INT NOT NULL DEFAULT 5 CHECK (minimumStock >= 0),
        archived BIT NOT NULL DEFAULT 0,
        revision ROWVERSION,
        FOREIGN KEY (ownerId) REFERENCES dbo.Users(staffId)
    );

-- Record customer orders and sales totals.
IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL
    CREATE TABLE dbo.Orders (
        orderKey INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        orderId NVARCHAR(32) NOT NULL UNIQUE,
        staffId NVARCHAR(32) NOT NULL,
        staffName NVARCHAR(100) NOT NULL,
        sales DECIMAL(18,2) NOT NULL,
        ownerId NVARCHAR(32) NULL,
        placedUtc DATETIME2(0) NULL,
        FOREIGN KEY (staffId) REFERENCES dbo.Users(staffId),
        FOREIGN KEY (ownerId) REFERENCES dbo.Users(staffId)
    );

-- Store the quantity and price of each medicine in an order.
IF OBJECT_ID(N'dbo.OrderDetails', N'U') IS NULL
    CREATE TABLE dbo.OrderDetails (
        detailKey INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        orderId NVARCHAR(32) NOT NULL,
        medicineId NVARCHAR(32) NOT NULL,
        quantity INT NOT NULL CHECK (quantity > 0),
        unitPrice DECIMAL(18,2) NULL,
        medicineName NVARCHAR(100) NULL,
        UNIQUE (orderId, medicineId),
        FOREIGN KEY (orderId) REFERENCES dbo.Orders(orderId),
        FOREIGN KEY (medicineId) REFERENCES dbo.Medicines(medicineId)
    );

-- Store customer ratings and reviews for medicines.
IF OBJECT_ID(N'dbo.Reviews', N'U') IS NULL
    CREATE TABLE dbo.Reviews (
        reviewId INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        staffId NVARCHAR(32) NOT NULL,
        medicineId NVARCHAR(32) NOT NULL,
        rating TINYINT NOT NULL CHECK (rating BETWEEN 1 AND 5),
        reviewText NVARCHAR(500) NOT NULL CHECK (LEN(LTRIM(RTRIM(reviewText))) > 0),
        createdUtc DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
        UNIQUE (staffId, medicineId),
        FOREIGN KEY (staffId) REFERENCES dbo.Users(staffId),
        FOREIGN KEY (medicineId) REFERENCES dbo.Medicines(medicineId)
    );

-- Add one Super Admin, two shop owners and three customers.
INSERT INTO dbo.Users (staffId, staffName, type, passwordHash)
SELECT s.id, s.displayName, s.roleName, s.hashValue
FROM (VALUES
    (N'super', N'Super Admin', N'Super Admin', N'x99w9MAdAzxddNlPEOWbuQ==:/n79P7JaEfrrNLJtKC7pT0B67tX2YjOHOTnKMDa3TII='),
    (N'admin1', N'Central Pharmacy', N'Admin', N'7aw6mlSRMUVjJJj7vBNjJA==:XT+XCTPLzPSGBWL71vYSOoXrRaKcl2/YnsFY3+m1nfE='),
    (N'admin2', N'Lake Pharmacy', N'Admin', N'zeStd7jijtV1okRh/B/MwQ==:g3WyZp24voLWZJpqIfclJ54sfqSUqMrPGLVTW2f+zFg='),
    (N'customer', N'Sample Buyer A', N'Customer', N'zHLo0MM58rWP+2R5Xb3AYw==:NnCETDGCxSj/kS960OMTYLEWPdbtdVNKO0ifM7ynCzA='),
    (N'customer2', N'Sample Buyer B', N'Customer', N'DJ0eWYg8sDJgnOKW3Wrc7A==:Nhztleoc9HN8raorcUuEHxPDPP5gfNeLArijXEtfg0k='),
    (N'customer3', N'Sample Buyer C', N'Customer', N'oj11J5EoIdC4ZlgZz3eHcQ==:NWv5lYKvdOEfFSgMoLCUSkpWl2T8SE7OUWZGPnVBNFg=')
) s(id, displayName, roleName, hashValue)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users u WHERE u.staffId=s.id);

-- Add sample medicines for both shops.
INSERT INTO dbo.Medicines (medicineId, medicineName, ownerId, category, pricePerPiece, stock, minimumStock)
SELECT s.id, s.title, s.owner, s.category, s.price, s.balance, s.minimum
FROM (VALUES
    ('DEMO-M01', 'Napa', 'admin1', 'Tablets',10.25,4,5),
    ('DEMO-M02', 'Fexo 120', 'admin1', 'Tablets',35.00,18,5),
    ('DEMO-M03', 'Afrin', 'admin2', 'Nasal Spray',12.50,9,3),
    ('DEMO-M04', 'Cetirizine', 'admin1', 'Tablets', 3.00, 40, 10),
    ('DEMO-M05', 'Omeprazole', 'admin1', 'Capsules', 5.00, 25, 8),
    ('DEMO-M06', 'Loratadine', 'admin1', 'Syrup', 75.00, 12, 4),
    ('DEMO-M07', 'Ibuprofen', 'admin2', 'Tablets', 4.00, 30, 10),
    ('DEMO-M08', 'Clotrimazole', 'admin2', 'Cream', 60.00, 15, 5),
    ('DEMO-M09', 'Saline Nasal Spray', 'admin2', 'Nasal Spray', 55.00, 10, 3)
) s(id, title, owner, category, price, balance, minimum)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Medicines m WHERE m.medicineId=s.id);

-- Add three sample orders.
INSERT INTO dbo.Orders (orderId, staffId, staffName, ownerId, sales, placedUtc)
SELECT s.id, u.staffId, u.staffName, s.owner, s.total, CONVERT(DATETIME2(0), s.timeUtc,126)
FROM (VALUES
    ('DEMO-O01', 'customer', 'admin1',55.50, '2026-12-01T08:10:00'),
    ('DEMO-O02', 'customer2', 'admin1',35.00, '2026-12-02T09:20:00'),
    ('DEMO-O03', 'customer3', 'admin2',37.50, '2026-12-03T10:30:00')
) s(id, buyer, owner, total, timeUtc)
JOIN dbo.Users u ON u.staffId=s.buyer
WHERE NOT EXISTS (SELECT 1 FROM dbo.Orders o WHERE o.orderId=s.id);

-- Add the medicines purchased in each sample order.
INSERT INTO dbo.OrderDetails (orderId, medicineId, quantity, unitPrice, medicineName)
SELECT s.ord, s.med, s.qty, s.price, s.title
FROM (VALUES
    ('DEMO-O01', 'DEMO-M01',2,10.25, 'Napa'),
    ('DEMO-O01', 'DEMO-M02',1,35.00, 'Fexo 120'),
    ('DEMO-O02', 'DEMO-M02',1,35.00, 'Fexo 120'),
    ('DEMO-O03', 'DEMO-M03',3,12.50, 'Afrin')
) s(ord, med, qty, price, title)
WHERE NOT EXISTS (SELECT 1 FROM dbo.OrderDetails d WHERE d.orderId=s.ord AND d.medicineId=s.med);

-- Add sample customer reviews.
INSERT INTO dbo.Reviews (staffId, medicineId, rating, reviewText)
SELECT s.buyer, s.med, s.stars, s.feedback
FROM (VALUES
    ('customer', 'DEMO-M01',5, N'Clear packaging and label.'),
    ('customer2', 'DEMO-M02',4, N'The bottle arrived sealed.'),
    ('customer3', 'DEMO-M03',5, N'Quick pickup at the shop.')
) s(buyer, med, stars, feedback)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Reviews r WHERE r.staffId=s.buyer AND r.medicineId=s.med);

COMMIT TRANSACTION;
GO

-- Show the invoice items and line totals for a sample order.
SELECT o.orderId, o.staffName, d.medicineName, d.quantity, d.unitPrice, d.quantity*d.unitPrice AS lineTotal
FROM dbo.Orders o JOIN dbo.OrderDetails d ON d.orderId=o.orderId
WHERE o.orderId=N'DEMO-O01';

-- Show sales totals and average order values for shops with at least two orders.
SELECT ownerId, COUNT(*) AS orderCount, SUM(sales) AS revenue,
       CAST(AVG(sales) AS DECIMAL(18,2)) AS averageOrder
FROM dbo.Orders
WHERE ownerId IS NOT NULL
GROUP BY ownerId
HAVING COUNT(*) >= 2;

-- Show the number of reviews and average rating for each reviewed medicine.
SELECT m.medicineId, m.medicineName, COUNT(*) AS reviewCount,
       AVG(CAST(r.rating AS DECIMAL(4,2))) AS averageRating
FROM dbo.Medicines m JOIN dbo.Reviews r ON r.medicineId=m.medicineId
GROUP BY m.medicineId, m.medicineName;

-- List active medicines below their minimum stock level.
SELECT ownerId, medicineName, stock, minimumStock
FROM dbo.Medicines WHERE archived=0 AND stock<minimumStock;
GO
