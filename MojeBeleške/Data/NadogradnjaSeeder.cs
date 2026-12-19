using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MojeBeleške.Models;

namespace MojeBeleške.Data
{
    public static class NadogradnjaSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var users = services.GetRequiredService<UserManager<ApplicationUser>>();

            var ana = await users.FindByEmailAsync("ana@mojebeleske.rs")
                ?? await users.Users.FirstAsync();

            var marko = await users.FindByEmailAsync("marko@mojebeleske.rs")
                ?? ana;

            
            var predmeti = new List<PredmetZaSeed>
            {
                new("Osnove lean proizvodnje", "lean.svg", "Lean proizvodnja – osnovni pojmovi", "5S metoda i eliminisanje otpada"),
                new("Inženjerstvo usluga", "usluge.svg", "Dizajn usluge i korisničko iskustvo", "Blueprint usluge – rešeni primeri"),
                new("Verovatnoća", "matematika.svg", "Verovatnoća – formule i primeri", "Uslovna verovatnoća – zadaci"),
                new("Statistika", "statistika.svg", "Deskriptivna statistika – beleške", "Statistika – praktična zbirka zadataka"),
                new("Sociologija rada", "drustvo.svg", "Organizacija i odnosi na poslu", "Grupe, motivacija i kultura organizacije"),
                new("Engleski jezik – stručni", "jezici.svg", "Business English – terminologija", "Engleski za poslovnu komunikaciju – vežbe"),
                new("Nemački jezik – stručni", "jezici.svg", "Wirtschaftsdeutsch – osnovni izrazi", "Nemački stručni tekstovi – vežbe"),
                new("Osnove industrijskog inženjerstva", "industrija.svg", "Procesi i produktivnost – pregled", "Normiranje rada – rešeni primeri"),
                new("Upravljanje procesima rada", "industrija.svg", "Mapiranje i unapređenje procesa", "Analiza procesa rada – praktični zadaci"),
                new("Principi menadžmenta", "menadzment.svg", "Funkcije menadžmenta – kompletne beleške", "SMART ciljevi i planiranje – vežbe"),
                new("Organizacija datoteka", "informatika.svg", "Datoteke i strukture podataka", "Organizacija datoteka – zadaci sa rešenjima"),
                new("Objektno orijentisane informacione tehnologije", "informatika.svg", "OOIT – klase, objekti i nasleđivanje", "OOIT – praktični zadaci u C#-u"),
                new("Upravljanje informacionim sistemima", "informatika.svg", "Informacioni sistemi u organizaciji", "Analiza i projektovanje IS – studije slučaja"),
                new("Ljudski resursi", "menadzment.svg", "Upravljanje ljudskim resursima – pregled", "Selekcija i motivacija – praktični primeri"),
                new("Poslovno komuniciranje", "komunikacija.svg", "Poslovna komunikacija – osnovna pravila", "Pisanje poslovnog e-maila – vežbe")
            };

            var brojac = 0;

            foreach (var podaci in predmeti)
            {
                var predmet = await db.Subjects
                    .FirstOrDefaultAsync(s => s.Name == podaci.Naziv);

                if (predmet == null)
                {
                    predmet = new Subject
                    {
                        Name = podaci.Naziv,
                        Description = "Materijali za učenje i vežbanje iz predmeta " + podaci.Naziv + "."
                    };
                    db.Subjects.Add(predmet);
                    await db.SaveChangesAsync();
                }

                var naslovi = new[] { podaci.PrviNaslov, podaci.DrugiNaslov };

                for (var redniBroj = 0; redniBroj < 2; redniBroj++)
                {
                    brojac++;
                    var naslov = naslovi[redniBroj];
                    var postoji = await db.Notes.AnyAsync(n => n.Title == naslov);

                    if (postoji)
                    {
                        continue;
                    }

                    var imaZadatke = redniBroj == 1 || brojac % 3 == 0;
                    var beleska = new Note
                    {
                        Title = naslov,
                        Description = redniBroj == 0
                            ? "Sistematizovane beleške sa ključnim pojmovima, objašnjenjima i pitanjima za brzo ponavljanje gradiva."
                            : "Praktični materijal sa zadacima, uputstvima korak po korak i prostorom za proveru samostalnog rada.",
                        Price = redniBroj == 0 ? 0 : 250 + (brojac % 4) * 50,
                        SubjectId = predmet.Id,
                        UserId = ana.Id,
                        CreatedAt = DateTime.Now.AddDays(-brojac),
                        ImageUrl = "/images/notes/" + podaci.Slika,
                        HasPracticalExercises = imaZadatke,
                        PracticalExercises = imaZadatke ? ZadaciZaPredmet(podaci.Naziv) : null
                    };

                    db.Notes.Add(beleska);
                    await db.SaveChangesAsync();

                    if (marko.Id != ana.Id && !await db.Ratings.AnyAsync(r =>
                        r.NoteId == beleska.Id && r.UserId == marko.Id))
                    {
                        db.Ratings.Add(new Rating
                        {
                            NoteId = beleska.Id,
                            UserId = marko.Id,
                            Value = 3 + (brojac % 3),
                            Comment = redniBroj == 0
                                ? "Pregledno i korisno za prvo učenje gradiva."
                                : "Zadaci mi pomažu da proverim koliko stvarno razumem."
                        });
                        await db.SaveChangesAsync();
                    }
                }
            }

           
            var sveBezSlike = await db.Notes
                .Include(n => n.Subject)
                .Where(n => string.IsNullOrEmpty(n.ImageUrl))
                .ToListAsync();

            foreach (var b in sveBezSlike)
            {
                var nazivPredmeta = (b.Subject?.Name ?? "").ToLower();
                var naslov = b.Title.ToLower();

                if (nazivPredmeta.Contains("matematik") || naslov.Contains("integral") || naslov.Contains("limes"))
                {
                    b.ImageUrl = "/images/notes/matematika.svg";
                }
                else if (nazivPredmeta.Contains("statist"))
                {
                    b.ImageUrl = "/images/notes/statistika.svg";
                }
                else
                {
                    b.ImageUrl = "/images/notes/informatika.svg";
                }
            }

            if (sveBezSlike.Any())
            {
                await db.SaveChangesAsync();
            }

            
            await DodajKupon(db, "STUDENT10", 10);
            await DodajKupon(db, "PRVI20", 20);
            await db.SaveChangesAsync();
        }

        private static async Task DodajKupon(ApplicationDbContext db, string kod, int procenat)
        {
            if (!await db.Coupons.AnyAsync(c => c.Code == kod))
            {
                db.Coupons.Add(new Coupon
                {
                    Code = kod,
                    Percentage = procenat,
                    IsActive = true
                });
            }
        }

        private static string ZadaciZaPredmet(string predmet)
        {
            return predmet switch
            {
                "Osnove lean proizvodnje" => "1. Nabroj osam vrsta otpada.\n2. Primeni 5S na studentski radni sto.\n3. Predloži jedno unapređenje procesa učenja.",
                "Inženjerstvo usluga" => "1. Nacrtaj putanju korisnika biblioteke.\n2. Odredi tri tačke kontakta sa uslugom.\n3. Napravi kratak service blueprint.",
                "Verovatnoća" => "1. Izračunaj verovatnoću zbira 7 na dve kockice.\n2. Objasni uslovnu verovatnoću na primeru.\n3. Reši jedan primer sa nezavisnim događajima.",
                "Statistika" => "1. Izračunaj srednju vrednost za 6, 8, 10, 12.\n2. Odredi medijanu istog niza.\n3. Nacrtaj jednostavan histogram.",
                "Sociologija rada" => "1. Uporedi formalnu i neformalnu grupu.\n2. Analiziraj motivaciju u studentskom timu.\n3. Navedi primer organizacione kulture.",
                "Engleski jezik – stručni" => "1. Prevedi pet poslovnih izraza.\n2. Napiši kratak e-mail za zakazivanje sastanka.\n3. Napravi dijalog telefonskog razgovora.",
                "Nemački jezik – stručni" => "1. Prevedi pet izraza iz poslovnog nemačkog.\n2. Napiši kratak Termin-E-Mail.\n3. Dopuni dijalog na sastanku.",
                "Osnove industrijskog inženjerstva" => "1. Izračunaj produktivnost na datom primeru.\n2. Podeli radnu operaciju na elemente.\n3. Predloži merenje norme vremena.",
                "Upravljanje procesima rada" => "1. Nacrtaj tok jednog radnog procesa.\n2. Označi aktivnosti koje ne dodaju vrednost.\n3. Predloži poboljšanje toka procesa.",
                "Principi menadžmenta" => "1. Objasni četiri funkcije menadžmenta.\n2. Napiši tri SMART cilja.\n3. Napravi plan projekta od jedne nedelje.",
                "Organizacija datoteka" => "1. Uporedi sekvencijalnu i direktnu organizaciju.\n2. Nacrtaj primer indeksne datoteke.\n3. Objasni izbor ključa zapisa.",
                "Objektno orijentisane informacione tehnologije" => "1. Napravi klasu Student u C#-u.\n2. Dodaj jedan konstruktor i metodu.\n3. Prikaži nasleđivanje na sopstvenom primeru.",
                "Upravljanje informacionim sistemima" => "1. Odredi učesnike jednog informacionog sistema.\n2. Nacrtaj tok podataka.\n3. Analiziraj koristi i rizike novog sistema.",
                "Ljudski resursi" => "1. Napiši opis studentskog radnog mesta.\n2. Osmisli pet pitanja za intervju.\n3. Predloži tri načina motivacije tima.",
                "Poslovno komuniciranje" => "1. Preformuliši nejasan e-mail.\n2. Napiši poziv za sastanak.\n3. Daj primer aktivnog slušanja.",
                _ => "1. Ponovi ključne pojmove.\n2. Reši jedan praktičan primer.\n3. Proveri rešenje i zabeleži greške."
            };
        }

        private sealed record PredmetZaSeed(
            string Naziv,
            string Slika,
            string PrviNaslov,
            string DrugiNaslov);
    }
}
