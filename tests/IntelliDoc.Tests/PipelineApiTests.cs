using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntelliDoc.Tests;

public class PipelineApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public PipelineApiTests(WebApplicationFactory<Program> factory) => _factory = factory;

    [Fact]
    public async Task Health_endpoint_returns_ok()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/health");
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal("ok", body!["status"]);
    }

    [Fact]
    public async Task Sample_endpoint_returns_expected_fields()
    {
        var client = _factory.CreateClient();
        var res = await client.GetAsync("/api/sample");
        res.EnsureSuccessStatusCode();

        var json = await res.Content.ReadAsStringAsync();
        Assert.Contains("INV-2025-00871", json);
        Assert.Contains("09ABCDE1234F1Z5", json);
        Assert.Contains("53100", json);
    }

    [Fact]
    public async Task Extract_txt_upload_returns_fields()
    {
        var client = _factory.CreateClient();
        using var content = new MultipartFormDataContent();
        var bytes = Encoding.UTF8.GetBytes("Invoice No: XY-9\nTotal: 12.50");
        var file = new ByteArrayContent(bytes);
        content.Add(file, "file", "note.txt");

        var res = await client.PostAsync("/api/extract", content);
        res.EnsureSuccessStatusCode();

        var json = await res.Content.ReadAsStringAsync();
        Assert.Contains("XY-9", json);
        Assert.Contains("12.5", json);
    }

    [Fact]
    public async Task Extract_rejects_unsupported_type()
    {
        var client = _factory.CreateClient();
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes("whatever"));
        content.Add(file, "file", "data.xyz");

        var res = await client.PostAsync("/api/extract", content);
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }
}
