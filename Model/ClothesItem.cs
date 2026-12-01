namespace Model
{
    // פריט לבוש בארון של משתמשת שורה בטבלה ClothesItems
    public class ClothesItem : BaseEntity
    {
        // של מי הבגד מפתח זר לטבלה Users
        public int UserId { get; set; }

        // איזה סוג בגד מפתח זר לטבלה Categories
        public int CategoryId { get; set; }

        // נשלף מטבלת Categories באמצעות JOIN
        public string CategoryName { get; set; } = string.Empty;

        public string Color { get; set; } = string.Empty;

        public string Season { get; set; } = string.Empty;

        // התמונה של הבגד כמערך של בתים נשמרת בעמודת LONGBLOB
        public byte[] ImageData { get; set; } = Array.Empty<byte>();

        public string ImageMimeType { get; set; } = "image/jpeg";

        public ClothesItem() { }
    }
}
