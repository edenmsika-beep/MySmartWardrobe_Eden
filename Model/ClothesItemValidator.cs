namespace Model
{
    // בודקת אם פריט לבוש תקין באותה שיטה של UserValidator
    // נמצאת ב-Model כדי שגם הדף וגם ה-API ישתמשו באותם כללים
    public static class ClothesItemValidator
    {
        // הכללים במקום אחד
        public const int ColorMaxLength = 50;
        public const int MaxImageBytes = 1024 * 1024;

        // העונות שאפשר לבחור
        public static readonly string[] Seasons = { "קיץ", "אביב", "סתיו", "חורף", "כל השנה" };

        public static string ValidateCategory(int categoryId)
        {
            if (categoryId <= 0)
            {
                return "יש לבחור קטגוריה";
            }
            return "";
        }

        public static string ValidateColor(string? color)
        {
            if (string.IsNullOrWhiteSpace(color))
            {
                return "יש להקליד צבע";
            }
            if (color.Trim().Length > ColorMaxLength)
            {
                return $"הצבע יכול להכיל עד {ColorMaxLength} תווים";
            }
            return "";
        }

        // העונה חייבת להיות אחת מהרשימה
        public static string ValidateSeason(string? season)
        {
            foreach (string s in Seasons)
            {
                if (s == season)
                {
                    return "";
                }
            }
            return "יש לבחור עונה";
        }

        // תמונה חובה ולא יותר ממגה בייט אחד
        public static string ValidateImage(byte[]? image)
        {
            if (image == null || image.Length == 0)
            {
                return "יש להוסיף תמונה של הבגד";
            }
            if (image.Length > MaxImageBytes)
            {
                return "התמונה גדולה מדי";
            }
            return "";
        }

        // בדיקת פריט שלם מחזירה רשימה של כל השגיאות
        public static List<string> Validate(ClothesItem item)
        {
            List<string> errors = new List<string>();

            string error = ValidateCategory(item.CategoryId);
            if (error != "")
            {
                errors.Add(error);
            }

            error = ValidateColor(item.Color);
            if (error != "")
            {
                errors.Add(error);
            }

            error = ValidateSeason(item.Season);
            if (error != "")
            {
                errors.Add(error);
            }

            error = ValidateImage(item.ImageData);
            if (error != "")
            {
                errors.Add(error);
            }

            return errors;
        }
    }
}
