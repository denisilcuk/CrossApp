using System.Net;
using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

// Типізований клієнт Api: базова адреса задається в Program.cs з конфігурації Api:BaseUrl.
public sealed class ProductsApiClient(HttpClient http)
{
    public async Task<List<ProductModel>> ListAsync(CancellationToken ct = default) =>
        await http.GetFromJsonAsync<List<ProductModel>>("api/products", ct) ?? [];

    // 404 — не виняток, а «немає такого запису».
    public async Task<ProductModel?> FindAsync(string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync($"api/products/{Uri.EscapeDataString(id)}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ProductModel>(ct);
    }

    public Task<ApiResult> CreateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Post, "api/products", model, ct);

    public Task<ApiResult> UpdateAsync(ProductModel model, CancellationToken ct = default) =>
        SendAsync(HttpMethod.Put, $"api/products/{Uri.EscapeDataString(model.Id)}", model, ct);

    private async Task<ApiResult> SendAsync(HttpMethod method, string url, ProductModel model, CancellationToken ct)
    {
        try
        {
            using var request = new HttpRequestMessage(method, url)
            {
                Content = JsonContent.Create(new { model.Sku, model.Name, model.Unit, model.Quantity }),
            };
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode)
                return new ApiResult(true);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено — можливо, його вже видалили.");

            var problem = await TryReadProblemAsync(response, ct);
            return response.StatusCode switch
            {
                HttpStatusCode.BadRequest => new ApiResult(false, "Дані не пройшли перевірку на сервері.", problem?.Errors),
                HttpStatusCode.Conflict => new ApiResult(false, problem?.Detail ?? "Конфлікт даних."),
                _ => new ApiResult(false, $"Сервер повернув {(int)response.StatusCode}."),
            };
        }
        catch (HttpRequestException) // Api не запущений або недоступний
        {
            return new ApiResult(false, "Api недоступний. Перевірте, чи запущено src/Api.");
        }
    }

    private static async Task<ProblemResponse?> TryReadProblemAsync(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ProblemResponse>(ct);
        }
        catch (System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
