using Microsoft.AspNetCore.Mvc;
using DAL;
using Model;

namespace MySmartWardrobe.Controllers
{
    // נקודות הקצה של הבגדים בארון הכתובת היא api/clothesitems
    [ApiController]
    [Route("api/[controller]")]
    public class ClothesItemsController : ControllerBase
    {
        private readonly ClothesItemDB itemDB;

        // ClothesItemDB מגיע מהרישום ב-Program.cs בדיוק כמו UserDB
        public ClothesItemsController(ClothesItemDB itemDB)
        {
            this.itemDB = itemDB;
        }

        // כל הקטגוריות
        [HttpGet("categories")]
        public async Task<ActionResult<List<Category>>> GetCategories()
        {
            return Ok(await itemDB.GetCategoriesAsync());
        }

        // כל הבגדים של משתמשת
        [HttpGet("user/{userId:int}")]
        public async Task<ActionResult<List<ClothesItem>>> GetByUser(int userId)
        {
            return Ok(await itemDB.GetItemsByUserAsync(userId));
        }

        // הוספת בגד חדש קוד 201 אם נוסף
        [HttpPost]
        public async Task<IActionResult> Add([FromBody] ClothesItem item)
        {
            // בדיקת תקינות גם בשרת כמו בהרשמה
            List<string> errors = ClothesItemValidator.Validate(item);
            if (errors.Count > 0)
            {
                Console.WriteLine($"[Items] Add failed, invalid data for user {item.UserId}");
                return BadRequest(errors);
            }

            try
            {
                await itemDB.AddItemAsync(item);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }

            return StatusCode(201, item.Id);
        }

        // מחיקת בגד מזהה המשתמשת מגיע בכתובת
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id, [FromQuery] int userId)
        {
            bool deleted = await itemDB.DeleteItemAsync(id, userId);
            if (!deleted)
            {
                return NotFound();
            }
            return NoContent();
        }
    }
}
