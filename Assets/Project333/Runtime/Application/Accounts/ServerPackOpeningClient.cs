using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Presentation.Localization;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Networking;

namespace Project333.Runtime.Application.Accounts
{
    public sealed class PackOpeningReceiptException : InvalidOperationException
    {
        public string Code { get; }
        public PackOpeningReceiptException(string code, string message) : base(message) { Code = code; }
    }

    [Serializable]
    public sealed class PackInventoryItemDto
    {
        public string PackId;
        public int Quantity;

        public string packId;
        public int quantity;

        public string ResolvedPackId => !string.IsNullOrWhiteSpace(PackId) ? PackId : (packId ?? string.Empty);
        public int ResolvedQuantity => Quantity != 0 ? Quantity : quantity;
    }

    [Serializable]
    public sealed class PackInventoryResponse
    {
        public AuthAccountDto Account, account;
        public WalletDto Wallet, wallet;
        public PackInventoryItemDto[] Packs, packs;
        public int TotalPackCount, totalPackCount;

        public AuthAccountDto ResolvedAccount => !string.IsNullOrWhiteSpace(Account?.ResolvedId) ? Account : account;
        public WalletDto ResolvedWallet =>
            Wallet != null && (wallet == null || Wallet.ResolvedResourceGold != 0 || Wallet.ResolvedTickets != 0 || Wallet.ResolvedStardust != 0)
                ? Wallet
                : wallet;
        public IReadOnlyList<PackInventoryItemDto> ResolvedPacks =>
            Packs != null && Packs.Length > 0 ? Packs : (packs ?? Array.Empty<PackInventoryItemDto>());
        public int ResolvedTotalPackCount => TotalPackCount != 0 ? TotalPackCount : totalPackCount;
    }

    [Serializable]
    public sealed class OpenCardPackRequest
    {
        public string PackId;
        public int Count = 1;
        public string RequestId;
    }

    [Serializable]
    public sealed class OpenedCardResultDto
    {
        public string CardId, cardId;
        public bool IsNew, isNew;
        public int CopyCountBefore, copyCountBefore;
        public int UpgradeLevelBefore, upgradeLevelBefore;
        public bool ConvertedToGold, convertedToGold;
        public long ConversionGold, conversionGold;

        public string ResolvedCardId => !string.IsNullOrWhiteSpace(CardId) ? CardId : (cardId ?? string.Empty);
        public bool ResolvedIsNew => IsNew || isNew;
        public int ResolvedCopyCountBefore => CopyCountBefore != 0 ? CopyCountBefore : copyCountBefore;
        public int ResolvedUpgradeLevelBefore => UpgradeLevelBefore != 0 ? UpgradeLevelBefore : upgradeLevelBefore;
        public bool ResolvedConvertedToGold => ConvertedToGold || convertedToGold;
        public long ResolvedConversionGold => ConversionGold != 0 ? ConversionGold : conversionGold;
    }

    [Serializable]
    public sealed class OpenedPackBatchEntryDto
    {
        public string PackId, packId;
        public OpenedCardResultDto[] Cards, cards;

        public string ResolvedPackId => !string.IsNullOrWhiteSpace(PackId) ? PackId : (packId ?? string.Empty);
        public IReadOnlyList<OpenedCardResultDto> ResolvedCards =>
            Cards != null && Cards.Length > 0 ? Cards : (cards ?? Array.Empty<OpenedCardResultDto>());
    }

    [Serializable]
    public sealed class OpenCardPackResponse
    {
        public string RequestId, requestId;
        public bool Replayed, replayed;
        public string PackId, packId;
        public int OpenedCount, openedCount;
        public AuthAccountDto Account, account;
        public WalletDto Wallet, wallet;
        public OpenedPackBatchEntryDto[] Packs, packs;
        public string[] CardIds, cardIds;
        public long SurplusGold, surplusGold;
        public CardCopyConversionDto[] SurplusConversions, surplusConversions;
        public int RemainingPackCount, remainingPackCount;
        public PackInventoryItemDto[] PackInventory, packInventory;

        public string ResolvedRequestId => !string.IsNullOrWhiteSpace(RequestId) ? RequestId : (requestId ?? string.Empty);
        public bool ResolvedReplayed => Replayed || replayed;
        public string ResolvedPackId => !string.IsNullOrWhiteSpace(PackId) ? PackId : (packId ?? string.Empty);
        public int ResolvedOpenedCount => OpenedCount != 0 ? OpenedCount : openedCount;
        public AuthAccountDto ResolvedAccount => !string.IsNullOrWhiteSpace(Account?.ResolvedId) ? Account : account;
        public WalletDto ResolvedWallet =>
            Wallet != null && (wallet == null || Wallet.ResolvedResourceGold != 0 || Wallet.ResolvedTickets != 0 || Wallet.ResolvedStardust != 0)
                ? Wallet
                : wallet;
        public IReadOnlyList<OpenedPackBatchEntryDto> ResolvedPacks =>
            Packs != null && Packs.Length > 0 ? Packs : (packs ?? Array.Empty<OpenedPackBatchEntryDto>());
        public IReadOnlyList<string> ResolvedCardIds =>
            CardIds != null && CardIds.Length > 0 ? CardIds : (cardIds ?? Array.Empty<string>());
        public long ResolvedSurplusGold => SurplusGold != 0 ? SurplusGold : surplusGold;
        public CardCopyConversionDto[] ResolvedSurplusConversions =>
            SurplusConversions != null && SurplusConversions.Length > 0 ? SurplusConversions : (surplusConversions ?? Array.Empty<CardCopyConversionDto>());
        public int ResolvedRemainingPackCount => RemainingPackCount != 0 ? RemainingPackCount : remainingPackCount;
        public IReadOnlyList<PackInventoryItemDto> ResolvedPackInventory =>
            PackInventory != null && PackInventory.Length > 0 ? PackInventory : (packInventory ?? Array.Empty<PackInventoryItemDto>());
    }

    /// <summary>
    /// Client API for unopened card-pack inventory and authoritative pack opening (AG-20261213-02).
    /// Cards are never pre-drawn locally; POST /packs/open runs only when the user completes the tear-line drag
    /// or clicks "모두 열기".
    /// </summary>
    public sealed class ServerPackOpeningClient
    {
        public const string OperationType = "pack_open";
        public const int MaxBatchOpenCount = 50;

        private readonly string _baseUrl;
        private readonly string _endpointContext;

        public ServerPackOpeningClient(string baseUrl)
        {
            _baseUrl = string.IsNullOrWhiteSpace(baseUrl)
                ? Project333.Runtime.Presentation.Project333ServerEndpointSettings.LocalHttpUrl
                : baseUrl.TrimEnd('/');
            _endpointContext = Project333.Runtime.Presentation.Project333ServerEndpointSettings.ResolveHttpUrl(
                Project333.Runtime.Presentation.Project333ServerEndpointSettings.LocalHttpUrl).TrimEnd('/');
        }

        public async Task<PackInventoryResponse> GetInventoryAsync(string sessionToken, CancellationToken ct)
        {
            var owner = AccountSessionState.AccountId;
            EnsureContext(owner, sessionToken, ct);
            using var request = UnityWebRequest.Get(_baseUrl + "/packs/inventory");
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + sessionToken);
            await AccountHttpTransport.SendAsync(request, ct);
            EnsureContext(owner, sessionToken, ct);
            if (request.result != UnityWebRequest.Result.Success)
                throw new PackOpeningReceiptException(ErrorCode(request), DescribeError(request));
            var response = JsonConvert.DeserializeObject<PackInventoryResponse>(request.downloadHandler.text);
            if (response?.ResolvedAccount == null ||
                !string.Equals(response.ResolvedAccount.ResolvedId, owner, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException(After333Localization.T("error.pack_info_unverified"));
            AccountSessionState.ApplyPackInventory(response.ResolvedPacks);
            return response;
        }

        public async Task<OpenCardPackResponse> OpenPackAsync(string sessionToken, string packId, int count, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(packId))
                throw new ArgumentException("Pack ID is required.", nameof(packId));
            var clampedCount = Math.Max(1, Math.Min(MaxBatchOpenCount, count));
            var owner = AccountSessionState.AccountId;
            EnsureContext(owner, sessionToken, ct);
            if (PendingAccountOperation.HasPending(_baseUrl, OperationType))
                throw new InvalidOperationException(After333Localization.T("pack.status_pending"));
            using var operation = PendingAccountOperation.Begin(_baseUrl, OperationType);
            var response = await operation.PostAsync<OpenCardPackRequest, OpenCardPackResponse>(
                _baseUrl,
                "/packs/open",
                sessionToken,
                new OpenCardPackRequest
                {
                    PackId = packId.Trim(),
                    Count = clampedCount,
                    RequestId = operation.RequestId
                },
                DescribeError,
                ct);
            EnsureContext(owner, sessionToken, ct);
            ValidateOpeningReceipt(response, operation.RequestId, owner);
            ValidateRequestedPacks(response, packId.Trim(), clampedCount);
            AccountSessionState.ApplyPackInventory(response.ResolvedPackInventory);
            await RefreshAccountAfterOpenAsync(owner, sessionToken, ct);
            operation.Complete(response.ResolvedRequestId, response.ResolvedAccount.ResolvedId);
            return response;
        }

        public async Task<OpenCardPackResponse> GetOpeningAsync(string sessionToken, string requestId, CancellationToken ct)
        {
            if (!Guid.TryParseExact(requestId, "D", out var id) || id == Guid.Empty)
                throw new ArgumentException("A valid opening identity is required.", nameof(requestId));
            var owner = AccountSessionState.AccountId;
            EnsureContext(owner, sessionToken, ct);
            using var request = UnityWebRequest.Get(_baseUrl + "/packs/openings/" + requestId);
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + sessionToken);
            await AccountHttpTransport.SendAsync(request, ct);
            EnsureContext(owner, sessionToken, ct);
            if (request.result != UnityWebRequest.Result.Success)
                throw new PackOpeningReceiptException(ErrorCode(request), DescribeError(request));
            var response = JsonConvert.DeserializeObject<OpenCardPackResponse>(request.downloadHandler.text);
            ValidateOpeningReceipt(response, requestId, owner);
            AccountSessionState.ApplyPackInventory(response.ResolvedPackInventory);
            return response;
        }

        private async Task RefreshAccountAfterOpenAsync(string owner, string token, CancellationToken ct)
        {
            var me = await new GuestAuthClient(_baseUrl).GetMeAsync(token, ct);
            EnsureContext(owner, token, ct);
            if (me?.ResolvedAccount?.ResolvedId == null ||
                !string.Equals(me.ResolvedAccount.ResolvedId, owner, StringComparison.OrdinalIgnoreCase) ||
                me.ResolvedWallet == null || me.ResolvedCollectionSummary == null)
                throw new InvalidOperationException(After333Localization.T("error.collection_unverified"));
            AccountSessionState.ApplyMeResponse(me);
        }

        private bool ContextMatches(string owner, string token) => AccountSessionState.IsAuthenticated &&
            string.Equals(AccountSessionState.AccountId, owner, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(AccountSessionState.SessionToken, token, StringComparison.Ordinal) &&
            string.Equals(Project333.Runtime.Presentation.Project333ServerEndpointSettings.ResolveHttpUrl(
                Project333.Runtime.Presentation.Project333ServerEndpointSettings.LocalHttpUrl).TrimEnd('/'), _endpointContext, StringComparison.Ordinal);

        private void EnsureContext(string owner, string token, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(owner) || string.IsNullOrWhiteSpace(token) || !ContextMatches(owner, token))
                throw new OperationCanceledException("Account context changed.", ct);
        }

        internal static void ValidateRequestedPacks(OpenCardPackResponse response, string packId, int count)
        {
            int cardsPerPack = EconomyConfigState.CardPackCardCount;
            if (!string.Equals(response.ResolvedPackId, packId, StringComparison.OrdinalIgnoreCase) ||
                response.ResolvedOpenedCount != count || response.ResolvedPacks.Count != count ||
                response.ResolvedCardIds.Count != cardsPerPack * count)
                throw new InvalidOperationException(After333Localization.T("pack.status_verify_failed"));

            var index = 0;
            foreach (var pack in response.ResolvedPacks)
            {
                if (pack == null || !string.Equals(pack.ResolvedPackId, packId, StringComparison.OrdinalIgnoreCase) ||
                    pack.ResolvedCards.Count != cardsPerPack)
                    throw new InvalidOperationException(After333Localization.T("pack.status_verify_failed"));
                foreach (var card in pack.ResolvedCards)
                    if (string.IsNullOrWhiteSpace(card?.ResolvedCardId) ||
                        !string.Equals(card.ResolvedCardId, response.ResolvedCardIds[index++], StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException(After333Localization.T("pack.status_verify_failed"));
            }
        }

        internal static void ValidateOpeningReceipt(OpenCardPackResponse response, string requestId, string owner)
        {
            if (response?.ResolvedAccount == null || response.ResolvedWallet == null ||
                !string.Equals(response.ResolvedRequestId, requestId, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(response.ResolvedAccount.ResolvedId, owner, StringComparison.OrdinalIgnoreCase) ||
                string.IsNullOrWhiteSpace(response.ResolvedPackId) ||
                response.ResolvedOpenedCount <= 0 ||
                response.ResolvedCardIds.Count <= 0)
                throw new InvalidOperationException(After333Localization.T("pack.status_verify_failed"));
        }

        private static string ErrorCode(UnityWebRequest request)
        {
            try { return JsonUtility.FromJson<ApiErrorEnvelope>(request.downloadHandler?.text)?.ResolvedError?.ResolvedCode; }
            catch { return null; }
        }

        private static string DescribeError(UnityWebRequest request) => ErrorCode(request) switch
        {
            "insufficient_card_packs" => After333Localization.T("error.pack_insufficient"),
            "invalid_pack_id" => After333Localization.T("error.pack_invalid_kind"),
            "invalid_pack_open_count" => After333Localization.Tf("error.pack_open_limit", MaxBatchOpenCount),
            "operation_cancelled" => After333Localization.T("pack.status_sync_cancel"),
            "card_pack_pool_unavailable" => After333Localization.T("error.pack_pool_unavailable"),
            "card_pack_receipt_unavailable" => After333Localization.T("error.pack_receipt_unverified"),
            "card_pack_opening_not_found" => After333Localization.T("error.pack_opening_not_found"),
            _ => After333Localization.T("error.pack_result_unverified")
        };
    }
}
