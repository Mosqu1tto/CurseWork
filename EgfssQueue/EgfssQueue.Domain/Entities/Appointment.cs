namespace EgfssQueue.Domain.Entities;

public class Appointment
{
    public int Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty; // P-015
    public DateTime AppointmentDate { get; set; }
    public TimeSpan AppointmentTime { get; set; }
    public string Status { get; set; } = "Pending"; // Pending, Completed, Cancelled
    public string AdditionalInfo { get; set; } = string.Empty;

    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int BranchId { get; set; }
    public Branch Branch { get; set; } = null!;

    public int ServiceId { get; set; }
    public Service Service { get; set; } = null!;
}
