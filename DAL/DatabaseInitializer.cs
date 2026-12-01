using MySql.Data.MySqlClient;
using System;
using System.Threading.Tasks;

namespace DAL
{
    public static class DatabaseInitializer
    {
        private const string DatabaseName = "MySmartWardrobe";

        public static async Task InitializeAsync(string connectionString)
        {
            await CreateDatabaseAsync(connectionString);
            await CreateTablesAsync(connectionString);
            await AddProfileImageColumnAsync(connectionString);
            await SeedRolesAsync(connectionString);
            await SeedCategoriesAsync(connectionString);
            await SeedUsersAsync(connectionString);
            Console.WriteLine("[DB] Initialization finished, the server is ready for requests");
        }

        // יצירת מסד הנתונים אם הוא לא קיים
        private static async Task CreateDatabaseAsync(string connectionString)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            builder.Database = string.Empty;

            await using var connection = new MySqlConnection(
                builder.ConnectionString);

            // הודעה לפני החיבור ואחריו ככה רואים איפה הקוד נעצר אם החיבור נכשל
            Console.WriteLine("[DB] Connecting to the MySQL server...");
            await connection.OpenAsync();
            Console.WriteLine("[DB] Connected to the server");

            // בודקים בטבלת המערכת של השרת אם בסיס הנתונים כבר קיים
            string existsSql = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.SCHEMATA WHERE SCHEMA_NAME = @Name;";
            await using var existsCommand = new MySqlCommand(existsSql, connection);
            existsCommand.Parameters.AddWithValue("@Name", DatabaseName);
            long existing = Convert.ToInt64(await existsCommand.ExecuteScalarAsync());

            string sql = $@"
                CREATE DATABASE IF NOT EXISTS `{DatabaseName}`
                CHARACTER SET utf8mb4
                COLLATE utf8mb4_unicode_ci;";

            await using var command = new MySqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();

            if (existing > 0)
            {
                Console.WriteLine($"[DB] Database {DatabaseName} already exists");
            }
            else
            {
                Console.WriteLine($"[DB] Created new database: {DatabaseName}");
            }
        }

        // יצירת שבע הטבלאות
        private static async Task CreateTablesAsync(string connectionString)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            builder.Database = DatabaseName;

            await using var connection = new MySqlConnection(
                builder.ConnectionString);

            await connection.OpenAsync();

            string[] tables =
            {
                // 1. Roles
                @"
                CREATE TABLE IF NOT EXISTS Roles
                (
                    RoleId INT AUTO_INCREMENT PRIMARY KEY,
                    RoleName VARCHAR(50) NOT NULL
                );",

                // 2. Users UserId מפתח ראשי RoleId מפתח זר לטבלת Roles
                @"
                CREATE TABLE IF NOT EXISTS Users
                (
                    UserId INT AUTO_INCREMENT PRIMARY KEY,
                    Username VARCHAR(100) NOT NULL,
                    Email VARCHAR(255) NOT NULL,
                    PasswordHash VARCHAR(255) NOT NULL,
                    RoleId INT NOT NULL,
                    IsActive BOOLEAN NOT NULL DEFAULT TRUE,
                    ProfileImage MEDIUMBLOB NULL,
                    FOREIGN KEY (RoleId)
                        REFERENCES Roles(RoleId)
                );",

                // 3. Categories
                @"
                CREATE TABLE IF NOT EXISTS Categories
                (
                    CategoryId INT AUTO_INCREMENT PRIMARY KEY,
                    CategoryName VARCHAR(100) NOT NULL
                );",

                // 4. ClothesItems
                @"
                CREATE TABLE IF NOT EXISTS ClothesItems
                (
                    ItemId INT AUTO_INCREMENT PRIMARY KEY,
                    UserId INT NOT NULL,
                    CategoryId INT NOT NULL,
                    Color VARCHAR(50) NOT NULL,
                    Season VARCHAR(50) NOT NULL,
                    ImageData LONGBLOB NOT NULL,
                    ImageMimeType VARCHAR(100) NOT NULL,

                    FOREIGN KEY (UserId)
                        REFERENCES Users(UserId),

                    FOREIGN KEY (CategoryId)
                        REFERENCES Categories(CategoryId)
                );",

                // 5. Outfits
                @"
                CREATE TABLE IF NOT EXISTS Outfits
                (
                    OutfitId INT AUTO_INCREMENT PRIMARY KEY,
                    UserId INT NOT NULL,
                    OutfitName VARCHAR(100) NOT NULL,
                    Rating INT NOT NULL,
                    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,

                    FOREIGN KEY (UserId)
                        REFERENCES Users(UserId),

                    CHECK (Rating BETWEEN 1 AND 5)
                );",

                // 6. OutfitItems טבלת קישור רבים לרבים מפתח ראשי מורכב
                @"
                CREATE TABLE IF NOT EXISTS OutfitItems
                (
                    OutfitId INT NOT NULL,
                    ItemId INT NOT NULL,

                    PRIMARY KEY (OutfitId, ItemId),

                    FOREIGN KEY (OutfitId)
                        REFERENCES Outfits(OutfitId),

                    FOREIGN KEY (ItemId)
                        REFERENCES ClothesItems(ItemId)
                );",

                // 7. InspirationImages
                @"
                CREATE TABLE IF NOT EXISTS InspirationImages
                (
                    InspirationId INT AUTO_INCREMENT PRIMARY KEY,
                    UserId INT NOT NULL,
                    ImageData LONGBLOB NOT NULL,
                    TargetCategory VARCHAR(100) NOT NULL,
                    TargetColor VARCHAR(50) NOT NULL,
                    CreatedAt DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,

                    FOREIGN KEY (UserId)
                        REFERENCES Users(UserId)
                );"
            };

            foreach (string sql in tables)
            {
                await using var command = new MySqlCommand(sql, connection);
                await command.ExecuteNonQueryAsync();
            }
            Console.WriteLine("[DB] All seven tables are ready");
        }

        // הוספת העמודה ProfileImage לבסיס נתונים שכבר היה קיים
        // CREATE TABLE IF NOT EXISTS לא משנה טבלה קיימת לכן מוסיפים את העמודה עם ALTER TABLE
        private static async Task AddProfileImageColumnAsync(string connectionString)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            builder.Database = DatabaseName;

            await using var connection = new MySqlConnection(
                builder.ConnectionString);

            await connection.OpenAsync();

            // בודקים בטבלת המידע של השרת אם בטבלת המשתמשים כבר יש עמודה בשם הזה
            string checkSql = @"
                SELECT COUNT(*) FROM information_schema.COLUMNS
                WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'Users' AND COLUMN_NAME = 'ProfileImage';";

            await using var checkCommand = new MySqlCommand(checkSql, connection);
            long count = Convert.ToInt64(await checkCommand.ExecuteScalarAsync());
            if (count > 0)
            {
                return;
            }

            string alterSql = "ALTER TABLE Users ADD COLUMN ProfileImage MEDIUMBLOB NULL;";
            await using var alterCommand = new MySqlCommand(alterSql, connection);
            await alterCommand.ExecuteNonQueryAsync();
            Console.WriteLine("[DB] Added column ProfileImage to Users");
        }

        // הכנסת התפקידים הבסיסיים רק אם הטבלה ריקה
        private static async Task SeedRolesAsync(string connectionString)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            builder.Database = DatabaseName;

            await using var connection = new MySqlConnection(
                builder.ConnectionString);

            await connection.OpenAsync();

            string checkSql = "SELECT COUNT(*) FROM Roles;";

            await using var checkCommand =
                new MySqlCommand(checkSql, connection);

            object? result = await checkCommand.ExecuteScalarAsync();
            long count = Convert.ToInt64(result);

            if (count == 0)
            {
                // תפקיד שלישי Consultant יועצת שבונה לוקים למשתמשות
                string insertSql = @"
                    INSERT INTO Roles (RoleName)
                    VALUES (@admin), (@user), (@consultant);";

                await using var insertCommand =
                    new MySqlCommand(insertSql, connection);

                insertCommand.Parameters.AddWithValue("@admin", "Admin");
                insertCommand.Parameters.AddWithValue("@user", "User");
                insertCommand.Parameters.AddWithValue("@consultant", "Consultant");

                await insertCommand.ExecuteNonQueryAsync();
                Console.WriteLine("[DB] Added the three roles: Admin, User, Consultant");
            }
            else
            {
                Console.WriteLine("[DB] Roles table already filled");
            }
        }

        // הכנסת הקטגוריות של הבגדים רק אם הטבלה ריקה
        private static async Task SeedCategoriesAsync(string connectionString)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            builder.Database = DatabaseName;

            await using var connection = new MySqlConnection(
                builder.ConnectionString);

            await connection.OpenAsync();

            string checkSql = "SELECT COUNT(*) FROM Categories;";
            await using var checkCommand = new MySqlCommand(checkSql, connection);
            long count = Convert.ToInt64(await checkCommand.ExecuteScalarAsync());

            if (count > 0)
            {
                Console.WriteLine("[DB] Categories table already filled");
                return;
            }

            string[] categories = { "חולצות", "חצאיות", "מכנסיים", "שמלות", "נעליים", "אקססוריז" };
            string insertSql = "INSERT INTO Categories (CategoryName) VALUES (@Name);";

            foreach (string name in categories)
            {
                await using var insertCommand = new MySqlCommand(insertSql, connection);
                insertCommand.Parameters.AddWithValue("@Name", name);
                await insertCommand.ExecuteNonQueryAsync();
            }
            Console.WriteLine($"[DB] Added {categories.Length} clothes categories");
        }

        // הכנסת שני מנהלים שמונה משתמשים ויועצת אחת רק אם טבלת המשתמשים ריקה
        // השאילתה הקודמת כתבה את הסיסמאות כמו שהן בתוך ה-SQL
        // עכשיו כל משתמש נוסף בנפרד עם גיבוב של הסיסמה ולכן הקוד השתנה
        private static async Task SeedUsersAsync(string connectionString)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            builder.Database = DatabaseName;

            await using var connection = new MySqlConnection(
                builder.ConnectionString);

            await connection.OpenAsync();

            string checkSql = "SELECT COUNT(*) FROM Users;";

            await using var checkCommand =
                new MySqlCommand(checkSql, connection);

            object? result = await checkCommand.ExecuteScalarAsync();
            long count = Convert.ToInt64(result);

            if (count == 0)
            {
                // משתמשי הדמו שם משתמש אימייל סיסמה ושם התפקיד
                string[,] demoUsers =
                {
                    // מנהלים
                    { "admin1", "admin1@smartwardrobe.com", "AdminPass123!", "Admin" },
                    { "admin2", "admin2@smartwardrobe.com", "AdminPass123!", "Admin" },

                    // משתמשים רגילים
                    { "dana_c", "dana@example.com", "UserPass123!", "User" },
                    { "yossi_k", "yossi@example.com", "UserPass123!", "User" },
                    { "noa_m", "noa@example.com", "UserPass123!", "User" },
                    { "ron_b", "ron@example.com", "UserPass123!", "User" },
                    { "maya_s", "maya@example.com", "UserPass123!", "User" },
                    { "omer_d", "omer@example.com", "UserPass123!", "User" },
                    { "shira_l", "shira@example.com", "UserPass123!", "User" },
                    { "guy_p", "guy@example.com", "UserPass123!", "User" },

                    // יועצת סטיילינג כדי שיהיה משתמש לבדיקה בכל תפקיד
                    { "consultant1", "consultant1@smartwardrobe.com", "ConsultantPass123!", "Consultant" }
                };

                // מזהה התפקיד נשלף בשאילתה פנימית לפי שם התפקיד
                string insertUserSql = @"
                    INSERT INTO Users (Username, Email, PasswordHash, RoleId, IsActive)
                    VALUES (@Username, @Email, @Hash,
                            (SELECT RoleId FROM Roles WHERE RoleName = @RoleName), TRUE);";

                for (int i = 0; i < demoUsers.GetLength(0); i++)
                {
                    await using var insertCommand = new MySqlCommand(insertUserSql, connection);
                    insertCommand.Parameters.AddWithValue("@Username", demoUsers[i, 0]);
                    insertCommand.Parameters.AddWithValue("@Email", demoUsers[i, 1]);
                    // הסיסמה נשמרת מגובבת
                    insertCommand.Parameters.AddWithValue("@Hash", BCrypt.Net.BCrypt.HashPassword(demoUsers[i, 2]));
                    insertCommand.Parameters.AddWithValue("@RoleName", demoUsers[i, 3]);

                    await insertCommand.ExecuteNonQueryAsync();
                }
                Console.WriteLine("[DB] Seed users added");
            }
            else
            {
                Console.WriteLine($"[DB] Users table already has {count} users, no seed users added");
            }
        }
    }
}