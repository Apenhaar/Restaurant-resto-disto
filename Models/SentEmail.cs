using System;
using System.ComponentModel.DataAnnotations;

namespace Restaurant.Models
{
    public class SentEmail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string Ontvanger { get; set; } = string.Empty;

        [Required]
        public string Onderwerp { get; set; } = string.Empty;

        public DateTime VerzendDatum { get; set; } = DateTime.UtcNow;

        public bool IsSuccessful { get; set; }
    }
}