using Model;
using MySql.Data.MySqlClient;
using System.Data.Common;
namespace DAL
{
    public class UserDB
    {
        private readonly string connectionString;

        // שליפה משותפת של משתמש יחד עם שם התפקיד שלו
        private const string SelectUserSql = @"
            SELECT u.UserId, u.Username, u.Email,
                   u.PasswordHash, u.RoleId, r.RoleName, u.IsActive
            FROM Users u
            INNER JOIN Roles r ON u.RoleId = r.RoleId";

        public UserDB(string connectionString)
        {
            this.connectionString = connectionString;
        }

        // הוספת משתמש חדש
        public async Task<int> AddUserAsync(User user, string roleName = "User")
        {
            string sql = @"
                INSERT INTO Users (Username, Email, PasswordHash, RoleId)
                SELECT @Username, @Email, @Password, RoleId
                FROM Roles
                WHERE RoleName = @RoleName;";

            // using החיבור נסגר לבד בסוף הפעולה
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            // ערכים נכנסים רק דרך פרמטרים ולא בחיבור מחרוזות ככה אין SQL Injection
            command.Parameters.AddWithValue("@Username", user.Username);
            command.Parameters.AddWithValue("@Email", user.Email);
            // שומרים רק גיבוב של הסיסמה BCrypt מוסיף מלח לבד
            command.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(user.PasswordHash));
            command.Parameters.AddWithValue("@RoleName", roleName);

            int rows = await command.ExecuteNonQueryAsync();

            if (rows == 0)
                throw new InvalidOperationException($"Role '{roleName}' not found.");

            user.Id = (int)command.LastInsertedId;
            Console.WriteLine($"[Register] New user added: {user.Username} (id {user.Id}, role {roleName})");
            return user.Id;
        }

        // בדיקה אם שם המשתמש כבר קיים
        public async Task<bool> UsernameExistsAsync(string username)
        {
            string sql = "SELECT EXISTS(SELECT 1 FROM Users WHERE Username = @Username);";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Username", username);

            return Convert.ToInt64(await command.ExecuteScalarAsync()) == 1;
        }

        // בדיקה אם האימייל כבר קיים
        public async Task<bool> EmailExistsAsync(string email)
        {
            string sql = "SELECT EXISTS(SELECT 1 FROM Users WHERE Email = @Email);";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Email", email);

            return Convert.ToInt64(await command.ExecuteScalarAsync()) == 1;
        }

        // בדיקת התחברות (בודק גם שהמשתמש פעיל)
        public async Task<User?> CheckLoginAsync(string username, string password)
        {
            // התנאי על IsActive עבר מהשאילתה לבדיקה בקוד כדי שיהיה אפשר להדפיס הודעה נפרדת למשתמש לא פעיל
            string sql = SelectUserSql + " WHERE u.Username = @Username;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Username", username);

            using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                Console.WriteLine($"[Login] Failed, username not found: {username}");
                return null;
            }

            User user = ReadUser(reader);

            // משתמש שהמנהלת הפכה ללא פעיל לא יכול להיכנס גם אם הסיסמה נכונה
            if (!user.IsActive)
            {
                Console.WriteLine($"[Login] Failed, user is not active: {username}");
                return null;
            }

            // בדיקה מול הגיבוב השמור עם Verify
            // Verify שולפת את המלח מהגיבוב מגבבת איתו את הסיסמה שהוקלדה ומשווה
            if (BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                Console.WriteLine($"[Login] Success: {user.Username} ({user.RoleName})");
                return user;
            }
            // מדפיסים רק את שם המשתמש אף פעם לא את הסיסמה
            Console.WriteLine($"[Login] Failed, wrong password: {username}");
            return null;
        }

        // שליפת משתמש לפי מזהה
        public async Task<User?> GetUserByIdAsync(int userId)
        {
            string sql = SelectUserSql + " WHERE u.UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                Console.WriteLine($"[Users] No user with id {userId}");
                return null;
            }
            Console.WriteLine($"[Users] Read user by id {userId}");
            return ReadUser(reader);
        }

        // שליפת כל המשתמשים
        public async Task<List<User>> GetAllUsersAsync()
        {
            string sql = SelectUserSql + " ORDER BY u.Username;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);

            var users = new List<User>();

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
                users.Add(ReadUser(reader));

            Console.WriteLine($"[Users] Read {users.Count} users");
            return users;
        }

        // ספירת משתמשים לפי תפקיד
        public async Task<Dictionary<string, int>> CountUsersByRoleAsync()
        {
            string sql = @"
                SELECT r.RoleName, COUNT(u.UserId) AS UserCount
                FROM Roles r
                LEFT JOIN Users u ON u.RoleId = r.RoleId
                GROUP BY r.RoleId, r.RoleName
                ORDER BY r.RoleId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);

            var counts = new Dictionary<string, int>();

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                counts[reader.GetString(reader.GetOrdinal("RoleName"))] =
                    Convert.ToInt32(reader["UserCount"]);
            }

            return counts;
        }

        // שינוי תפקיד של משתמש
        public async Task<bool> UpdateUserRoleAsync(int userId, string roleName)
        {
            string sql = @"
                UPDATE Users u
                INNER JOIN Roles r ON r.RoleName = @RoleName
                SET u.RoleId = r.RoleId
                WHERE u.UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@RoleName", roleName);
            command.Parameters.AddWithValue("@UserId", userId);

            // קודם שומרים את התוצאה ורק אחרי שיודעים מה קרה מדפיסים
            bool updated = await command.ExecuteNonQueryAsync() > 0;
            if (updated)
            {
                Console.WriteLine($"[Users] Role of user {userId} changed to {roleName}");
            }
            else
            {
                Console.WriteLine($"[Users] Role change failed: user {userId} or role {roleName} not found");
            }
            return updated;
        }

        // הפיכת משתמש לפעיל או ללא פעיל
        // משתמשים לא נמחקים יש להם נתונים בטבלאות אחרות אז רק משביתים אותם
        public async Task<bool> SetUserActiveAsync(int userId, bool isActive)
        {
            string sql = "UPDATE Users SET IsActive = @IsActive WHERE UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@IsActive", isActive);
            command.Parameters.AddWithValue("@UserId", userId);

            bool updated = await command.ExecuteNonQueryAsync() > 0;
            if (updated)
            {
                Console.WriteLine($"[Users] User {userId} active = {isActive}");
            }
            else
            {
                Console.WriteLine($"[Users] Active change failed: no user with id {userId}");
            }
            return updated;
        }

        // עדכון סיסמה
        public async Task<bool> UpdatePasswordAsync(int userId, string newPassword)
        {
            string sql = @"
                UPDATE Users
                SET PasswordHash = @Password
                WHERE UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            // שומרים את הגיבוב של הסיסמה החדשה
            command.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(newPassword));
            command.Parameters.AddWithValue("@UserId", userId);

            bool updated = await command.ExecuteNonQueryAsync() > 0;
            if (updated)
            {
                Console.WriteLine($"[Users] Password of user {userId} updated");
            }
            else
            {
                Console.WriteLine($"[Users] Password update failed: no user with id {userId}");
            }
            return updated;
        }

        // עדכון אימייל
        public async Task<bool> UpdateEmailAsync(int userId, string newEmail)
        {
            string sql = @"
                UPDATE Users
                SET Email = @Email
                WHERE UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Email", newEmail);
            command.Parameters.AddWithValue("@UserId", userId);

            bool updated = await command.ExecuteNonQueryAsync() > 0;
            if (updated)
            {
                Console.WriteLine($"[Users] Email of user {userId} changed to {newEmail}");
            }
            else
            {
                Console.WriteLine($"[Users] Email update failed: no user with id {userId}");
            }
            return updated;
        }

        // מחיקת משתמש
        public async Task<bool> DeleteUserAsync(int userId)
        {
            string sql = "DELETE FROM Users WHERE UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            bool deleted = await command.ExecuteNonQueryAsync() > 0;
            if (deleted)
            {
                Console.WriteLine($"[Users] User {userId} deleted");
            }
            else
            {
                Console.WriteLine($"[Users] Delete failed: no user with id {userId}");
            }
            return deleted;
        }

        // שמירת תמונת פרופיל מערך הבתים נשמר בעמודת MEDIUMBLOB
        public async Task<bool> UpdateProfileImageAsync(int userId, byte[] image)
        {
            string sql = "UPDATE Users SET ProfileImage = @Image WHERE UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            // מערך הבתים מועבר כפרמטר בדיוק כמו טקסט או מספר
            command.Parameters.AddWithValue("@Image", image);
            command.Parameters.AddWithValue("@UserId", userId);

            bool updated = await command.ExecuteNonQueryAsync() > 0;
            if (updated)
            {
                Console.WriteLine($"[Users] Profile image of user {userId} saved ({image.Length} bytes)");
            }
            else
            {
                Console.WriteLine($"[Users] Profile image save failed: no user with id {userId}");
            }
            return updated;
        }

        // שליפת תמונת פרופיל
        // התמונה לא נמצאת ב-SelectUserSql כדי שרשימת כל המשתמשים לא תמשוך את כל התמונות
        public async Task<byte[]?> GetProfileImageAsync(int userId)
        {
            string sql = "SELECT ProfileImage FROM Users WHERE UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            // null אין משתמש כזה DBNull.Value יש משתמש והעמודה ריקה
            object? result = await command.ExecuteScalarAsync();
            if (result == null || result == DBNull.Value)
            {
                return null;
            }
            return (byte[])result;
        }

        // המרת שורה מהמסד לאובייקט User
        private static User ReadUser(DbDataReader reader)
        {
            return new User(
                reader.GetInt32(reader.GetOrdinal("UserId")),
                reader.GetString(reader.GetOrdinal("Username")),
                reader.GetString(reader.GetOrdinal("Email")),
                reader.GetString(reader.GetOrdinal("PasswordHash")),
                reader.GetInt32(reader.GetOrdinal("RoleId")),
                reader.GetString(reader.GetOrdinal("RoleName")),
                reader.GetBoolean(reader.GetOrdinal("IsActive"))
            );
        }
    }
}
