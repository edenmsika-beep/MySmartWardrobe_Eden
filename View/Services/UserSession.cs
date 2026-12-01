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
