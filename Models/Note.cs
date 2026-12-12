public class Note
{
    public int Id { get; set; }
    public string Content { get; set; } = "";

    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
}
