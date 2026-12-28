using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Data;
using RestaurantManagement.Models;

namespace RestaurantManagement.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            var hasNewEmployees = await context.Employes.AnyAsync(e => e.Email == "ayoub@resto.ma");
            var hasFiveFactures = await context.Factures.CountAsync() >= 5;

            if (hasNewEmployees && hasFiveFactures)
            {
                // Shift any stale demo records to DateTime.Today so every page stays live on launch
                var changed = false;
                var todayStart = DateTime.Today;
                var todayOnly = DateOnly.FromDateTime(todayStart);

                var oldFactures = await context.Factures.Where(f => f.DateEmission < todayStart).ToListAsync();
                foreach (var f in oldFactures)
                {
                    f.DateEmission = todayStart.Add(f.DateEmission.TimeOfDay);
                    changed = true;
                }

                var oldCommandes = await context.Commandes.Where(c => c.DateHeure < todayStart).ToListAsync();
                foreach (var c in oldCommandes)
                {
                    c.DateHeure = todayStart.Add(c.DateHeure.TimeOfDay);
                    changed = true;
                }

                var oldReservations = await context.Reservations.Where(r => r.DateHeure < todayStart).ToListAsync();
                foreach (var r in oldReservations)
                {
                    r.DateHeure = todayStart.Add(r.DateHeure.TimeOfDay);
                    changed = true;
                }

                var oldMouvements = await context.MouvementsStock.Where(m => m.DateMouvement < todayStart).ToListAsync();
                foreach (var m in oldMouvements)
                {
                    m.DateMouvement = todayStart.Add(m.DateMouvement.TimeOfDay);
                    changed = true;
                }

                var oldPlannings = await context.Plannings.Where(p => p.DateShift < todayOnly).ToListAsync();
                foreach (var p in oldPlannings)
                {
                    p.DateShift = todayOnly;
                    changed = true;
                }

                var oldTaches = await context.Taches.Where(t => t.DateEcheance < todayStart).ToListAsync();
                foreach (var t in oldTaches)
                {
                    t.DateEcheance = todayStart.Add(t.DateEcheance.TimeOfDay);
                    changed = true;
                }

                // Ensure exactly Safran pur & Amandes grillées trigger 2 active low-stock alerts
                var safranDb = await context.Ingredients.FirstOrDefaultAsync(i => i.Nom == "Safran pur");
                if (safranDb != null && (safranDb.QuantiteStock > safranDb.SeuilAlerte || safranDb.SeuilAlerte != 0.05))
                {
                    safranDb.QuantiteStock = 0.04;
                    safranDb.SeuilAlerte = 0.05;
                    changed = true;
                }

                var amandesDb = await context.Ingredients.FirstOrDefaultAsync(i => i.Nom == "Amandes grillées");
                if (amandesDb != null && (amandesDb.QuantiteStock > amandesDb.SeuilAlerte || amandesDb.SeuilAlerte != 1.0))
                {
                    amandesDb.QuantiteStock = 0.8;
                    amandesDb.SeuilAlerte = 1.0;
                    changed = true;
                }

                if (changed)
                    await context.SaveChangesAsync();

                return;
            }

            // If legacy demo data exists from an earlier run, reset operational tables cleanly
            if (await context.Employes.AnyAsync())
            {
                context.Factures.RemoveRange(context.Factures);
                context.LignesCommande.RemoveRange(context.LignesCommande);
                context.Commandes.RemoveRange(context.Commandes);
                context.Reservations.RemoveRange(context.Reservations);
                context.Plannings.RemoveRange(context.Plannings);
                context.Taches.RemoveRange(context.Taches);
                context.Employes.RemoveRange(context.Employes);
                await context.SaveChangesAsync();
            }

            var passwordHash = BCrypt.Net.BCrypt.HashPassword("Demo123!");
            var today = DateOnly.FromDateTime(DateTime.Today);

            // 1. 5 Employees (exact names requested)
            var ayoub = new Employe
            {
                Prenom = "Ayoub",
                Nom = "",
                Telephone = "0661-102030",
                Email = "ayoub@resto.ma",
                MotDePasseHash = passwordHash,
                Role = RoleEmploye.GERANT,
                TauxHoraire = 120.0,
                Actif = true
            };
            var ikram = new Employe
            {
                Prenom = "Ikram",
                Nom = "",
                Telephone = "0662-203040",
                Email = "ikram@resto.ma",
                MotDePasseHash = passwordHash,
                Role = RoleEmploye.CAISSIER,
                TauxHoraire = 65.0,
                Actif = true
            };
            var adam = new Employe
            {
                Prenom = "Adam",
                Nom = "",
                Telephone = "0663-304050",
                Email = "adam@resto.ma",
                MotDePasseHash = passwordHash,
                Role = RoleEmploye.SERVEUR,
                TauxHoraire = 55.0,
                Actif = true
            };
            var saad = new Employe
            {
                Prenom = "Saad",
                Nom = "",
                Telephone = "0664-405060",
                Email = "saad@resto.ma",
                MotDePasseHash = passwordHash,
                Role = RoleEmploye.CUISINIER,
                TauxHoraire = 75.0,
                Actif = true
            };
            var aymane = new Employe
            {
                Prenom = "Aymane",
                Nom = "",
                Telephone = "0665-506070",
                Email = "aymane@resto.ma",
                MotDePasseHash = passwordHash,
                Role = RoleEmploye.SERVEUR,
                TauxHoraire = 55.0,
                Actif = true
            };

            context.Employes.AddRange(ayoub, ikram, adam, saad, aymane);
            await context.SaveChangesAsync();

            // Plannings
            context.Plannings.AddRange(
                new Planning { EmployeId = ayoub.IdEmploye, DateShift = today, HeureDebut = new TimeOnly(9, 0), HeureFin = new TimeOnly(18, 0), PosteAssigne = "Direction & Pilotage" },
                new Planning { EmployeId = ikram.IdEmploye, DateShift = today, HeureDebut = new TimeOnly(11, 30), HeureFin = new TimeOnly(22, 30), PosteAssigne = "Caisse & Facturation" },
                new Planning { EmployeId = adam.IdEmploye, DateShift = today, HeureDebut = new TimeOnly(11, 30), HeureFin = new TimeOnly(22, 30), PosteAssigne = "Salle Principale" },
                new Planning { EmployeId = saad.IdEmploye, DateShift = today, HeureDebut = new TimeOnly(10, 0), HeureFin = new TimeOnly(22, 0), PosteAssigne = "Cuisine Chaude" },
                new Planning { EmployeId = aymane.IdEmploye, DateShift = today, HeureDebut = new TimeOnly(12, 0), HeureFin = new TimeOnly(23, 0), PosteAssigne = "Terrasse" }
            );

            // Tasks
            context.Taches.AddRange(
                new Tache { EmployeId = saad.IdEmploye, Titre = "Mise en place tajines", Description = "Préparer les marinades et légumes pour le service du soir", DateEcheance = DateTime.Today.AddHours(18), Statut = StatutTache.EN_COURS },
                new Tache { EmployeId = adam.IdEmploye, Titre = "Dressage Salle Principale", Description = "Vérifier les couverts et cartes sur les tables 1 à 4", DateEcheance = DateTime.Today.AddHours(19), Statut = StatutTache.A_FAIRE },
                new Tache { EmployeId = aymane.IdEmploye, Titre = "Mise en place Terrasse", Description = "Préparer les tables extérieures pour le service du soir", DateEcheance = DateTime.Today.AddHours(19), Statut = StatutTache.A_FAIRE },
                new Tache { EmployeId = ikram.IdEmploye, Titre = "Vérification fond de caisse", Description = "Contrôler le tiroir-caisse et les terminaux CB", DateEcheance = DateTime.Today.AddHours(16), Statut = StatutTache.TERMINEE }
            );

            // 2. Tables (seed only if missing)
            List<TableRestaurant> tables;
            if (!await context.TablesRestaurant.AnyAsync())
            {
                tables = new List<TableRestaurant>
                {
                    new() { Numero = 1, Capacite = 2, Zone = "Salle Principale", Statut = StatutTable.LIBRE },
                    new() { Numero = 2, Capacite = 4, Zone = "Salle Principale", Statut = StatutTable.OCCUPEE },
                    new() { Numero = 3, Capacite = 4, Zone = "Salle Principale", Statut = StatutTable.OCCUPEE },
                    new() { Numero = 4, Capacite = 6, Zone = "Salle Principale", Statut = StatutTable.RESERVEE },
                    new() { Numero = 5, Capacite = 2, Zone = "Terrasse", Statut = StatutTable.LIBRE },
                    new() { Numero = 6, Capacite = 4, Zone = "Terrasse", Statut = StatutTable.A_NETTOYER },
                    new() { Numero = 7, Capacite = 4, Zone = "Terrasse", Statut = StatutTable.LIBRE },
                    new() { Numero = 8, Capacite = 8, Zone = "Terrasse", Statut = StatutTable.RESERVEE }
                };
                context.TablesRestaurant.AddRange(tables);
                await context.SaveChangesAsync();
            }
            else
            {
                tables = await context.TablesRestaurant.OrderBy(t => t.Numero).ToListAsync();
            }

            // 3. 4 Reservations (only John Doe, Jane Doe, Ayoub, Ikram, Adam, Saad, Aymane)
            context.Reservations.AddRange(
                new Reservation
                {
                    TableRestaurantId = tables[3].IdTable,
                    NomClient = "John Doe",
                    TelephoneClient = "0665-998877",
                    DateHeure = DateTime.Today.AddHours(20),
                    NbPersonnes = 5,
                    Statut = "CONFIRMEE"
                },
                new Reservation
                {
                    TableRestaurantId = tables[7].IdTable,
                    NomClient = "Jane Doe",
                    TelephoneClient = "0666-112233",
                    DateHeure = DateTime.Today.AddHours(21),
                    NbPersonnes = 6,
                    Statut = "CONFIRMEE"
                },
                new Reservation
                {
                    TableRestaurantId = tables[0].IdTable,
                    NomClient = "Ayoub",
                    TelephoneClient = "0661-102030",
                    DateHeure = DateTime.Today.AddHours(19).AddMinutes(30),
                    NbPersonnes = 2,
                    Statut = "EN_ATTENTE"
                },
                new Reservation
                {
                    TableRestaurantId = tables[4].IdTable,
                    NomClient = "Ikram",
                    TelephoneClient = "0662-203040",
                    DateHeure = DateTime.Today.AddDays(1).AddHours(13),
                    NbPersonnes = 2,
                    Statut = "EN_ATTENTE"
                }
            );

            // 4. 12 Raw Ingredients (seed only if missing)
            if (!await context.Ingredients.AnyAsync())
            {
                var poulet = new Ingredient { Nom = "Poulet fermier", QuantiteStock = 25.0, SeuilAlerte = 5.0, UniteMesure = "kg", CoutUnitaire = 42.0 };
                var boeuf = new Ingredient { Nom = "Viande de bœuf", QuantiteStock = 18.0, SeuilAlerte = 4.0, UniteMesure = "kg", CoutUnitaire = 95.0 };
                var semoule = new Ingredient { Nom = "Semoule fine", QuantiteStock = 30.0, SeuilAlerte = 6.0, UniteMesure = "kg", CoutUnitaire = 14.0 };
                var tomates = new Ingredient { Nom = "Tomates fraîches", QuantiteStock = 20.0, SeuilAlerte = 5.0, UniteMesure = "kg", CoutUnitaire = 8.0 };
                var oignons = new Ingredient { Nom = "Oignons", QuantiteStock = 22.0, SeuilAlerte = 5.0, UniteMesure = "kg", CoutUnitaire = 6.0 };
                var huileOlive = new Ingredient { Nom = "Huile d'olive extra", QuantiteStock = 15.0, SeuilAlerte = 3.0, UniteMesure = "L", CoutUnitaire = 65.0 };
                var citronsConfits = new Ingredient { Nom = "Citrons confits", QuantiteStock = 6.0, SeuilAlerte = 2.0, UniteMesure = "kg", CoutUnitaire = 35.0 };
                var safran = new Ingredient { Nom = "Safran pur", QuantiteStock = 0.04, SeuilAlerte = 0.05, UniteMesure = "kg", CoutUnitaire = 12000.0 };
                var menthe = new Ingredient { Nom = "Menthe fraîche", QuantiteStock = 40.0, SeuilAlerte = 10.0, UniteMesure = "botte", CoutUnitaire = 3.0 };
                var theVert = new Ingredient { Nom = "Thé vert Gunpowder", QuantiteStock = 8.0, SeuilAlerte = 1.5, UniteMesure = "kg", CoutUnitaire = 80.0 };
                var amandes = new Ingredient { Nom = "Amandes grillées", QuantiteStock = 0.8, SeuilAlerte = 1.0, UniteMesure = "kg", CoutUnitaire = 110.0 };
                var oranges = new Ingredient { Nom = "Oranges à jus", QuantiteStock = 35.0, SeuilAlerte = 8.0, UniteMesure = "kg", CoutUnitaire = 9.0 };

                context.Ingredients.AddRange(
                    poulet, boeuf, semoule, tomates, oignons, huileOlive,
                    citronsConfits, safran, menthe, theVert, amandes, oranges
                );
                await context.SaveChangesAsync();

                // 8 Dishes
                var saladeMarocaine = new Plat { Nom = "Salade Marocaine", Description = "Tomates, oignons, poivrons grillés et huile d'olive", Categorie = "Entrées", PrixVente = 45.0, Disponible = true };
                var briouates = new Plat { Nom = "Briouates au Poulet", Description = "Feuilletés croustillants au poulet et amandes", Categorie = "Entrées", PrixVente = 60.0, Disponible = true };
                var tajinePoulet = new Plat { Nom = "Tajine Poulet Citron Confit", Description = "Poulet fermier mijoté aux citrons confits et safran", Categorie = "Plats", PrixVente = 110.0, Disponible = true };
                var couscousRoyal = new Plat { Nom = "Couscous Royal", Description = "Semoule fine, bœuf, poulet et légumes de saison", Categorie = "Plats", PrixVente = 135.0, Disponible = true };
                var tajineBoeufPruneaux = new Plat { Nom = "Tajine Bœuf aux Amandes", Description = "Bœuf fondant caramélisé aux oignons et amandes", Categorie = "Plats", PrixVente = 130.0, Disponible = true };
                var pastillaLait = new Plat { Nom = "Pastilla au Lait & Amandes", Description = "Feuilles de pastilla croustillantes, crème et amandes", Categorie = "Desserts", PrixVente = 55.0, Disponible = true };
                var saladeOranges = new Plat { Nom = "Oranges à la Cannelle", Description = "Oranges fraîches tranchées et fleur d'oranger", Categorie = "Desserts", PrixVente = 35.0, Disponible = true };
                var theMenthe = new Plat { Nom = "Thé à la Menthe", Description = "Thé vert traditionnel infusé à la menthe fraîche", Categorie = "Boissons", PrixVente = 25.0, Disponible = true };

                context.Plats.AddRange(
                    saladeMarocaine, briouates, tajinePoulet, couscousRoyal,
                    tajineBoeufPruneaux, pastillaLait, saladeOranges, theMenthe
                );
                await context.SaveChangesAsync();

                context.CompositionsPlat.AddRange(
                    new CompositionPlat { PlatId = saladeMarocaine.IdPlat, IngredientId = tomates.IdIngredient, QuantiteNecessaire = 0.25, Unite = "kg" },
                    new CompositionPlat { PlatId = saladeMarocaine.IdPlat, IngredientId = oignons.IdIngredient, QuantiteNecessaire = 0.10, Unite = "kg" },
                    new CompositionPlat { PlatId = saladeMarocaine.IdPlat, IngredientId = huileOlive.IdIngredient, QuantiteNecessaire = 0.03, Unite = "L" },

                    new CompositionPlat { PlatId = briouates.IdPlat, IngredientId = poulet.IdIngredient, QuantiteNecessaire = 0.20, Unite = "kg" },
                    new CompositionPlat { PlatId = briouates.IdPlat, IngredientId = amandes.IdIngredient, QuantiteNecessaire = 0.05, Unite = "kg" },
                    new CompositionPlat { PlatId = briouates.IdPlat, IngredientId = oignons.IdIngredient, QuantiteNecessaire = 0.08, Unite = "kg" },

                    new CompositionPlat { PlatId = tajinePoulet.IdPlat, IngredientId = poulet.IdIngredient, QuantiteNecessaire = 0.45, Unite = "kg" },
                    new CompositionPlat { PlatId = tajinePoulet.IdPlat, IngredientId = citronsConfits.IdIngredient, QuantiteNecessaire = 0.10, Unite = "kg" },
                    new CompositionPlat { PlatId = tajinePoulet.IdPlat, IngredientId = safran.IdIngredient, QuantiteNecessaire = 0.002, Unite = "kg" },
                    new CompositionPlat { PlatId = tajinePoulet.IdPlat, IngredientId = huileOlive.IdIngredient, QuantiteNecessaire = 0.05, Unite = "L" },

                    new CompositionPlat { PlatId = couscousRoyal.IdPlat, IngredientId = semoule.IdIngredient, QuantiteNecessaire = 0.30, Unite = "kg" },
                    new CompositionPlat { PlatId = couscousRoyal.IdPlat, IngredientId = boeuf.IdIngredient, QuantiteNecessaire = 0.25, Unite = "kg" },
                    new CompositionPlat { PlatId = couscousRoyal.IdPlat, IngredientId = poulet.IdIngredient, QuantiteNecessaire = 0.25, Unite = "kg" },
                    new CompositionPlat { PlatId = couscousRoyal.IdPlat, IngredientId = tomates.IdIngredient, QuantiteNecessaire = 0.15, Unite = "kg" },

                    new CompositionPlat { PlatId = tajineBoeufPruneaux.IdPlat, IngredientId = boeuf.IdIngredient, QuantiteNecessaire = 0.40, Unite = "kg" },
                    new CompositionPlat { PlatId = tajineBoeufPruneaux.IdPlat, IngredientId = oignons.IdIngredient, QuantiteNecessaire = 0.15, Unite = "kg" },
                    new CompositionPlat { PlatId = tajineBoeufPruneaux.IdPlat, IngredientId = amandes.IdIngredient, QuantiteNecessaire = 0.08, Unite = "kg" },

                    new CompositionPlat { PlatId = pastillaLait.IdPlat, IngredientId = amandes.IdIngredient, QuantiteNecessaire = 0.10, Unite = "kg" },
                    new CompositionPlat { PlatId = saladeOranges.IdPlat, IngredientId = oranges.IdIngredient, QuantiteNecessaire = 0.35, Unite = "kg" },
                    new CompositionPlat { PlatId = theMenthe.IdPlat, IngredientId = theVert.IdIngredient, QuantiteNecessaire = 0.02, Unite = "kg" },
                    new CompositionPlat { PlatId = theMenthe.IdPlat, IngredientId = menthe.IdIngredient, QuantiteNecessaire = 1.0, Unite = "botte" }
                );

                // Promotions
                var promoMidi = new Promotion
                {
                    Code = "MIDI15",
                    Libelle = "Formule Midi -15%",
                    PourcentageRemise = 15.0,
                    MontantFixeRemise = 0,
                    DateDebut = today.AddDays(-15),
                    DateFin = today.AddDays(60),
                    Active = true
                };
                var promoBienvenue = new Promotion
                {
                    Code = "BIENVENUE20",
                    Libelle = "Offre Bienvenue -20 DH",
                    PourcentageRemise = 0,
                    MontantFixeRemise = 20.0,
                    DateDebut = today.AddDays(-15),
                    DateFin = today.AddDays(90),
                    Active = true
                };
                promoMidi.PlatsCibles.Add(tajinePoulet);
                promoMidi.PlatsCibles.Add(couscousRoyal);
                context.Promotions.AddRange(promoMidi, promoBienvenue);
                await context.SaveChangesAsync();
            }

            var plats = await context.Plats.OrderBy(p => p.IdPlat).ToListAsync();
            var promotions = await context.Promotions.ToListAsync();
            var pSalade = plats.First(p => p.Nom.Contains("Salade"));
            var pBriouates = plats.First(p => p.Nom.Contains("Briouates"));
            var pTajinePoulet = plats.First(p => p.Nom.Contains("Tajine Poulet"));
            var pCouscous = plats.First(p => p.Nom.Contains("Couscous"));
            var pTajineBoeuf = plats.First(p => p.Nom.Contains("Tajine Bœuf"));
            var pPastilla = plats.First(p => p.Nom.Contains("Pastilla"));
            var pThe = plats.First(p => p.Nom.Contains("Thé"));

            var promo15 = promotions.FirstOrDefault(p => p.Code == "MIDI15");
            var promo20 = promotions.FirstOrDefault(p => p.Code == "BIENVENUE20");

            // 5. 5 Already-Paid Orders + Factures across today's service hours (10:15, 11:05, 12:20, 13:10, 14:05)
            var cmdPayee1 = new Commande
            {
                NumeroTicket = "CMD-2026-0001",
                DateHeure = DateTime.Today.AddHours(10).AddMinutes(5),
                Type = TypeCommande.SUR_PLACE,
                Statut = StatutCommande.PAYEE,
                NotesGenerales = "Client : John Doe",
                EmployeId = adam.IdEmploye,
                TableRestaurantId = tables[0].IdTable,
                Lignes = new List<LigneCommande>
                {
                    new() { PlatId = pTajinePoulet.IdPlat, Quantite = 2, PrixUnitaireApplique = pTajinePoulet.PrixVente, PreferencesClient = "" },
                    new() { PlatId = pThe.IdPlat, Quantite = 2, PrixUnitaireApplique = pThe.PrixVente, PreferencesClient = "" }
                }
            };

            var cmdPayee2 = new Commande
            {
                NumeroTicket = "CMD-2026-0002",
                DateHeure = DateTime.Today.AddHours(10).AddMinutes(55),
                Type = TypeCommande.SUR_PLACE,
                Statut = StatutCommande.PAYEE,
                NotesGenerales = "Client : Jane Doe",
                EmployeId = aymane.IdEmploye,
                TableRestaurantId = tables[4].IdTable,
                Lignes = new List<LigneCommande>
                {
                    new() { PlatId = pBriouates.IdPlat, Quantite = 2, PrixUnitaireApplique = pBriouates.PrixVente, PreferencesClient = "" },
                    new() { PlatId = pCouscous.IdPlat, Quantite = 2, PrixUnitaireApplique = pCouscous.PrixVente, PreferencesClient = "Sauce à part" }
                }
            };

            var cmdPayee3 = new Commande
            {
                NumeroTicket = "CMD-2026-0003",
                DateHeure = DateTime.Today.AddHours(12).AddMinutes(10),
                Type = TypeCommande.A_EMPORTER,
                Statut = StatutCommande.PAYEE,
                NotesGenerales = "À emporter pour Adam",
                EmployeId = adam.IdEmploye,
                TableRestaurantId = null,
                Lignes = new List<LigneCommande>
                {
                    new() { PlatId = pTajineBoeuf.IdPlat, Quantite = 1, PrixUnitaireApplique = pTajineBoeuf.PrixVente, PreferencesClient = "" },
                    new() { PlatId = pPastilla.IdPlat, Quantite = 2, PrixUnitaireApplique = pPastilla.PrixVente, PreferencesClient = "" }
                }
            };

            var cmdPayee4 = new Commande
            {
                NumeroTicket = "CMD-2026-0004",
                DateHeure = DateTime.Today.AddHours(13).AddMinutes(0),
                Type = TypeCommande.SUR_PLACE,
                Statut = StatutCommande.PAYEE,
                NotesGenerales = "Déjeuner Terrasse — Saad",
                EmployeId = aymane.IdEmploye,
                TableRestaurantId = tables[6].IdTable,
                Lignes = new List<LigneCommande>
                {
                    new() { PlatId = pSalade.IdPlat, Quantite = 2, PrixUnitaireApplique = pSalade.PrixVente, PreferencesClient = "" },
                    new() { PlatId = pTajinePoulet.IdPlat, Quantite = 1, PrixUnitaireApplique = pTajinePoulet.PrixVente, PreferencesClient = "" },
                    new() { PlatId = pThe.IdPlat, Quantite = 2, PrixUnitaireApplique = pThe.PrixVente, PreferencesClient = "Peu sucré" }
                }
            };

            var cmdPayee5 = new Commande
            {
                NumeroTicket = "CMD-2026-0005",
                DateHeure = DateTime.Today.AddHours(13).AddMinutes(55),
                Type = TypeCommande.SUR_PLACE,
                Statut = StatutCommande.PAYEE,
                NotesGenerales = "Service midi — Ikram",
                EmployeId = adam.IdEmploye,
                TableRestaurantId = tables[0].IdTable,
                Lignes = new List<LigneCommande>
                {
                    new() { PlatId = pCouscous.IdPlat, Quantite = 1, PrixUnitaireApplique = pCouscous.PrixVente, PreferencesClient = "" },
                    new() { PlatId = pPastilla.IdPlat, Quantite = 1, PrixUnitaireApplique = pPastilla.PrixVente, PreferencesClient = "" },
                    new() { PlatId = pThe.IdPlat, Quantite = 2, PrixUnitaireApplique = pThe.PrixVente, PreferencesClient = "" }
                }
            };

            // 3 Active Orders across Kitchen & Checkout stages (SERVIE on T-02, EN_PREPARATION on T-03, EN_ATTENTE À Emporter)
            var cmdCaisse = new Commande
            {
                NumeroTicket = "CMD-2026-0006",
                DateHeure = DateTime.Now.AddMinutes(-28),
                Type = TypeCommande.SUR_PLACE,
                Statut = StatutCommande.SERVIE,
                NotesGenerales = "Client : John Doe",
                EmployeId = adam.IdEmploye,
                TableRestaurantId = tables[1].IdTable,
                Lignes = new List<LigneCommande>
                {
                    new() { PlatId = pTajinePoulet.IdPlat, Quantite = 2, PrixUnitaireApplique = pTajinePoulet.PrixVente, PreferencesClient = "Sans olives" },
                    new() { PlatId = pThe.IdPlat, Quantite = 2, PrixUnitaireApplique = pThe.PrixVente, PreferencesClient = "Peu sucré" }
                }
            };

            var cmdCuisinePrep = new Commande
            {
                NumeroTicket = "CMD-2026-0007",
                DateHeure = DateTime.Now.AddMinutes(-14),
                Type = TypeCommande.SUR_PLACE,
                Statut = StatutCommande.EN_PREPARATION,
                NotesGenerales = "Client : Jane Doe",
                EmployeId = aymane.IdEmploye,
                TableRestaurantId = tables[2].IdTable,
                Lignes = new List<LigneCommande>
                {
                    new() { PlatId = pSalade.IdPlat, Quantite = 2, PrixUnitaireApplique = pSalade.PrixVente, PreferencesClient = "" },
                    new() { PlatId = pCouscous.IdPlat, Quantite = 2, PrixUnitaireApplique = pCouscous.PrixVente, PreferencesClient = "Sauce à part" },
                    new() { PlatId = pPastilla.IdPlat, Quantite = 1, PrixUnitaireApplique = pPastilla.PrixVente, PreferencesClient = "" }
                }
            };

            var cmdCuisineAttente = new Commande
            {
                NumeroTicket = "CMD-2026-0008",
                DateHeure = DateTime.Now.AddMinutes(-6),
                Type = TypeCommande.A_EMPORTER,
                Statut = StatutCommande.EN_ATTENTE,
                NotesGenerales = "À emporter — Ayoub",
                EmployeId = adam.IdEmploye,
                TableRestaurantId = null,
                Lignes = new List<LigneCommande>
                {
                    new() { PlatId = pBriouates.IdPlat, Quantite = 1, PrixUnitaireApplique = pBriouates.PrixVente, PreferencesClient = "ALLERGIE ARACHIDES" },
                    new() { PlatId = pTajineBoeuf.IdPlat, Quantite = 1, PrixUnitaireApplique = pTajineBoeuf.PrixVente, PreferencesClient = "Bien cuit" }
                }
            };

            context.Commandes.AddRange(cmdPayee1, cmdPayee2, cmdPayee3, cmdPayee4, cmdPayee5, cmdCaisse, cmdCuisinePrep, cmdCuisineAttente);
            await context.SaveChangesAsync();

            var f1 = new Facture
            {
                CommandeId = cmdPayee1.IdCommande,
                PromotionId = promo15?.IdPromotion,
                NumeroFacture = "FAC-2026-0001",
                DateEmission = DateTime.Today.AddHours(10).AddMinutes(15),
                MontantHT = cmdPayee1.CalculerSousTotal(),
                TauxTVA = 0.10,
                MontantRemise = promo15 != null ? promo15.CalculerReduction(cmdPayee1.CalculerSousTotal()) : 0,
                ModePaiement = ModePaiement.CARTE_BANCAIRE
            };
            f1.CalculerTotalTTC();

            var f2 = new Facture
            {
                CommandeId = cmdPayee2.IdCommande,
                PromotionId = null,
                NumeroFacture = "FAC-2026-0002",
                DateEmission = DateTime.Today.AddHours(11).AddMinutes(5),
                MontantHT = cmdPayee2.CalculerSousTotal(),
                TauxTVA = 0.10,
                MontantRemise = 0,
                ModePaiement = ModePaiement.ESPECES
            };
            f2.CalculerTotalTTC();

            var f3 = new Facture
            {
                CommandeId = cmdPayee3.IdCommande,
                PromotionId = promo20?.IdPromotion,
                NumeroFacture = "FAC-2026-0003",
                DateEmission = DateTime.Today.AddHours(12).AddMinutes(20),
                MontantHT = cmdPayee3.CalculerSousTotal(),
                TauxTVA = 0.10,
                MontantRemise = promo20 != null ? promo20.CalculerReduction(cmdPayee3.CalculerSousTotal()) : 0,
                ModePaiement = ModePaiement.MOBILE
            };
            f3.CalculerTotalTTC();

            var f4 = new Facture
            {
                CommandeId = cmdPayee4.IdCommande,
                PromotionId = null,
                NumeroFacture = "FAC-2026-0004",
                DateEmission = DateTime.Today.AddHours(13).AddMinutes(10),
                MontantHT = cmdPayee4.CalculerSousTotal(),
                TauxTVA = 0.10,
                MontantRemise = 0,
                ModePaiement = ModePaiement.ESPECES
            };
            f4.CalculerTotalTTC();

            var f5 = new Facture
            {
                CommandeId = cmdPayee5.IdCommande,
                PromotionId = null,
                NumeroFacture = "FAC-2026-0005",
                DateEmission = DateTime.Today.AddHours(14).AddMinutes(5),
                MontantHT = cmdPayee5.CalculerSousTotal(),
                TauxTVA = 0.10,
                MontantRemise = 0,
                ModePaiement = ModePaiement.CARTE_BANCAIRE
            };
            f5.CalculerTotalTTC();

            context.Factures.AddRange(f1, f2, f3, f4, f5);

            if (!await context.MouvementsStock.AnyAsync())
            {
                var ingPoulet = await context.Ingredients.FirstOrDefaultAsync(i => i.Nom == "Poulet fermier");
                var ingMenthe = await context.Ingredients.FirstOrDefaultAsync(i => i.Nom == "Menthe fraîche");
                var ingSafran = await context.Ingredients.FirstOrDefaultAsync(i => i.Nom == "Safran pur");
                var ingAmandes = await context.Ingredients.FirstOrDefaultAsync(i => i.Nom == "Amandes grillées");
                if (ingPoulet != null)
                {
                    context.MouvementsStock.Add(new MouvementStock
                    {
                        IngredientId = ingPoulet.IdIngredient,
                        DateMouvement = DateTime.Today.AddHours(8).AddMinutes(15),
                        TypeMouvement = "ENTREE_ACHAT",
                        Quantite = 10.0,
                        Motif = "Livraison matinale marché"
                    });
                }
                if (ingMenthe != null)
                {
                    context.MouvementsStock.Add(new MouvementStock
                    {
                        IngredientId = ingMenthe.IdIngredient,
                        DateMouvement = DateTime.Today.AddHours(9).AddMinutes(10),
                        TypeMouvement = "ENTREE_ACHAT",
                        Quantite = 20.0,
                        Motif = "Réapprovisionnement herbes fraîches"
                    });
                }
                if (ingSafran != null)
                {
                    context.MouvementsStock.Add(new MouvementStock
                    {
                        IngredientId = ingSafran.IdIngredient,
                        DateMouvement = DateTime.Today.AddHours(11).AddMinutes(45),
                        TypeMouvement = "SORTIE_VENTE",
                        Quantite = 0.015,
                        Motif = "Service déjeuner (CMD-2026-0001..0005)"
                    });
                }
                if (ingAmandes != null)
                {
                    context.MouvementsStock.Add(new MouvementStock
                    {
                        IngredientId = ingAmandes.IdIngredient,
                        DateMouvement = DateTime.Today.AddHours(13).AddMinutes(20),
                        TypeMouvement = "SORTIE_VENTE",
                        Quantite = 0.35,
                        Motif = "Service pâtisserie & tajines"
                    });
                }
            }

            await context.SaveChangesAsync();
        }
    }
}
