using EgfssQueue.Domain.Entities;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace EgfssQueue.Infrastructure.Services;

public class PdfTicketService
{
    public byte[] GenerateTicket(Appointment appointment, User user, Service service, Branch branch)
    {
        QuestPDF.Settings.License = LicenseType.Community;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(30);
                page.DefaultTextStyle(x => x.FontSize(12));

                // Header
                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text("ЕГФСС ПМР").Bold().FontSize(20).FontColor("#1a3c6e");
                    col.Item().AlignCenter().Text("Единый государственный фонд социального страхования").FontSize(9).FontColor("#666");
                    col.Item().PaddingVertical(8).LineHorizontal(2).LineColor("#1a3c6e");
                    col.Item().AlignCenter().Text("ЭЛЕКТРОННЫЙ ТАЛОН").Bold().FontSize(16).FontColor("#0077c8");
                });

                // Content
                page.Content().PaddingVertical(15).Column(col =>
                {
                    // Ticket number
                    col.Item().AlignCenter().PaddingBottom(15).Text(appointment.TicketNumber)
                        .Bold().FontSize(36).FontColor("#1a3c6e").LetterSpacing(0.1f);

                    // Info table
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(2);
                        });

                        AddRow(table, "ФИО:", user.FullName);
                        AddRow(table, "Дата визита:", appointment.AppointmentDate.ToString("dd.MM.yyyy"));
                        AddRow(table, "Время:", appointment.AppointmentTime.ToString(@"hh\:mm"));
                        AddRow(table, "Филиал:", branch.Name);
                        AddRow(table, "Адрес:", branch.Address);
                        AddRow(table, "Услуга:", service.Name);
                    });

                    // Required documents
                    col.Item().PaddingTop(20).Text("Необходимые документы:").Bold().FontSize(13).FontColor("#1a3c6e");
                    col.Item().PaddingTop(5).Column(docsCol =>
                    {
                        var docs = service.RequiredDocuments.Split(';');
                        int i = 1;
                        foreach (var doc in docs)
                        {
                            var trimmed = doc.Trim();
                            if (!string.IsNullOrEmpty(trimmed))
                            {
                                docsCol.Item().PaddingVertical(2).Text($"  {i}. {trimmed}").FontSize(11);
                                i++;
                            }
                        }
                    });
                });

                // Footer
                page.Footer().Column(col =>
                {
                    col.Item().LineHorizontal(1).LineColor("#ccc");
                    col.Item().PaddingTop(5).AlignCenter().Text($"Дата выдачи: {DateTime.Now:dd.MM.yyyy HH:mm}").FontSize(9).FontColor("#999");
                    col.Item().AlignCenter().Text("Талон действителен только на указанную дату и время").FontSize(9).FontColor("#999");
                });
            });
        });

        return document.GeneratePdf();
    }

    private static void AddRow(TableDescriptor table, string label, string value)
    {
        table.Cell().PaddingVertical(4).Text(label).Bold().FontColor("#555");
        table.Cell().PaddingVertical(4).Text(value);
    }
}
