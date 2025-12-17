using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using Restaurant.Data;
using Restaurant.ViewModels;

namespace Restaurant.Controllers
{
    [Authorize(Policy = "RequireEigenaar")]
    public class ReportsController : Controller
    {
        private readonly RestaurantContext _context;

        public ReportsController(RestaurantContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var filter = new ReportFilterViewModel
            {
                Type = ReportType.Reservaties,
                Period = PeriodType.Dag,
                From = DateTime.Today,
                To = DateTime.Today
            };

            var vm = new ReportViewModel
            {
                Filter = filter,
                HasData = false
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ReportFilterViewModel filter, string submit)
        {
            AdjustDatesByPeriod(filter);

            var vm = await GenerateReportAsync(filter);

            // Eerst PDF afhandelen, ongeacht HasData
            if (submit == "pdf")
            {
                var pdfBytes = GenerateReportPdf(vm);
                var fileName = $"rapport_{vm.Filter.Type}_{DateTime.Now:yyyyMMddHHmm}.pdf";
                return File(pdfBytes, "application/pdf", fileName);
            }

            if (!vm.HasData)
                ViewBag.Message = "Geen data beschikbaar voor de geselecteerde periode.";

            return View(vm);
        }

        private void AdjustDatesByPeriod(ReportFilterViewModel filter)
        {
            switch (filter.Period)
            {
                case PeriodType.Dag:
                    filter.To = filter.From;
                    break;

                case PeriodType.Week:
                    filter.To = filter.From.AddDays(6);
                    break;

                case PeriodType.Maand:
                    var start = new DateTime(filter.From.Year, filter.From.Month, 1);
                    filter.From = start;
                    filter.To = start.AddMonths(1).AddDays(-1);
                    break;
            }
        }

        private async Task<ReportViewModel> GenerateReportAsync(ReportFilterViewModel filter)
        {
            var vm = new ReportViewModel { Filter = filter };

            var from = filter.From.Date;
            var to = filter.To.Date;

            switch (filter.Type)
            {
                // RESERVATIES – som per dag (totaal aantal personen)
                case ReportType.Reservaties:
                    vm.Reservations = await _context.Reservaties
                        .Where(r => r.Datum >= from && r.Datum <= to)
                        .GroupBy(r => r.Datum.Date)
                        .Select(g => new ReservationReportRow
                        {
                            Date = g.Key,
                            Count = g.Sum(x => x.AantalPersonen)
                        })
                        .OrderBy(r => r.Date)
                        .ToListAsync();
                    break;

                // OMZET – som per dag
                case ReportType.Omzet:
                    vm.Revenues = await _context.Bestellingen
                        .Where(b => b.TijdstipBestelling.HasValue &&
                                    b.TijdstipBestelling.Value.Date >= from &&
                                    b.TijdstipBestelling.Value.Date <= to)
                        .Join(_context.PrijsProducten,
                            b => b.ProductId,
                            p => p.ProductId,
                            (b, p) => new
                            {
                                Date = b.TijdstipBestelling!.Value.Date,
                                Total = b.Aantal * p.Prijs
                            })
                        .GroupBy(x => x.Date)
                        .Select(g => new RevenueReportRow
                        {
                            Date = g.Key,
                            TotalRevenue = g.Sum(x => x.Total)
                        })
                        .OrderBy(r => r.Date)
                        .ToListAsync();
                    break;

                // FEEDBACK – tabel = alle reviews, grafiek = gemiddelde per dag
                case ReportType.Feedback:
                    var details = await _context.Reservaties
                        .Where(r => r.EvaluatieAantalSterren.HasValue &&
                                    r.Datum >= from &&
                                    r.Datum <= to)
                        .Select(r => new FeedbackReportRow
                        {
                            Date = r.Datum,
                            Rating = r.EvaluatieAantalSterren!.Value,
                            Comment = r.EvaluatieOpmerkingen ?? string.Empty
                        })
                        .OrderBy(f => f.Date)
                        .ToListAsync();

                    vm.Feedbacks = details;

                    vm.FeedbackDailyAverages = details
                        .GroupBy(f => f.Date.Date)
                        .Select(g => new FeedbackReportRow
                        {
                            Date = g.Key,
                            Rating = (int)Math.Round(g.Average(x => x.Rating))
                        })
                        .OrderBy(f => f.Date)
                        .ToList();
                    break;
            }

            vm.HasData =
                (vm.Reservations?.Any() ?? false) ||
                (vm.Revenues?.Any() ?? false) ||
                (vm.Feedbacks?.Any() ?? false);

            return vm;
        }

        // ----------------------------------------------------
        //                 PDF GENERATOR
        // ----------------------------------------------------
        private byte[] GenerateReportPdf(ReportViewModel vm)
        {
            var title = vm.Filter.Type switch
            {
                ReportType.Reservaties => "Rapport - Reservaties",
                ReportType.Omzet => "Rapport - Omzet",
                ReportType.Feedback => "Rapport - Feedback",
                _ => "Rapport"
            };

            // Periode tonen op basis van data (als die bestaat), anders filter
            DateTime dataFrom = vm.Filter.From;
            DateTime dataTo = vm.Filter.To;

            if (vm.Filter.Type == ReportType.Reservaties && vm.Reservations?.Any() == true)
            {
                dataFrom = vm.Reservations.Min(x => x.Date).Date;
                dataTo = vm.Reservations.Max(x => x.Date).Date;
            }
            else if (vm.Filter.Type == ReportType.Omzet && vm.Revenues?.Any() == true)
            {
                dataFrom = vm.Revenues.Min(x => x.Date).Date;
                dataTo = vm.Revenues.Max(x => x.Date).Date;
            }
            else if (vm.Filter.Type == ReportType.Feedback && vm.Feedbacks?.Any() == true)
            {
                dataFrom = vm.Feedbacks.Min(x => x.Date).Date;
                dataTo = vm.Feedbacks.Max(x => x.Date).Date;
            }

            var periodeText = $"Periode: {dataFrom:dd/MM/yyyy} - {dataTo:dd/MM/yyyy}";

            const float barBoxWidth = 240f;
            const float barHeight = 10f;
            const float barPadding = 2f;

            void BarWithValue(IContainer container, float ratio, string valueText)
            {
                if (ratio < 0f) ratio = 0f;
                if (ratio > 1f) ratio = 1f;

                container.Row(row =>
                {
                    row.ConstantItem(barBoxWidth)
                       .Height(barHeight + 2 * barPadding)
                       .Background("#EEEEEE")
                       .Padding(barPadding)
                       .AlignMiddle()
                       .Element(box =>
                       {
                           var innerWidth = barBoxWidth - (2 * barPadding);

                           box.Row(r =>
                           {
                               r.ConstantItem(innerWidth * ratio)
                                .Height(barHeight)
                                .Background("#2F80ED");
                           });
                       });

                    row.ConstantItem(60)
                       .AlignMiddle()
                       .PaddingLeft(8)
                       .Text(valueText)
                       .FontSize(10);
                });
            }

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Margin(30);

                    page.Content().Column(column =>
                    {
                        column.Spacing(10);

                        column.Item().Text(title).FontSize(20).Bold();
                        column.Item().Text(periodeText).FontSize(10);
                        column.Item().LineHorizontal(0.5f);

                        // ---------------- RESERVATIES ----------------
                        if (vm.Filter.Type == ReportType.Reservaties)
                        {
                            column.Item().Text("Overzicht reservaties").FontSize(14).Bold();

                            var rows = vm.Reservations ?? new List<ReservationReportRow>();
                            if (!rows.Any())
                            {
                                column.Item().Text("Geen data gevonden voor dit rapport.").Italic();
                                return;
                            }

                            var maxCount = rows.Max(x => x.Count);
                            if (maxCount <= 0) maxCount = 1;

                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(110);
                                    columns.ConstantColumn(60);
                                    columns.RelativeColumn();
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Text("Datum").Bold();
                                    header.Cell().Text("Aantal").Bold();
                                    header.Cell().Text("Grafiek").Bold();
                                });

                                foreach (var r in rows)
                                {
                                    table.Cell().Text(r.Date.ToString("dd/MM/yyyy"));
                                    table.Cell().Text(r.Count.ToString());

                                    table.Cell().Element(cell =>
                                    {
                                        var ratio = (float)r.Count / (float)maxCount;
                                        BarWithValue(cell, ratio, r.Count.ToString());
                                    });
                                }
                            });
                        }
                        // ---------------- OMZET ----------------
                        else if (vm.Filter.Type == ReportType.Omzet)
                        {
                            column.Item().Text("Overzicht omzet").FontSize(14).Bold();

                            var rows = vm.Revenues ?? new List<RevenueReportRow>();
                            if (!rows.Any())
                            {
                                column.Item().Text("Geen data gevonden voor dit rapport.").Italic();
                                return;
                            }

                            var maxRev = rows.Max(x => x.TotalRevenue);
                            if (maxRev <= 0) maxRev = 1;

                            decimal totaal = rows.Sum(x => x.TotalRevenue);

                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(110);
                                    columns.ConstantColumn(80);
                                    columns.RelativeColumn();
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Text("Datum").Bold();
                                    header.Cell().Text("Omzet (EUR)").Bold();
                                    header.Cell().Text("Grafiek").Bold();
                                });

                                foreach (var r in rows)
                                {
                                    table.Cell().Text(r.Date.ToString("dd/MM/yyyy"));
                                    table.Cell().Text(r.TotalRevenue.ToString("0.00"));

                                    table.Cell().Element(cell =>
                                    {
                                        var ratio = (float)((double)r.TotalRevenue / (double)maxRev);
                                        BarWithValue(cell, ratio, r.TotalRevenue.ToString("0.00"));
                                    });
                                }

                                table.Cell().Text("Totaal").Bold();
                                table.Cell().Text(totaal.ToString("0.00")).Bold();
                                table.Cell().Text("");
                            });
                        }
                        // ---------------- FEEDBACK ----------------
                        else if (vm.Filter.Type == ReportType.Feedback)
                        {
                            column.Item().Text("Overzicht feedback").FontSize(14).Bold();

                            var details = vm.Feedbacks ?? new List<FeedbackReportRow>();
                            if (!details.Any())
                            {
                                column.Item().Text("Geen data gevonden voor dit rapport.").Italic();
                                return;
                            }

                            var avgs = vm.FeedbackDailyAverages ?? new List<FeedbackReportRow>();

                            if (avgs.Any())
                            {
                                column.Item().Text("Gemiddelde sterren per dag:").Italic();

                                column.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.ConstantColumn(110);
                                        columns.ConstantColumn(80);
                                        columns.RelativeColumn();
                                    });

                                    table.Header(header =>
                                    {
                                        header.Cell().Text("Datum").Bold();
                                        header.Cell().Text("Gemiddelde").Bold();
                                        header.Cell().Text("Grafiek").Bold();
                                    });

                                    foreach (var a in avgs.OrderBy(x => x.Date))
                                    {
                                        table.Cell().Text(a.Date.ToString("dd/MM/yyyy"));
                                        table.Cell().Text(a.Rating.ToString());

                                        table.Cell().Element(cell =>
                                        {
                                            var ratio = (float)a.Rating / 5f;
                                            BarWithValue(cell, ratio, a.Rating + "/5");
                                        });
                                    }
                                });
                            }

                            column.Item().PaddingTop(8).Text("Detail per review:").Italic();

                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.ConstantColumn(110);
                                    columns.ConstantColumn(60);
                                    columns.RelativeColumn();
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Text("Datum").Bold();
                                    header.Cell().Text("Sterren").Bold();
                                    header.Cell().Text("Opmerking").Bold();
                                });

                                foreach (var f in details.OrderBy(x => x.Date))
                                {
                                    table.Cell().Text(f.Date.ToString("dd/MM/yyyy"));
                                    table.Cell().Text(f.Rating.ToString());
                                    table.Cell().Text(string.IsNullOrWhiteSpace(f.Comment) ? "-" : f.Comment);
                                }
                            });
                        }
                        else
                        {
                            column.Item().Text("Geen data gevonden voor dit rapport.").Italic();
                        }
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}