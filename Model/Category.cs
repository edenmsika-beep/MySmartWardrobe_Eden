namespace Model
{
    // קטגוריה של בגד כמו חולצות או נעליים
    public class Category : BaseEntity
    {
        public string CategoryName { get; set; } = string.Empty;

        public Category() { }

        public Category(int id, string categoryName) : base(id)
        {
            CategoryName = categoryName;
        }
    }
}
