using Project333.PvpServer.Runs;

namespace Project333.PvpServer.Auth;

public sealed record GuestAuthRequest(
    string? GuestToken,
    string? ClientVersion);

public sealed record GameIdAuthRequest(
    string? GameId,
    string? Password,
    string? DisplayName,
    string? ClientVersion);

public sealed record LinkGameIdRequest(
    string? GameId,
    string? Password,
    string? DisplayName);

public sealed record GoogleAuthRequest(
    string? IdToken,
    string? ClientVersion,
    ConsentRequest? Consent = null);

// 2026-12-09 (CC-20261209-02): terms / privacy agreement and "aged 14 or over" confirmation.
public sealed record ConsentRequest(
    string? TermsVersion,
    string? PrivacyVersion,
    bool AgeConfirmed,
    string? ClientVersion = null);

public sealed record ConsentStatusResponse(
    string RequiredTermsVersion,
    string RequiredPrivacyVersion,
    string AcceptedTermsVersion,
    string AcceptedPrivacyVersion,
    bool AgeConfirmed,
    string AgreedAtUtc,
    bool IsCurrent,
    string TermsUrl,
    string PrivacyUrl,
    string AccountDeletionUrl);

// The client sends the fixed word "DELETE" after the two in-app confirmations.
public sealed record AccountDeletionRequest(
    string? Confirmation);

public sealed record AccountDeletionResponse(
    bool Deleted);

// 2026-12-10 (CC-20261210-01): nickname (accounts.display_name) and the permanent player code.
public sealed record NicknameRequest(
    string? Nickname);

public sealed record AccountProfileResponse(
    string Nickname,
    bool NicknameRequired,
    string PlayerCode,
    string NicknameChangeAvailableAtUtc,
    int NicknameChangeCooldownDays,
    bool NicknameEnforced);

public sealed record GoogleDesktopCodeExchangeRequest(
    string? ClientId,
    string? AuthorizationCode,
    string? RedirectUri,
    string? CodeVerifier);

public sealed record GoogleDesktopCodeExchangeResponse(
    string IdToken);

public sealed record LinkGoogleRequest(
    string? IdToken);

public sealed record RefreshAuthRequest(
    string? RefreshToken,
    string? ClientVersion);

public sealed record LogoutAuthRequest(
    string? RefreshToken);

public sealed record AuthAccountDto(
    Guid Id,
    string DisplayName,
    string AccountKind);

public sealed record WalletDto(
    long ResourceGold,
    int Tickets,
    long Stardust = 0);

public sealed record CollectionSummaryDto(
    int OwnedCardKinds,
    IReadOnlyList<OwnedCardDto> OwnedCards);

public sealed record OwnedCardDto(
    string CardId,
    int CopyCount,
    int UpgradeLevel);

public sealed record GuestAuthResponse(
    string SessionToken,
    string RefreshToken,
    string GuestToken,
    AuthAccountDto Account,
    WalletDto Wallet);

public sealed record GameIdAuthResponse(
    string SessionToken,
    string RefreshToken,
    AuthAccountDto Account,
    WalletDto Wallet);

public sealed record LinkGameIdResponse(
    AuthAccountDto Account,
    WalletDto Wallet);

public sealed record GoogleAuthResponse(
    string SessionToken,
    string RefreshToken,
    AuthAccountDto Account,
    WalletDto Wallet);

public sealed record RefreshAuthResponse(
    string SessionToken,
    string RefreshToken,
    AuthAccountDto Account,
    WalletDto Wallet);

public sealed record LogoutAuthResponse(
    bool LoggedOut);

public sealed record LinkGoogleResponse(
    AuthAccountDto Account,
    WalletDto Wallet);

public sealed record PurchaseTicketRequest(
    int TicketCount, string? RequestId = null, long? ExpectedUnitGoldCost = null);

public sealed record PurchaseTicketResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    int TicketCount,
    long ResourceGoldCost, string RequestId, bool Replayed = false);

public sealed record PurchaseStardustRequest(
    int StardustCount, string? RequestId = null, long? ExpectedUnitGoldCost = null);

public sealed record PurchaseStardustResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    int StardustCount,
    long ResourceGoldCost, string RequestId, bool Replayed = false);

public sealed record ShopStatusDto(
    int DailyLimit, int RemainingDailyRewards, int SecondsUntilReset, int MaxPackPurchaseCount);

public sealed record MeResponse(
    AuthAccountDto Account,
    WalletDto Wallet,
    CollectionSummaryDto CollectionSummary,
    RunSummaryDto? ActiveRun,
    DeckSummaryDto? ActiveDeck,
    IReadOnlyList<string> ActiveDeckCardIds,
    IReadOnlyList<string> ActiveDraftPickCardIds,
    IReadOnlyList<string> ActiveDraftOfferCardIds,
    RunSummaryDto? LatestRun,
    DeckSummaryDto? LatestDeck,
    IReadOnlyList<string> LatestDeckCardIds,
    IReadOnlyList<string> LatestDraftPickCardIds,
    IReadOnlyList<string> LatestDraftOfferCardIds,
    Project333.PvpServer.Economy.EconomyConfigDto? Economy = null,
    IReadOnlyList<Project333.PvpServer.Shop.PackInventoryItemDto>? PackInventory = null,
    ShopStatusDto? ShopStatus = null);

public sealed record AuthenticatedAccount(
    AuthAccountDto Account,
    WalletDto Wallet,
    CollectionSummaryDto CollectionSummary,
    Guid? LoginFamilyId = null);

public sealed record PvpReconnectStatusResponse(
    bool HasReconnectableBattle,
    string? MatchId,
    string? SeatId,
    string? OnlineSeatId,
    int RemainingSeconds,
    string? ReconnectDeadlineUtc,
    string BattleMode = "pvp",
    string GameMode = "run",
    string? AiChallengeAttemptId = null);
