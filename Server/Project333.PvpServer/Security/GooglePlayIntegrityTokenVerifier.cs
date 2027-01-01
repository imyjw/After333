using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Google.Apis.Auth.OAuth2;

namespace Project333.PvpServer.Security;

// Official Google Play Integrity API v1 REST verifier:
// POST https://playintegrity.googleapis.com/v1/{packageName}:decodeIntegrityToken
// Uses server-only Google Cloud service account OAuth2 credentials (scope: playintegrity).
// Never invoked when PROJECT333_PLAY_INTEGRITY_ENABLED is false.
public sealed class GooglePlayIntegrityTokenVerifier : IPlayIntegrityTokenVerifier, IDisposable
{
    public const string PlayIntegrityScope = "https://www.googleapis.com/auth/playintegrity";
    private const string ApiBaseUrl = "https://playintegrity.googleapis.com/v1/";

    private readonly PlayIntegritySettings _settings;
    private readonly HttpClient _httpClient;
    private readonly bool _ownsHttpClient;
    private readonly object _credentialLock = new();
    private GoogleCredential? _cachedCredential;

    public GooglePlayIntegrityTokenVerifier(PlayIntegritySettings settings, HttpClient? httpClient = null)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _ownsHttpClient = httpClient == null;
        _httpClient = httpClient ?? new HttpClient
        {
            Timeout = TimeSpan.FromMilliseconds(Math.Max(1000, settings.VerifyTimeoutMilliseconds + 1000))
        };
    }

    public bool IsConfigured => _settings.HasGoogleCredentialsConfigured;

    public async Task<PlayIntegrityDecodeResult> DecodeTokenAsync(
        string packageName,
        string integrityToken,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.NotConfigured, null, "credentials_missing");
        }

        if (string.IsNullOrWhiteSpace(packageName) || string.IsNullOrWhiteSpace(integrityToken))
        {
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.InvalidToken, null, "empty_token_or_package");
        }

        string accessToken;
        try
        {
            var credential = GetOrLoadCredential();
            if (credential == null)
            {
                return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.NotConfigured, null, "credentials_unavailable");
            }

            accessToken = await ((ITokenAccess)credential).GetAccessTokenForRequestAsync(null, cancellationToken);
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.NotConfigured, null, "oauth_token_empty");
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.Timeout, null, "oauth_timeout");
        }
        catch (OperationCanceledException)
        {
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.Timeout, null, "oauth_cancelled");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[play-integrity] credential acquisition failed: {ex.GetType().Name}");
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.NotConfigured, null, "credentials_load_failed");
        }

        try
        {
            var endpoint = $"{ApiBaseUrl}{Uri.EscapeDataString(packageName)}:decodeIntegrityToken";
            var payloadJson = JsonSerializer.Serialize(new { integrity_token = integrityToken });
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = new StringContent(payloadJson, Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.StatusCode == HttpStatusCode.TooManyRequests ||
                response.StatusCode == HttpStatusCode.ServiceUnavailable ||
                response.StatusCode == HttpStatusCode.GatewayTimeout)
            {
                return new PlayIntegrityDecodeResult(
                    PlayIntegrityDecodeStatus.QuotaOrUnavailable,
                    null,
                    $"http_{(int)response.StatusCode}");
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.InvalidToken, null, "http_400_invalid_token");
            }

            if (!response.IsSuccessStatusCode)
            {
                return new PlayIntegrityDecodeResult(
                    PlayIntegrityDecodeStatus.HttpError,
                    null,
                    $"http_{(int)response.StatusCode}");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var decoded = await ParseDecodeResponseAsync(stream, cancellationToken);
            if (decoded == null)
            {
                return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.InvalidToken, null, "payload_missing");
            }

            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.Success, decoded, null);
        }
        catch (OperationCanceledException)
        {
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.Timeout, null, "verify_timeout");
        }
        catch (HttpRequestException)
        {
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.NetworkError, null, "network_error");
        }
        catch (JsonException)
        {
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.InvalidToken, null, "invalid_response_json");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[play-integrity] decode request failed: {ex.GetType().Name}");
            return new PlayIntegrityDecodeResult(PlayIntegrityDecodeStatus.HttpError, null, "decode_exception");
        }
    }

    public static async Task<PlayIntegrityDecodedToken?> ParseDecodeResponseAsync(
        Stream jsonStream,
        CancellationToken cancellationToken)
    {
        using var document = await JsonDocument.ParseAsync(jsonStream, cancellationToken: cancellationToken);
        return ParseDecodeResponse(document.RootElement);
    }

    public static PlayIntegrityDecodedToken? ParseDecodeResponse(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object ||
            !root.TryGetProperty("tokenPayloadExternal", out var payload) ||
            payload.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        string? requestPackageName = null;
        string? requestHash = null;
        long? timestampMillis = null;
        if (payload.TryGetProperty("requestDetails", out var requestDetails) &&
            requestDetails.ValueKind == JsonValueKind.Object)
        {
            requestPackageName = ReadString(requestDetails, "requestPackageName");
            requestHash = ReadString(requestDetails, "requestHash");
            timestampMillis = ReadInt64(requestDetails, "timestampMillis");
        }

        string? appRecognitionVerdict = null;
        string? appPackageName = null;
        long? appVersionCode = null;
        var certDigests = new List<string>();
        if (payload.TryGetProperty("appIntegrity", out var appIntegrity) &&
            appIntegrity.ValueKind == JsonValueKind.Object)
        {
            appRecognitionVerdict = ReadString(appIntegrity, "appRecognitionVerdict");
            appPackageName = ReadString(appIntegrity, "packageName");
            appVersionCode = ReadInt64(appIntegrity, "versionCode");
            if (appIntegrity.TryGetProperty("certificateSha256Digest", out var certs) &&
                certs.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in certs.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        var val = item.GetString();
                        if (!string.IsNullOrWhiteSpace(val))
                        {
                            certDigests.Add(val.Trim());
                        }
                    }
                }
            }
        }

        var deviceVerdicts = new List<string>();
        if (payload.TryGetProperty("deviceIntegrity", out var deviceIntegrity) &&
            deviceIntegrity.ValueKind == JsonValueKind.Object &&
            deviceIntegrity.TryGetProperty("deviceRecognitionVerdict", out var verdicts) &&
            verdicts.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in verdicts.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String)
                {
                    var val = item.GetString();
                    if (!string.IsNullOrWhiteSpace(val))
                    {
                        deviceVerdicts.Add(val.Trim());
                    }
                }
            }
        }

        string? appLicensingVerdict = null;
        if (payload.TryGetProperty("accountDetails", out var accountDetails) &&
            accountDetails.ValueKind == JsonValueKind.Object)
        {
            appLicensingVerdict = ReadString(accountDetails, "appLicensingVerdict");
        }

        return new PlayIntegrityDecodedToken(
            requestPackageName,
            requestHash,
            timestampMillis,
            appRecognitionVerdict,
            appPackageName,
            certDigests,
            appVersionCode,
            deviceVerdicts,
            appLicensingVerdict);
    }

    private GoogleCredential? GetOrLoadCredential()
    {
        if (_cachedCredential != null)
        {
            return _cachedCredential;
        }

        lock (_credentialLock)
        {
            if (_cachedCredential != null)
            {
                return _cachedCredential;
            }

            GoogleCredential? loaded = null;
            if (!string.IsNullOrWhiteSpace(_settings.ServiceAccountJson))
            {
                loaded = CredentialFactory.FromJson<ServiceAccountCredential>(_settings.ServiceAccountJson).ToGoogleCredential();
            }
            else if (!string.IsNullOrWhiteSpace(_settings.ServiceAccountJsonPath) &&
                     File.Exists(_settings.ServiceAccountJsonPath))
            {
                var fileJson = File.ReadAllText(_settings.ServiceAccountJsonPath, Encoding.UTF8);
                loaded = CredentialFactory.FromJson<ServiceAccountCredential>(fileJson).ToGoogleCredential();
            }

            if (loaded != null)
            {
                _cachedCredential = loaded.CreateScoped(PlayIntegrityScope);
            }

            return _cachedCredential;
        }
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String
            ? prop.GetString()
            : null;
    }

    private static long? ReadInt64(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var prop))
        {
            return null;
        }

        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt64(out var numeric))
        {
            return numeric;
        }

        if (prop.ValueKind == JsonValueKind.String &&
            long.TryParse(prop.GetString(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
        {
            return parsed;
        }

        return null;
    }

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _httpClient.Dispose();
        }
    }
}
