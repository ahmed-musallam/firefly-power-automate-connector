// Adobe Firefly custom connector: IMS Server-To-Server auth (client_credentials).
// Connection params clientId, clientSecret, scopes are injected as headers by policy templates;
// this script gets an IMS token and adds Authorization + x-api-key to the outgoing request.
// Ref: https://learn.microsoft.com/en-us/connectors/custom-connectors/write-code

using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using System.Web;
using Newtonsoft.Json.Linq;
using Microsoft.Extensions.Logging;

public class Script : ScriptBase
{
    private const string ImsTokenUrl = "https://ims-na1.adobelogin.com/ims/token/v3";
    private const string HeaderClientId = "X-IMS-ClientId";
    private const string HeaderClientSecret = "X-IMS-ClientSecret";
    private const string HeaderScopes = "X-IMS-Scopes";

    public override async Task<HttpResponseMessage> ExecuteAsync()
    {
        string clientId = GetFirstHeaderValue(Context.Request, HeaderClientId);
        string clientSecret = GetFirstHeaderValue(Context.Request, HeaderClientSecret);
        string scopes = GetFirstHeaderValue(Context.Request, HeaderScopes);

        if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret) || string.IsNullOrEmpty(scopes))
        {
            var err = new HttpResponseMessage(HttpStatusCode.BadRequest);
            err.Content = CreateJsonContent(new JObject
            {
                ["error"] = "Missing IMS connection parameters. Ensure clientId, clientSecret, and scopes are set in the connection."
            }.ToString());
            return err;
        }

        string accessToken = await GetImsAccessTokenAsync(clientId, clientSecret, scopes).ConfigureAwait(false);
        if (string.IsNullOrEmpty(accessToken))
        {
            var err = new HttpResponseMessage(HttpStatusCode.Unauthorized);
            err.Content = CreateJsonContent(new JObject
            {
                ["error"] = "Failed to obtain IMS access token. Check clientId, clientSecret, and scopes."
            }.ToString());
            return err;
        }

        // Remove internal headers so they are not sent to Firefly API
        Context.Request.Headers.Remove(HeaderClientId);
        Context.Request.Headers.Remove(HeaderClientSecret);
        Context.Request.Headers.Remove(HeaderScopes);

        Context.Request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        Context.Request.Headers.Remove("x-api-key");
        Context.Request.Headers.Add("x-api-key", clientId);

        return await Context.SendAsync(Context.Request, CancellationToken).ConfigureAwait(false);
    }

    private static string GetFirstHeaderValue(HttpRequestMessage request, string name)
    {
        if (request?.Headers == null || !request.Headers.TryGetValues(name, out var values))
            return null;
        return values?.FirstOrDefault();
    }

    private async Task<string> GetImsAccessTokenAsync(string clientId, string clientSecret, string scopes)
    {
        var formBody = "client_id=" + HttpUtility.UrlEncode(clientId)
            + "&client_secret=" + HttpUtility.UrlEncode(clientSecret)
            + "&grant_type=client_credentials"
            + "&scope=" + HttpUtility.UrlEncode(scopes);

        var tokenRequest = new HttpRequestMessage(HttpMethod.Post, ImsTokenUrl);
        tokenRequest.Content = new StringContent(formBody, System.Text.Encoding.UTF8, "application/x-www-form-urlencoded");

        HttpResponseMessage tokenResponse = await Context.SendAsync(tokenRequest, CancellationToken).ConfigureAwait(false);
        if (!tokenResponse.IsSuccessStatusCode)
            return null;

        string body = await tokenResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
        try
        {
            var json = JObject.Parse(body);
            return json["access_token"]?.Value<string>();
        }
        catch
        {
            return null;
        }
    }
}
