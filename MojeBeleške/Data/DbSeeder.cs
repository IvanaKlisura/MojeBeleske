using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MojeBeleške.Data;
using MojeBeleške.Models;
using MojeBeleške.Models;

namespace MojeBeleške.Data
{
    public class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();
            var db = services.GetRequiredService<ApplicationDbContext>();

            // Uloge
            foreach (var name in new[] { "User", "Admin" })
                if (!await roles.RoleExistsAsync(name))
                    await roles.CreateAsync(new IdentityRole(name));

            // Korisnici
            var admin = await NapraviKorisnika(users, "admin@mojebeleske.rs", "Admin123!", "Administrator", "Admin");
            var ana = await NapraviKorisnika(users, "ana@mojebeleske.rs", "Student123!", "Ana Anić", "User");
            var marko = await NapraviKorisnika(users, "marko@mojebeleske.rs", "Student123!", "Marko Marković", "User");

            // Beleške (samo ako ih još nema)
            if (!await db.Notes.AnyAsync())
            {
                var beleske = new List<Note>
                {
                    new Note { Title = "Skripta iz C# – osnove", Description = "Promenljive, uslovi, petlje i metode sa primerima.", Price = 0, SubjectId = 1, UserId = ana.Id },
                    new Note { Title = "Rešeni zadaci – petlje i nizovi", Description = "30 rešenih zadataka sa ispita, korak po korak.", Price = 300, SubjectId = 1, UserId = marko.Id },
                    new Note { Title = "Integrali – kompletne beleške", Description = "Sva predavanja iz integrala na jednom mestu.", Price = 500, SubjectId = 2, UserId = ana.Id },
                    new Note { Title = "Limesi – formule i primeri", Description = "Kratak pregled formula za limese.", Price = 0, SubjectId = 2, UserId = marko.Id },
                    new Note { Title = "SQL upiti – vežbe sa rešenjima", Description = "SELECT, JOIN, GROUP BY i podupiti sa rešenjima.", Price = 400, SubjectId = 3, UserId = ana.Id },
                    new Note { Title = "ER dijagrami – kratak pregled", Description = "Entiteti, veze i kardinalnost na primerima.", Price = 0, SubjectId = 3, UserId = marko.Id }
                };
                db.Notes.AddRange(beleske);
                await db.SaveChangesAsync();

                // Ocene
                db.Ratings.AddRange(
                    new Rating { NoteId = beleske[0].Id, UserId = marko.Id, Value = 5, Comment = "Odlično objašnjeno!" },
                    new Rating { NoteId = beleske[0].Id, UserId = admin.Id, Value = 4 },
                    new Rating { NoteId = beleske[1].Id, UserId = ana.Id, Value = 5 },
                    new Rating { NoteId = beleske[2].Id, UserId = marko.Id, Value = 4 },
                    new Rating { NoteId = beleske[4].Id, UserId = marko.Id, Value = 3 },
                    new Rating { NoteId = beleske[5].Id, UserId = ana.Id, Value = 5 }
                );
                await db.SaveChangesAsync();
            }
        }

        private static async Task<ApplicationUser> NapraviKorisnika(UserManager<ApplicationUser> users,
            string email, string lozinka, string imePrezime, string uloga)
        {
            var user = await users.FindByEmailAsync(email);
            if (user == null)
            {
                user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = imePrezime };
                await users.CreateAsync(user, lozinka);
                await users.AddToRoleAsync(user, uloga);
            }
            return user;
        }
    }
}

