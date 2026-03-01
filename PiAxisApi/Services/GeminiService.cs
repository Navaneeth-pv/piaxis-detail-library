using System.Text;
using System.Text.Json;

namespace PiAxisApi.Services
{
    public class GeminiService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;

        public GeminiService(IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _httpClient = httpClientFactory.CreateClient();
            _apiKey = config["Gemini:ApiKey"] ?? throw new Exception("Gemini API key not found");
        }

        public async Task<string> GenerateExplanationAsync(
            string hostElement,
            string adjacentElement,
            string exposure,
            string matchedDetailTitle,
            string matchedDetailDescription)
        {
            var prompt = $"""
                You are an architectural detail assistant for a construction software tool.

                A user provided this drawing context:
                - Host Element: {hostElement}
                - Adjacent Element: {adjacentElement}
                - Exposure: {exposure}

                The system matched this architectural detail:
                - Title: {matchedDetailTitle}
                - Description: {matchedDetailDescription}

                Write a short 2-3 sentence explanation (professional tone) of WHY this detail 
                is appropriate for the given context. Be specific about the elements and exposure.
                """;

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        parts = new[]
                        {
                            new { text = prompt }
                        }
                    }
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            //var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash-latest:generateContent?key={_apiKey}";
            var url = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-3-flash-preview:generateContent?key={_apiKey}";
            var response = await _httpClient.PostAsync(url, content);
            var responseString = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(responseString);
            var text = doc.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            return text ?? "Detail matched based on element and exposure criteria.";
        }
    }
}