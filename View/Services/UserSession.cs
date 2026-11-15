using Model;

namespace View.Services
{
    /// <summary>
    /// נוסף בגרסה 6.
    /// השירות שזוכר את המשתמש המחובר (State Container).
    /// נרשם ב-Program.cs עם AddScoped: עצם אחד לכל לשונית בדפדפן,
    /// וכל הדפים באותה לשונית מקבלים את אותו עצם, ולכן כולם רואים את אותו משתמש.
    /// השירות נמצא בתצוגה ולא ב-API, כי ה-API חסר מצב (Stateless) ולא זוכר אף גולש.
    /// </summary>
    public class UserSession
    {
        // נוסף בשלב 8: שמות התפקידים, בדיוק כמו בטבלת Roles.
        // כתובים פעם אחת כאן, וכל הדפים משתמשים בהם
        public const string AdminRole = "Admin";
        public const string UserRole = "User";
        public const string ConsultantRole = "Consultant";

        // פרטי המשתמש המחובר. קוראים מכל דף, משנים רק דרך הפעולות של המחלקה
        public int UserId { get; private set; }
        public string Username { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public int RoleId { get; private set; }
        public string RoleName { get; private set; } = string.Empty;

        // מזהה של משתמש אמיתי תמיד גדול מ-0
        public bool IsLoggedIn => UserId > 0;

        // אירוע שמודיע שהמשתמש המחובר השתנה
        public event Action? OnChange;

        // שמירת המשתמש אחרי כניסה מוצלחת. את הסיסמה לא שומרים
        public void Login(User user)
        {
            UserId = user.Id;
            Username = user.Username;
            Email = user.Email;
            RoleId = user.RoleId;
            RoleName = user.RoleName;
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }

        // יציאה: מאפסים את כל הפרטים
        public void Logout()
        {
            UserId = 0;
            Username = string.Empty;
            Email = string.Empty;
            RoleId = 0;
            RoleName = string.Empty;
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }

        // נוסף בשלב 8: הכתובת של הדף הראשי של התפקיד של המשתמש המחובר.
        // משמש את דף הכניסה (מעבר אחרי כניסה) ואת הסרגל העליון (כפתור "האזור שלי")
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
