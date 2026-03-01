using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace PiAxisApi.Models
{
    [Table("detail_usage_rules")]
    public class DetailUsageRule
    {
        [Column("id")]
        public int Id { get; set; }

        [Column("detail_id")]
        public int DetailId { get; set; }

        [Column("host_element")]
        public string? HostElement { get; set; }

        [Column("adjacent_element")]
        public string? AdjacentElement { get; set; }

        [Column("exposure")]
        public string? Exposure { get; set; }

        [JsonIgnore]
        public Detail? Detail { get; set; }
    }
}