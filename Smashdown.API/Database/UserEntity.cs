namespace Smashdown.API.Database;

public class UserEntity
{
    public int? Id { get; set; }
    public required string Username { get; set; }
    public required string PhoneNumber { get; set; }
}