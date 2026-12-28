using System.ComponentModel.DataAnnotations;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace RestaurantManagement.Models
{
    public class Facture
    {
        [Key]
        public int IdFacture { get; set; }

        public int CommandeId { get; set; }
        public Commande? Commande { get; set; }

        public int? PromotionId { get; set; }
        public Promotion? Promotion { get; set; }

        [Required, MaxLength(50)]
        public string NumeroFacture { get; set; } = string.Empty;

        public DateTime DateEmission { get; set; } = DateTime.Now;

        public double MontantHT { get; set; }

        public double TauxTVA { get; set; } = 0.10;

        public double MontantRemise { get; set; }

        public double MontantTTC { get; set; }

        public ModePaiement ModePaiement { get; set; }

        // Domain methods (UML)
        public double CalculerTotalTTC()
        {
            var baseImposable = Math.Max(0, MontantHT - MontantRemise);
            MontantTTC = Math.Round(baseImposable * (1.0 + TauxTVA), 2);
            return MontantTTC;
        }

        public byte[] GenererPDF()
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(2, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(x => x.FontSize(11).FontColor(Colors.Grey.Darken4));

                    page.Header().Column(col =>
                    {
                        col.Item().Row(row =>
                        {
                            row.RelativeItem().Column(left =>
                            {
                                left.Item().Text("LE PALAIS MAROCAIN").Bold().FontSize(18).FontColor(Colors.Brown.Darken3);
                                left.Item().Text("Restaurant Gastronomique").FontSize(10).FontColor(Colors.Grey.Darken1);
                            });

                            row.ConstantItem(200).AlignRight().Column(right =>
                            {
                                right.Item().Text($"FACTURE N° {NumeroFacture}").Bold().FontSize(14);
                                right.Item().Text($"Date : {DateEmission:dd/MM/yyyy HH:mm}").FontSize(10);
                                if (Commande != null)
                                {
                                    right.Item().Text($"Ticket : {Commande.NumeroTicket}").FontSize(10);
                                    right.Item().Text($"Type : {(Commande.Type == TypeCommande.SUR_PLACE ? "Sur place" : "À emporter")}").FontSize(10);
                                }
                            });
                        });
                        col.Item().PaddingVertical(8).LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                    });

                    page.Content().PaddingVertical(10).Column(col =>
                    {
                        if (Commande?.TableRestaurant != null)
                        {
                            col.Item().PaddingBottom(8).Text($"Table N° {Commande.TableRestaurant.Numero} ({Commande.TableRestaurant.Zone})").SemiBold();
                        }

                        col.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(4);
                                columns.ConstantColumn(60);
                                columns.ConstantColumn(90);
                                columns.ConstantColumn(90);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(6).Text("Plat").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignCenter().Text("Qté").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("P.U. (DH)").Bold();
                                header.Cell().Background(Colors.Grey.Lighten3).Padding(6).AlignRight().Text("Total (DH)").Bold();
                            });

                            if (Commande?.Lignes != null)
                            {
                                foreach (var ligne in Commande.Lignes)
                                {
                                    var nomPlat = ligne.Plat?.Nom ?? $"Plat #{ligne.PlatId}";
                                    var libelle = string.IsNullOrWhiteSpace(ligne.PreferencesClient)
                                        ? nomPlat
                                        : $"{nomPlat} ({ligne.PreferencesClient})";

                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).Text(libelle);
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignCenter().Text(ligne.Quantite.ToString());
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignRight().Text($"{ligne.PrixUnitaireApplique:F2}");
                                    table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten3).Padding(6).AlignRight().Text($"{ligne.CalculerMontant():F2}");
                                }
                            }
                        });

                        col.Item().PaddingTop(16).AlignRight().Width(240).Column(totaux =>
                        {
                            totaux.Item().Row(r =>
                            {
                                r.RelativeItem().Text("Sous-total HT :");
                                r.ConstantItem(90).AlignRight().Text($"{MontantHT:F2} DH");
                            });

                            if (MontantRemise > 0)
                            {
                                totaux.Item().Row(r =>
                                {
                                    var promoLabel = Promotion != null ? $"Remise ({Promotion.Code}) :" : "Remise :";
                                    r.RelativeItem().Text(promoLabel).FontColor(Colors.Green.Darken2);
                                    r.ConstantItem(90).AlignRight().Text($"-{MontantRemise:F2} DH").FontColor(Colors.Green.Darken2);
                                });
                            }

                            var baseImposable = Math.Max(0, MontantHT - MontantRemise);
                            var montantTva = Math.Round(baseImposable * TauxTVA, 2);

                            totaux.Item().Row(r =>
                            {
                                r.RelativeItem().Text($"TVA ({TauxTVA * 100:0}%) :");
                                r.ConstantItem(90).AlignRight().Text($"{montantTva:F2} DH");
                            });

                            totaux.Item().PaddingVertical(4).LineHorizontal(1).LineColor(Colors.Grey.Darken1);

                            totaux.Item().Row(r =>
                            {
                                r.RelativeItem().Text("TOTAL TTC :").Bold().FontSize(13);
                                r.ConstantItem(90).AlignRight().Text($"{MontantTTC:F2} DH").Bold().FontSize(13);
                            });

                            totaux.Item().PaddingTop(8).Row(r =>
                            {
                                r.RelativeItem().Text("Mode de paiement :").FontSize(10).FontColor(Colors.Grey.Darken1);
                                r.ConstantItem(110).AlignRight().Text(ModePaiement.ToString()).FontSize(10).SemiBold();
                            });
                        });
                    });

                    page.Footer().AlignCenter().Text("Merci de votre visite ! À bientôt au Palais Marocain.")
                        .FontSize(10).Italic().FontColor(Colors.Grey.Darken1);
                });
            });

            return document.GeneratePdf();
        }
    }
}
