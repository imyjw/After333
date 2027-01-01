namespace Project333.PvpServer.Security;

// Optional client attestation payload attached on the first real run start after login.
// Raw IntegrityToken is verified in memory only and is never stored or logged.
public sealed record AppIntegrityAttestationDto(
    string? Platform,
    string? ClientStatus,
    string? RequestNonce,
    string? IntegrityToken,
    string? ClientErrorCode = null);

public enum PlayIntegrityDecodeStatus
{
    Success,
    NotConfigured,
    Timeout,
    QuotaOrUnavailable,
    InvalidToken,
    NetworkError,
    HttpError
}

public sealed record PlayIntegrityDecodedToken(
    string? RequestPackageName,
    string? RequestHash,
    long? TimestampMillis,
    string? AppRecognitionVerdict,
    string? AppPackageName,
    IReadOnlyList<string> CertificateSha256Digests,
    long? AppVersionCode,
    IReadOnlyList<string> DeviceRecognitionVerdicts,
    string? AppLicensingVerdict);

public sealed record PlayIntegrityDecodeResult(
    PlayIntegrityDecodeStatus Status,
    PlayIntegrityDecodedToken? Token = null,
    string? ErrorCode = null);

public sealed record PlayIntegrityObservationResult(
    string Outcome,
    string StatusBucket,
    string Platform,
    string? AppVerdict = null,
    string? DeviceVerdict = null,
    string? LicensingVerdict = null,
    string? ErrorCode = null);

public interface IPlayIntegrityTokenVerifier
{
    bool IsConfigured { get; }

    Task<PlayIntegrityDecodeResult> DecodeTokenAsync(
        string packageName,
        string integrityToken,
        CancellationToken cancellationToken);
}
