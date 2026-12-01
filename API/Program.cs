var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();


builder.Services.AddOpenApi();

string dbConnectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    + "Database=mysmartwardrobe;";

// Singleton עצם אחד לכל השרת אפשר כי אין ב-UserDB מידע של משתמש מסוים
builder.Services.AddSingleton(
    new DAL.UserDB(dbConnectionString)
);

// גם ClothesItemDB הוא Singleton מאותה סיבה יש בו רק את מחרוזת החיבור
builder.Services.AddSingleton(
    new DAL.ClothesItemDB(dbConnectionString)
);
var app = builder.Build();

// שליפת מחרוזת החיבור מ-appsettings.json / User Secrets
// והפעלת אתחול בסיס הנתונים של MySmartWardrobe
string serverConnectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found."
    );

// יצירת בסיס הנתונים, הטבלאות ונתוני ברירת המחדל
// אם החיבור נכשל מדפיסים הודעה ברורה ו-throw זורק שוב את החריגה כדי שהשרת לא יעלה בלי בסיס נתונים
try
{
    await DAL.DatabaseInitializer.InitializeAsync(
        serverConnectionString
    );
}
catch (Exception ex)
{
    Console.WriteLine($"[DB] Database connection failed: {ex.Message}");
    throw;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

await app.RunAsync();