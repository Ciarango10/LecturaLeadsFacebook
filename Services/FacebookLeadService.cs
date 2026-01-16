using Microsoft.Extensions.Configuration;
using System.Net.Http;
using System.Text.Json;

namespace LecturaLeadsFacebook.Services
{
    public class FacebookLeadService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;

        public FacebookLeadService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _config = config;
        }

        public async Task<List<Models.FormLeads>> GetLeadsAsync()
        {
            var userAccessToken = _config["Facebook:UserAccessToken"];
            var businessId = _config["Facebook:BusinessId"];
            var formLeadsList = new List<Models.FormLeads>();

            // Obtener todas las páginas desde ambos endpoints
            var pageIds = new HashSet<string>();
            pageIds.UnionWith(await GetPageIdsFromEndpoint($"{businessId}/owned_pages", userAccessToken));
            pageIds.UnionWith(await GetPageIdsFromEndpoint($"{businessId}/client_pages", userAccessToken));

            // Obtener los tokens por página
            var pagesWithTokens = await GetPageAccessTokensAsync(userAccessToken);

            foreach (var pageId in pageIds)
            {
                // Buscar el token para esa página
                var pageTokenEntry = pagesWithTokens.FirstOrDefault(p => p.Id == pageId);
                if (pageTokenEntry == default) continue;

                var pageAccessToken = pageTokenEntry.AccessToken;
                var pageName = pageTokenEntry.Name;

                var formsUrl = $"https://graph.facebook.com/v18.0/{pageId}/leadgen_forms?access_token={pageAccessToken}";
                var formsResponse = await _httpClient.GetAsync(formsUrl);

                if (!formsResponse.IsSuccessStatusCode) continue;

                using var formsStream = await formsResponse.Content.ReadAsStreamAsync();
                using var formsDoc = await JsonDocument.ParseAsync(formsStream);
                if (!formsDoc.RootElement.TryGetProperty("data", out var formsArray)) continue;

                foreach (var form in formsArray.EnumerateArray())
                {
                    var formId = form.GetProperty("id").GetString();
                    var formName = form.GetProperty("name").GetString();

                    var leadsUrl = $"https://graph.facebook.com/v18.0/{formId}/leads?access_token={pageAccessToken}";
                    var leadsResponse = await _httpClient.GetAsync(leadsUrl);
                    if (!leadsResponse.IsSuccessStatusCode) continue;

                    using var leadsStream = await leadsResponse.Content.ReadAsStreamAsync();
                    using var leadsDoc = await JsonDocument.ParseAsync(leadsStream);
                    if (!leadsDoc.RootElement.TryGetProperty("data", out var leadsArray)) continue;

                    var leads = new List<Models.Lead>();

                    foreach (var item in leadsArray.EnumerateArray())
                    {
                        var lead = new Models.Lead
                        {
                            Id = item.GetProperty("id").GetString(),
                            CreatedTime = DateTime.Parse(item.GetProperty("created_time").GetString()),
                            FieldData = new List<Models.FieldData>()
                        };

                        foreach (var field in item.GetProperty("field_data").EnumerateArray())
                        {
                            lead.FieldData.Add(new Models.FieldData
                            {
                                Name = field.GetProperty("name").GetString(),
                                Values = field.GetProperty("values").EnumerateArray().Select(v => v.GetString()).ToList()
                            });
                        }

                        leads.Add(lead);
                    }

                    formLeadsList.Add(new Models.FormLeads
                    {
                        FormId = formId,
                        FormName = formName,
                        Leads = leads,
                        PageId = pageId,
                        PageName = pageName
                    });
                }
            }

            return formLeadsList;
        }

        private async Task<HashSet<string>> GetPageIdsFromEndpoint(string endpoint, string accessToken)
        {
            var url = $"https://graph.facebook.com/v18.0/{endpoint}?access_token={accessToken}";
            var result = new HashSet<string>();

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode) return result;

            using var stream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);

            if (!doc.RootElement.TryGetProperty("data", out var dataArray)) return result;

            foreach (var item in dataArray.EnumerateArray())
            {
                if (item.TryGetProperty("id", out var idProp))
                {
                    result.Add(idProp.GetString());
                }
            }

            return result;
        }

        private async Task<List<(string Id, string AccessToken, string Name)>> GetPageAccessTokensAsync(string userAccessToken)
        {
            var result = new List<(string, string, string)>();
            var url = $"https://graph.facebook.com/v18.0/me/accounts?access_token={userAccessToken}";

            var response = await _httpClient.GetAsync(url);
            if (!response.IsSuccessStatusCode) return result;

            using var stream = await response.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);

            if (!doc.RootElement.TryGetProperty("data", out var dataArray)) return result;

            foreach (var item in dataArray.EnumerateArray())
            {
                var id = item.GetProperty("id").GetString();
                var accessToken = item.GetProperty("access_token").GetString();
                var name = item.GetProperty("name").GetString();

                result.Add((id, accessToken, name));
            }

            return result;
        }
    }
}