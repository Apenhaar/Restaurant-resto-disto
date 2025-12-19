using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Restaurant.ViewModels
{
    public enum ReportType
    {
        Reservaties,
        Omzet,
        Feedback
    }

    public enum PeriodType
    {
        Dag,
        Week,
        Maand
    }

    public class ReportFilterViewModel
    {
        [Display(Name = "Type rapport")]
        public ReportType Type { get; set; }

        [Display(Name = "Periode type")]
        public PeriodType Period { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Van")]
        public DateTime From { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Tot")]
        public DateTime To { get; set; }
    }

    public class ReservationReportRow
    {
        public DateTime Date { get; set; }
        public int Count { get; set; }
    }

    public class RevenueReportRow
    {
        public DateTime Date { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class FeedbackReportRow
    {
        public DateTime Date { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; }
    }

    public class ReportViewModel
    {
        public ReportFilterViewModel Filter { get; set; }
        public bool HasData { get; set; }

        public List<ReservationReportRow>? Reservations { get; set; }
        public List<RevenueReportRow>? Revenues { get; set; }

        // Tabel met ALLE feedback
        public List<FeedbackReportRow>? Feedbacks { get; set; }

        // ⬇️ NIEUW: 1 item per dag voor de grafiek (gemiddelde)
        public List<FeedbackReportRow>? FeedbackDailyAverages { get; set; }
    }
}