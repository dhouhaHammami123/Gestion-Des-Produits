using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Net.Http;
using System.Text;
using System.Text.Json;

[Route("[controller]/[action]")]
public class ChatbotController : Controller
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public ChatbotController(IHttpClientFactory clientFactory, IConfiguration config)
    {
        _http = clientFactory.CreateClient();
        _config = config;
    }

    [HttpPost]
    public async Task<IActionResult> Ask([FromBody] ChatRequest request)
    {
        var apiKey = _config["AI:ApiKey"];
        var model = _config["AI:Model"];
        var endpoint = _config["AI:Endpoint"];

        var body = new
        {
            model = model,
            messages = new[]
            {
                new { role = "user", content = request.Question }
            }
        };

        var content = new StringContent(
            JsonSerializer.Serialize(body),
            Encoding.UTF8,
            "application/json"
        );

        _http.DefaultRequestHeaders.Clear();
        _http.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

        var res = await _http.PostAsync(endpoint, content);

        var json = await res.Content.ReadAsStringAsync();

        return Content(json, "application/json");
    }
}

public class ChatRequest
{
    public string Question { get; set; }
}
