using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace WFAPharmacyManagement
{
    // Each dashboard owns one session. Scope comes from the authenticated row, never a grid filter.
    internal sealed class Shop
    {
        internal readonly string Id, Role;
        internal bool Super { get { return Role == "Super Admin"; } }
        internal bool Customer { get { return Role == "Customer"; } }
        internal Shop(DataRow user)
        {
            Id = (string)user["staffId"];
            Role = (string)user["type"];
            if (!Customer && !Super && Role != "Admin") throw new UnauthorizedAccessException();
        }

        private DataTable Run(string sql, params object[] args)
        {
            using (var db = new SqlConnection(DataAccess.ConnectionString))
            {
                db.Open();
                return Query(db, null, sql, args);
            }
        }

        private DataTable Query(SqlConnection db, SqlTransaction tx, string sql, params object[] args)
        {
            using (var cmd = new SqlCommand(@"SET NOCOUNT ON;
                IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE staffId=@me AND type=@role)
                    THROW 50010, 'Account changed. Please sign in again.', 1;
                " + sql, db, tx))
            {
                cmd.Parameters.AddWithValue("@me", Id);
                cmd.Parameters.AddWithValue("@role", Role);
                for (int i = 0; i < args.Length; i++)
                    cmd.Parameters.AddWithValue("@p" + i, args[i]);
                var result = new DataTable();
                using (var reader = cmd.ExecuteReader()) result.Load(reader);
                return result;
            }
        }

        internal DataTable Catalogue()
        {
            return Run(@"SELECT medicineId AS ID, medicineName AS Medicine, category AS Category,
                ownerId AS Shop, pricePerPiece AS Price, stock AS Stock, minimumStock AS Minimum,
                revision AS Revision FROM dbo.Medicines
                WHERE archived=0 AND (@role='Super Admin' OR (@role='Admin' AND ownerId=@me)
                OR (@role='Customer' AND ownerId IS NOT NULL)) ORDER BY medicineName,ownerId");
        }

        internal DataTable Owners()
        {
            if (!Super) throw new UnauthorizedAccessException();
            return Run("SELECT staffId FROM dbo.Users WHERE type='Admin' ORDER BY staffId");
        }

        internal void SaveProduct(DataRow original, string owner, string name, string category,
                                  decimal price, int stock, int minimum)
        {
            if (Customer || (!Super && owner != Id)) throw new UnauthorizedAccessException();
            if (string.IsNullOrWhiteSpace(name) || name.Length > 100 || string.IsNullOrWhiteSpace(category)
                || category.Length > 50 || price <= 0 || price > 99999999 || decimal.Round(price,2) != price
                || stock < 0 || minimum < 0 || string.IsNullOrEmpty(owner))
                throw new InvalidOperationException("Check the shop, medicine, category, price and stock.");
            const string check = @"IF NOT EXISTS(SELECT 1 FROM dbo.Users WHERE staffId=@p0 AND type='Admin')
                THROW 50011, 'Choose an active Admin as shop owner.', 1; ";
            if (original == null)
                Run(check + @"INSERT dbo.Medicines(medicineId,ownerId,medicineName,category,pricePerPiece,stock,minimumStock)
                    VALUES(@p6,@p0,@p1,@p2,@p3,@p4,@p5); SELECT 1 AS Saved",
                    owner,name,category,price,stock,minimum,NewId("M"));
            else
                Run(check + @"UPDATE dbo.Medicines SET ownerId=@p0,medicineName=@p1,category=@p2,
                    pricePerPiece=@p3,stock=@p4,minimumStock=@p5
                    WHERE medicineId=@p6 AND revision=@p7 AND archived=0
                    AND (ownerId=@me OR @role='Super Admin');
                    IF @@ROWCOUNT<>1 THROW 50012, 'Record changed. Refresh and try again.', 1;
                    SELECT 1 AS Saved",owner,name,category,price,stock,minimum,original["ID"],original["Revision"]);
        }

        internal void Archive(DataRow row)
        {
            if (Customer) throw new UnauthorizedAccessException();
            Run(@"UPDATE dbo.Medicines SET archived=1 WHERE medicineId=@p0 AND revision=@p1
                AND (ownerId=@me OR @role='Super Admin');
                IF @@ROWCOUNT<>1 THROW 50012, 'Record changed. Refresh and try again.', 1;
                SELECT 1 AS Saved", row["ID"], row["Revision"]);
        }

        private static string NewId(string prefix)
        {
            return prefix + Guid.NewGuid().ToString("N").Substring(0,12).ToUpperInvariant();
        }

        internal string Checkout(DataTable lines, out List<string> warnings)
        {
            if (!Customer) throw new UnauthorizedAccessException();
            if (lines.Rows.Count == 0) throw new InvalidOperationException("Your cart is empty.");
            string owner = (string)lines.Rows[0]["Shop"];
            string order = NewId("O");
            warnings = new List<string>();
            using (var db = new SqlConnection(DataAccess.ConnectionString))
            {
                db.Open();
                using (var tx = db.BeginTransaction())
                {
                    // Disposing an uncommitted transaction rolls back every line, including the stock changes.
                    Query(db, tx, @"INSERT dbo.Orders(orderId,staffId,staffName,sales,ownerId,placedUtc)
                        SELECT @p0,@me,staffName,0,@p1,SYSUTCDATETIME() FROM dbo.Users WHERE staffId=@me;
                        SELECT 1 AS Created", order, owner);
                    foreach (DataRow line in lines.Select("", "ID ASC"))
                    {
                        int qty = (int)line["Quantity"];
                        if (qty <= 0 || (string)line["Shop"] != owner)
                            throw new InvalidOperationException("Use positive quantities and one shop per order.");
                        var item = Query(db, tx, @"UPDATE dbo.Medicines SET stock=stock-@p0
                            OUTPUT inserted.medicineName AS Medicine,inserted.stock AS Stock,inserted.minimumStock AS Minimum
                            WHERE medicineId=@p1 AND ownerId=@p2 AND stock>=@p0 AND archived=0
                            AND pricePerPiece=@p3 AND medicineName=@p4",
                            qty,line["ID"],owner,line["Price"],line["Medicine"]);
                        if (item.Rows.Count != 1)
                            throw new InvalidOperationException("Stock or product changed. Refresh and re-add " + line["Medicine"] + ".");
                        DataRow sold = item.Rows[0];
                        if ((int)sold["Stock"] < (int)sold["Minimum"])
                            warnings.Add(sold["Medicine"] + " (" + sold["Stock"] + " left)");
                        Query(db, tx, @"INSERT dbo.OrderDetails(orderId,medicineId,quantity,unitPrice,medicineName)
                            SELECT @p0,medicineId,@p1,pricePerPiece,medicineName FROM dbo.Medicines WHERE medicineId=@p2;
                            SELECT 1 AS Saved", order,qty,line["ID"]);
                    }
                    Query(db, tx, @"UPDATE dbo.Orders SET sales=(SELECT SUM(quantity*unitPrice)
                        FROM dbo.OrderDetails WHERE orderId=@p0) WHERE orderId=@p0; SELECT 1 AS Saved",order);
                    tx.Commit();
                }
            }
            return order;
        }

        private const string Scope = @" (@role='Super Admin' OR (@role='Admin' AND o.ownerId=@me)
            OR (@role='Customer' AND o.staffId=@me)) ";

        internal DataTable Orders(string search)
        {
            return Run(@"SELECT o.orderId AS [Order ID], o.ownerId AS Shop, o.staffName AS Customer,
                o.sales AS Total, o.placedUtc AS [Date UTC] FROM dbo.Orders o WHERE " + Scope +
                @" AND (@p0=N'' OR CHARINDEX(@p0,o.staffName)>0 OR CHARINDEX(@p0,o.orderId)>0)
                ORDER BY o.placedUtc DESC,o.orderId DESC",search.Trim());
        }

        internal DataTable Report()
        {
            if (Customer) throw new UnauthorizedAccessException();
            return Run(@"SELECT o.ownerId AS Shop, COUNT(*) AS Orders, SUM(o.sales) AS Revenue,
                CAST(AVG(o.sales) AS decimal(18,2)) AS [Average order]
                FROM dbo.Orders o WHERE " + Scope + " GROUP BY o.ownerId ORDER BY o.ownerId");
        }

        internal DataTable Invoice(string order)
        {
            return Run(@"SELECT o.orderId,o.staffName,o.ownerId,o.placedUtc,o.sales,
                d.medicineName,d.quantity,d.unitPrice FROM dbo.Orders o
                JOIN dbo.OrderDetails d ON o.orderId=d.orderId WHERE " + Scope +
                " AND o.orderId=@p0 AND d.unitPrice IS NOT NULL ORDER BY d.medicineId",order);
        }

        internal DataTable PurchasedItems(string orderId)
        {
            if (!Customer) throw new UnauthorizedAccessException();
            return Run(@"SELECT d.medicineId AS ID, COALESCE(d.medicineName,m.medicineName)
                         + N'  /  ' + d.medicineId AS Item
                         FROM dbo.OrderDetails d JOIN dbo.Orders o ON o.orderId=d.orderId
                         JOIN dbo.Medicines m ON m.medicineId=d.medicineId
                         WHERE o.staffId=@me AND o.orderId=@p0 ORDER BY Item",orderId);
        }

        internal bool Bought(string medicineId)
        {
            if (!Customer) return false;

            string sql = @"SELECT TOP 1 o.orderId
                           FROM dbo.Orders o
                           JOIN dbo.OrderDetails d ON o.orderId = d.orderId
                           WHERE o.staffId = @me AND d.medicineId = @p0";

            return Run(sql, medicineId).Rows.Count > 0;
        }

        internal DataTable Feedback(string medicineId)
        {
            string sql = @"SELECT CASE WHEN r.staffId = @me THEN 'You' ELSE 'Customer' END AS Reviewer,
                                  r.rating AS Rating, r.reviewText AS Review, r.createdUtc AS Posted
                           FROM dbo.Reviews r
                           JOIN dbo.Medicines m ON m.medicineId = r.medicineId
                           WHERE r.medicineId = @p0";

            // Shop owners can only see reviews for their own medicines.
            if (Role == "Admin")
            {
                sql += " AND m.ownerId = @me";
            }

            sql += " ORDER BY r.createdUtc DESC, r.reviewId DESC";

            return Run(sql, medicineId);
        }

        internal void SaveReview(string medicineId, int stars, string text, bool edit)
        {
            if (!Customer) throw new UnauthorizedAccessException();
            if (stars < 1 || stars > 5)
                throw new ArgumentException("Choose a rating from 1 to 5.");
            if (string.IsNullOrWhiteSpace(text) || text.Trim().Length > 500)
                throw new ArgumentException("Write a review of 1 to 500 characters.");
            if (!Bought(medicineId))
                throw new InvalidOperationException("Only customers who bought this medicine can review it.");

            // @me is the logged-in customer. The other parameters are the medicine, stars and comment.
            string sql;
            if (edit)
            {
                sql = @"UPDATE dbo.Reviews SET rating = @p1, reviewText = @p2
                        WHERE staffId = @me AND medicineId = @p0;
                        SELECT @@ROWCOUNT AS Saved;";
            }
            else
            {
                sql = @"INSERT INTO dbo.Reviews (staffId, medicineId, rating, reviewText)
                        VALUES (@me, @p0, @p1, @p2);
                        SELECT @@ROWCOUNT AS Saved;";
            }

            try
            {
                DataTable result = Run(sql, medicineId, stars, text.Trim());
                if ((int)result.Rows[0]["Saved"] == 0)
                    throw new InvalidOperationException("Review removed. Reopen Reviews.");
            }
            catch (SqlException ex)
            {
                if (ex.Number == 2601 || ex.Number == 2627)
                    throw new InvalidOperationException("You already reviewed this medicine. Reopen Reviews to edit it.");
                throw;
            }
        }

        internal void DeleteReview(string medicineId)
        {
            if (!Customer) throw new UnauthorizedAccessException();

            Run(@"DELETE FROM dbo.Reviews WHERE staffId = @me AND medicineId = @p0;
                  SELECT @@ROWCOUNT AS Removed;", medicineId);
        }
    }
}
