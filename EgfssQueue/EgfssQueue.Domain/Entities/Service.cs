namespace EgfssQueue.Domain.Entities;

public class Service
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty; // Назначение пенсии по возрасту
    public string Description { get; set; } = string.Empty;
    public string RequiredDocuments { get; set; } = string.Empty; // Паспорт, Трудовая книжка...

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}
