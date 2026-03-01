namespace PiAxisApi.Models
{
    public class SuggestRequest
    {
        public string HostElement { get; set; } = string.Empty;
        public string AdjacentElement { get; set; } = string.Empty;
        public string Exposure { get; set; } = string.Empty;
    }
}
