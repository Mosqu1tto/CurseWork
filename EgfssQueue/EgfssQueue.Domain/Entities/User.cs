namespace EgfssQueue.Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "Citizen"; // "Citizen", "Admin"
    public int? BranchId { get; set; } // Null for citizens, set for branch admins
    
    public Branch? Branch { get; set; }
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
