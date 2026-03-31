using System.Text.Json.Serialization;

namespace ActionApp;

public class ActionsDto
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("company")]
    public Company? Company { get; set; }

    [JsonPropertyName("currency")]
    public string? Currency { get; set; }

    [JsonPropertyName("price")]
    public decimal Price { get; set; }

}

public class Company
{
    [JsonPropertyName("title")]
    public string? Title { get; set; }
}
