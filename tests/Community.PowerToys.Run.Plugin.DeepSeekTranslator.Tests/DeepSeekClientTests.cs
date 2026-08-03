using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Community.PowerToys.Run.Plugin.DeepSeekTranslator.Tests;

[TestClass]
public sealed class DeepSeekClientTests
{
    [TestMethod]
    public async Task TranslateAsync_SendsExpectedRequestAndReturnsTranslation()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;
        var handler = new StubHttpMessageHandler(async request =>
        {
            capturedRequest = request;
            capturedBody = await request.Content!.ReadAsStringAsync();
            return JsonResponse(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"role\":\"assistant\",\"content\":\"{\\\"translations\\\":[\\\"Hello\\\"]}\"}}]}");
        });
        var client = new DeepSeekClient(new HttpClient(handler));

        var result = await client.TranslateAsync(
            "你好",
            new PluginSettings("test-key", "https://api.deepseek.com", "deepseek-v4-flash"),
            CancellationToken.None);

        Assert.AreEqual("Hello", result);
        Assert.AreEqual("https://api.deepseek.com/chat/completions", capturedRequest!.RequestUri!.ToString());
        Assert.AreEqual("Bearer", capturedRequest.Headers.Authorization!.Scheme);
        Assert.AreEqual("test-key", capturedRequest.Headers.Authorization.Parameter);
        using var requestJson = JsonDocument.Parse(capturedBody!);
        Assert.AreEqual("deepseek-v4-flash", requestJson.RootElement.GetProperty("model").GetString());
        Assert.AreEqual("你好", requestJson.RootElement.GetProperty("messages")[1].GetProperty("content").GetString());
        StringAssert.Contains(requestJson.RootElement.GetProperty("messages")[0].GetProperty("content").GetString(), "at most 10");
        StringAssert.Contains(requestJson.RootElement.GetProperty("messages")[0].GetProperty("content").GetString(), "most common");
        Assert.AreEqual("json_object", requestJson.RootElement.GetProperty("response_format").GetProperty("type").GetString());
        Assert.AreEqual(300, requestJson.RootElement.GetProperty("max_tokens").GetInt32());
        Assert.AreEqual("disabled", requestJson.RootElement.GetProperty("thinking").GetProperty("type").GetString());
    }

    [TestMethod]
    public async Task TranslateAsync_UsesExistingChatCompletionsEndpoint()
    {
        Uri? capturedUri = null;
        var handler = new StubHttpMessageHandler(request =>
        {
            capturedUri = request.RequestUri;
            return Task.FromResult(JsonResponse(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"content\":\"{\\\"translations\\\":[\\\"你好\\\"]}\"}}]}"));
        });
        var client = new DeepSeekClient(new HttpClient(handler));

        await client.TranslateAsync(
            "Hello",
            new PluginSettings("test-key", "https://example.com/v1/chat/completions", "deepseek-chat"),
            CancellationToken.None);

        Assert.AreEqual("https://example.com/v1/chat/completions", capturedUri!.ToString());
    }

    [TestMethod]
    public async Task TranslateAsync_SupportsExplicitTargetLanguagePrefix()
    {
        string? capturedBody = null;
        var handler = new StubHttpMessageHandler(async request =>
        {
            capturedBody = await request.Content!.ReadAsStringAsync();
            return JsonResponse(HttpStatusCode.OK, "{\"choices\":[{\"message\":{\"content\":\"{\\\"translations\\\":[\\\"こんにちは\\\"]}\"}}]}");
        });
        var client = new DeepSeekClient(new HttpClient(handler));

        await client.TranslateAsync(
            "日文 你好",
            new PluginSettings("test-key", "https://api.deepseek.com", "deepseek-v4-flash"),
            CancellationToken.None);

        using var requestJson = JsonDocument.Parse(capturedBody!);
        var messages = requestJson.RootElement.GetProperty("messages");
        StringAssert.Contains(messages[0].GetProperty("content").GetString(), "target language name");
        Assert.AreEqual("日文 你好", messages[1].GetProperty("content").GetString());
    }

    [TestMethod]
    public async Task TranslateAsync_ThrowsReadableApiError()
    {
        var handler = new StubHttpMessageHandler(_ => Task.FromResult(
            JsonResponse(HttpStatusCode.Unauthorized, "{\"error\":{\"message\":\"Authentication failed\"}}")));
        var client = new DeepSeekClient(new HttpClient(handler));

        var exception = await Assert.ThrowsAsync<TranslationException>(() => client.TranslateAsync(
            "你好",
            new PluginSettings("bad-key", "https://api.deepseek.com", "deepseek-chat"),
            CancellationToken.None));

        StringAssert.Contains(exception.Message, "401");
        StringAssert.Contains(exception.Message, "Authentication failed");
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, string json)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };
    }

    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return _handler(request);
        }
    }
}
