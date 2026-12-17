namespace MessMate.DAL.Model;

public class Mess
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    public string Currency { get; set; } = "BDT";

    // Only one manager per mess; the manager is a User with Role "MessManager".
    public int ManagerId { get; set; }

    public DateTime CreatedAt { get; set; }
}
