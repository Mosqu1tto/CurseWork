using EgfssQueue.Domain.Entities;
using EgfssQueue.Infrastructure.Data;

namespace EgfssQueue.WebApi;

public static class DbSeeder
{
    public static void Seed(ApplicationDbContext context)
    {
        context.Database.EnsureCreated();

        if (!context.Branches.Any())
        {
            context.Branches.AddRange(
                new Branch { Name = "Тирасполь", Address = "ул. 25 Октября, 114", ContactPhone = "0 (533) 9-44-22", WorkingHours = "Пн-Пт: 8:00 - 17:00" },
                new Branch { Name = "Бендеры", Address = "ул. Суворова, 57", ContactPhone = "0 (552) 2-12-32", WorkingHours = "Пн-Пт: 8:00 - 17:00" },
                new Branch { Name = "Рыбница", Address = "ул. Кирова, 135", ContactPhone = "0 (555) 3-18-90", WorkingHours = "Пн-Пт: 8:00 - 17:00" },
                new Branch { Name = "Дубоссары", Address = "ул. Ленина, 57", ContactPhone = "0 (554) 3-21-14", WorkingHours = "Пн-Пт: 8:00 - 17:00" },
                new Branch { Name = "Слободзея", Address = "ул. Фрунзе, 14", ContactPhone = "0 (557) 2-44-55", WorkingHours = "Пн-Пт: 8:00 - 17:00" },
                new Branch { Name = "Григориополь", Address = "ул. Де-Воллана, 5", ContactPhone = "0 (210) 2-33-07", WorkingHours = "Пн-Пт: 8:00 - 17:00" },
                new Branch { Name = "Каменка", Address = "ул. Октябрьская, 25", ContactPhone = "0 (216) 2-17-40", WorkingHours = "Пн-Пт: 8:00 - 17:00" }
            );
            context.SaveChanges();
        }

        if (!context.Categories.Any())
        {
            var pensionCategory = new Category { Name = "Пенсионное обеспечение", Description = "Назначение, перерасчёт и выплата пенсий" };
            var socialCategory = new Category { Name = "Семья, материнство и детство", Description = "Пособия семьям с детьми, по беременности и родам" };
            var employmentCategory = new Category { Name = "Содействие занятости", Description = "Регистрация безработных, поиск работы, выдача справок" };
            var persCategory = new Category { Name = "Персонифицированный учёт", Description = "Страховые свидетельства, выписки из индивидуального лицевого счёта" };

            context.Categories.AddRange(pensionCategory, socialCategory, employmentCategory, persCategory);
            context.SaveChanges();

            context.Services.AddRange(
                // Пенсионное обеспечение
                new Service { Name = "Назначение пенсии по возрасту", Description = "Оформление трудовой пенсии по достижению пенсионного возраста", RequiredDocuments = "Паспорт;Трудовая книжка;Справка о заработной плате за 60 месяцев подряд;Страховое свидетельство (СНИЛС);Фотография 3×4 (2 шт.)", CategoryId = pensionCategory.Id },
                new Service { Name = "Назначение пенсии по инвалидности", Description = "Оформление пенсии лицам, признанным инвалидами", RequiredDocuments = "Паспорт;Трудовая книжка;Заключение КВЭЖ (медико-социальная экспертиза);Страховое свидетельство (СНИЛС);Справка о заработной плате", CategoryId = pensionCategory.Id },
                new Service { Name = "Перерасчёт пенсии", Description = "Перерасчёт размера ранее назначенной пенсии", RequiredDocuments = "Паспорт;Пенсионное удостоверение;Документы, подтверждающие дополнительный стаж или изменение обстоятельств", CategoryId = pensionCategory.Id },
                new Service { Name = "Назначение пенсии по потере кормильца", Description = "Оформление пенсии нетрудоспособным членам семьи умершего кормильца", RequiredDocuments = "Паспорт заявителя;Свидетельство о смерти кормильца;Документы, подтверждающие родственные отношения;Трудовая книжка умершего;Справка о составе семьи", CategoryId = pensionCategory.Id },

                // Семья, материнство и детство
                new Service { Name = "Пособие по беременности и родам", Description = "Назначение пособия работающим и неработающим женщинам", RequiredDocuments = "Паспорт;Больничный лист (листок нетрудоспособности);Справка с места работы (при наличии)", CategoryId = socialCategory.Id },
                new Service { Name = "Единовременное пособие при рождении ребёнка", Description = "Разовая выплата при рождении ребёнка", RequiredDocuments = "Паспорт обоих родителей;Свидетельство о рождении ребёнка;Справка из ЗАГСа о рождении;Справка с места работы второго родителя о неполучении пособия", CategoryId = socialCategory.Id },
                new Service { Name = "Ежемесячное пособие по уходу за ребёнком", Description = "Пособие до достижения ребёнком возраста 1,5 лет", RequiredDocuments = "Паспорт;Свидетельство о рождении ребёнка;Трудовая книжка (копия);Справка с места работы второго родителя", CategoryId = socialCategory.Id },

                // Занятость населения
                new Service { Name = "Регистрация в качестве безработного", Description = "Постановка на учёт по безработице для получения пособия и помощи в трудоустройстве", RequiredDocuments = "Паспорт;Трудовая книжка;Документ об образовании (диплом, аттестат);Справка о среднем заработке за последние 3 месяца", CategoryId = employmentCategory.Id },
                new Service { Name = "Выдача справок о регистрации", Description = "Справка о статусе безработного, о размере пособия и других сведениях", RequiredDocuments = "Паспорт", CategoryId = employmentCategory.Id },

                // Персонифицированный учёт
                new Service { Name = "Выдача страхового свидетельства (СНИЛС)", Description = "Первичная выдача или восстановление страхового свидетельства государственного пенсионного страхования", RequiredDocuments = "Паспорт (для взрослых);Свидетельство о рождении (для детей до 14 лет);Паспорт одного из родителей (для детей)", CategoryId = persCategory.Id },
                new Service { Name = "Выписка из индивидуального лицевого счёта", Description = "Получение сведений о состоянии индивидуального лицевого счёта застрахованного лица", RequiredDocuments = "Паспорт;Страховое свидетельство (СНИЛС)", CategoryId = persCategory.Id }
            );
            context.SaveChanges();
        }

        // Seed admin user
        if (!context.Users.Any(u => u.Role == "Admin"))
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var hashBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes("admin123"));
            var hash = Convert.ToBase64String(hashBytes);

            context.Users.Add(new User
            {
                FullName = "Администратор ЕГФСС",
                Email = "admin@egfss.pmr",
                PhoneNumber = "0 (533) 9-44-22",
                PasswordHash = hash,
                Role = "Admin",
                BranchId = context.Branches.First().Id
            });
            context.SaveChanges();
        }
    }
}
