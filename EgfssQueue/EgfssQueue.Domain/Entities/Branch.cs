namespace EgfssQueue.Domain.Entities;

public class Branch
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // Тирасполь, Бендеры...
    public string Address { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public string WorkingHours { get; set; } = string.Empty;

    public ICollection<User> Admins { get; set; } = new List<User>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
