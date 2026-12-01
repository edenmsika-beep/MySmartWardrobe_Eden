using Model;

namespace View.Services
{
    // שומר את המשתמש המחובר לאורך הגלישה
    // נמצא ב-View ולא ב-API כי ה-API הוא Stateless
    public class UserSession
    {
        // שמות התפקידים בדיוק כמו בטבלת Roles
        // כתובים פעם אחת כאן וכל הדפים משתמשים בהם
        public const string AdminRole = "Admin";
        public const string UserRole = "User";
        public const string ConsultantRole = "Consultant";

        // פרטי המשתמש המחובר כימוס קוראים מכל דף משנים רק דרך Login ו-Logout
        public int UserId { get; private set; }
        public string Username { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public int RoleId { get; private set; }
        public string RoleName { get; private set; } = string.Empty;

        // תמונת הפרופיל ככתובת data שאפשר לשים ב-src של img ריק אם אין תמונה
        public string ProfileImageUrl { get; private set; } = string.Empty;

        // מזהה של משתמש אמיתי תמיד גדול מ-0
        public bool IsLoggedIn => UserId > 0;

        // אירוע שמודיע שהמשתמש המחובר השתנה הסרגל העליון נרשם אליו ומתעדכן
        public event Action? OnChange;

        // שמירת המשתמש אחרי כניסה מוצלחת את הסיסמה לא שומרים
        public void Login(User user)
        {
            UserId = user.Id;
            Username = user.Username;
            Email = user.Email;
            RoleId = user.RoleId;
            RoleName = user.RoleName;
            // התמונה נטענת בנפרד אחרי הכניסה
            ProfileImageUrl = string.Empty;
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }

        // יציאה מאפסים את כל הפרטים
        public void Logout()
        {
            UserId = 0;
            Username = string.Empty;
            Email = string.Empty;
            RoleId = 0;
            RoleName = string.Empty;
            ProfileImageUrl = string.Empty;
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }

        // שמירת תמונת הפרופיל
        // תגית img לא מקבלת מערך בתים אז בונים כתובת data עם הבתים בשיטת Base64
        public void SetProfileImage(byte[]? image)
        {
            if (image == null)
            {
                ProfileImageUrl = string.Empty;
            }
            else
            {
                ProfileImageUrl = "data:image/jpeg;base64," + Convert.ToBase64String(image);
            }

            // האירוע מעדכן את העיגול בסרגל העליון מיד
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }

        // עדכון האימייל אחרי שינוי בדף הפרופיל
        public void SetEmail(string email)
        {
            Email = email;
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }

        // הכתובת של הדף הראשי של התפקיד של המשתמש המחובר
        // משמש את דף הכניסה ואת כפתור האזור שלי
        public string GetHomePage()
        {
            if (RoleName == AdminRole)
            {
                return "admin";
            }
            if (RoleName == ConsultantRole)
            {
                return "consultant";
            }
            return "my-closet";
        }
    }
}
