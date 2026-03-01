using System.ComponentModel.DataAnnotations.Schema;

namespace PiAxisApi.Models
{
    [Table("details")]
    public class Detail
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("title")]
        public string Title { get; set; } = string.Empty;

        [Column("category")]
        public string? Category { get; set; }

        [Column("tags")]
        public string? Tags { get; set; }

        [Column("description")]
        public string? Description { get; set; }

        [Column("source")]
        public string? Source { get; set; } 

        [Column("owner_id")]
        public int? OwnerId { get; set; }

        public ICollection<DetailUsageRule> UsageRules { get; set; } = new List<DetailUsageRule>();
    }
}