using Model;
using MySql.Data.MySqlClient;
using System.Data.Common;

namespace DAL
{
    // השאילתות על הבגדים בארון באותה שיטה של UserDB
    public class ClothesItemDB
    {
        private readonly string connectionString;

        // שליפה משותפת של בגד יחד עם שם הקטגוריה שלו
        private const string SelectItemSql = @"
            SELECT i.ItemId, i.UserId, i.CategoryId, c.CategoryName,
                   i.Color, i.Season, i.ImageData, i.ImageMimeType
            FROM ClothesItems i
            INNER JOIN Categories c ON i.CategoryId = c.CategoryId";

        public ClothesItemDB(string connectionString)
        {
            this.connectionString = connectionString;
        }

        // הוספת בגד חדש לארון
        public async Task<int> AddItemAsync(ClothesItem item)
        {
            string sql = @"
                INSERT INTO ClothesItems (UserId, CategoryId, Color, Season, ImageData, ImageMimeType)
                VALUES (@UserId, @CategoryId, @Color, @Season, @ImageData, @ImageMimeType);";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UserId", item.UserId);
            command.Parameters.AddWithValue("@CategoryId", item.CategoryId);
            command.Parameters.AddWithValue("@Color", item.Color.Trim());
            command.Parameters.AddWithValue("@Season", item.Season);
            // מערך הבתים של התמונה עובר כפרמטר כמו בתמונת הפרופיל
            command.Parameters.AddWithValue("@ImageData", item.ImageData);
            command.Parameters.AddWithValue("@ImageMimeType", item.ImageMimeType);

            try
            {
                await command.ExecuteNonQueryAsync();
            }
            catch (MySqlException)
            {
                // מפתח זר לא תקין משתמש או קטגוריה שלא קיימים
                Console.WriteLine($"[Items] Add failed: user {item.UserId} or category {item.CategoryId} not found");
                throw new InvalidOperationException("User or category not found.");
            }

            item.Id = (int)command.LastInsertedId;
            Console.WriteLine($"[Items] New item added: id {item.Id} for user {item.UserId} ({item.ImageData.Length} bytes)");
            return item.Id;
        }

        // כל הבגדים של משתמשת אחת החדשים קודם
        public async Task<List<ClothesItem>> GetItemsByUserAsync(int userId)
        {
            string sql = SelectItemSql + " WHERE i.UserId = @UserId ORDER BY i.ItemId DESC;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            List<ClothesItem> items = new List<ClothesItem>();

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                items.Add(ReadItem(reader));
            }

            Console.WriteLine($"[Items] Read {items.Count} items of user {userId}");
            return items;
        }

        // כל הקטגוריות לרשימת הבחירה בדף
        public async Task<List<Category>> GetCategoriesAsync()
        {
            string sql = "SELECT CategoryId, CategoryName FROM Categories ORDER BY CategoryId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);

            List<Category> categories = new List<Category>();

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                categories.Add(new Category(
                    reader.GetInt32(reader.GetOrdinal("CategoryId")),
                    reader.GetString(reader.GetOrdinal("CategoryName"))));
            }

            return categories;
        }

        // מחיקת בגד רק אם הוא שייך למשתמשת הזו
        public async Task<bool> DeleteItemAsync(int itemId, int userId)
        {
            string sql = "DELETE FROM ClothesItems WHERE ItemId = @ItemId AND UserId = @UserId;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@ItemId", itemId);
            command.Parameters.AddWithValue("@UserId", userId);

            bool deleted = await command.ExecuteNonQueryAsync() > 0;
            if (deleted)
            {
                Console.WriteLine($"[Items] Item {itemId} deleted");
            }
            else
            {
                Console.WriteLine($"[Items] Delete failed: no item {itemId} of user {userId}");
            }
            return deleted;
        }

        // המרת שורה מהמסד לאובייקט ClothesItem
        private static ClothesItem ReadItem(DbDataReader reader)
        {
            ClothesItem item = new ClothesItem();
            item.Id = reader.GetInt32(reader.GetOrdinal("ItemId"));
            item.UserId = reader.GetInt32(reader.GetOrdinal("UserId"));
            item.CategoryId = reader.GetInt32(reader.GetOrdinal("CategoryId"));
            item.CategoryName = reader.GetString(reader.GetOrdinal("CategoryName"));
            item.Color = reader.GetString(reader.GetOrdinal("Color"));
            item.Season = reader.GetString(reader.GetOrdinal("Season"));
            item.ImageData = (byte[])reader["ImageData"];
            item.ImageMimeType = reader.GetString(reader.GetOrdinal("ImageMimeType"));
            return item;
        }
    }
}
