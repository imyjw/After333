using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.Networking;

namespace Project333.Runtime.Application.Accounts
{
    public sealed class CardPackReceiptException : InvalidOperationException
    {
        public string Code { get; }
        public CardPackReceiptException(string code, string message) : base(message) { Code = code; }
    }

    public sealed class ServerShopClient
    {
        public const string OperationType = "card_pack_purchase";
        // CC-20261213-02: prices and pack size come from EconomyConfigState (server). A receipt is shown with its own
        // stored cost and cards, so earlier 10-card purchases and new 5-card purchases both restore.
        public const int MaxReceiptCardCount = 10;
        private readonly string _baseUrl;
        private readonly string _endpointContext;

        public ServerShopClient(string baseUrl)
        {
            _baseUrl = string.IsNullOrWhiteSpace(baseUrl)
                ? Project333.Runtime.Presentation.Project333ServerEndpointSettings.LocalHttpUrl : baseUrl.TrimEnd('/');
            _endpointContext = Project333.Runtime.Presentation.Project333ServerEndpointSettings.ResolveHttpUrl(
                Project333.Runtime.Presentation.Project333ServerEndpointSettings.LocalHttpUrl).TrimEnd('/');
        }

        public async Task<CardPackPurchaseResponse> PurchaseCardPackAsync(string sessionToken, CancellationToken ct, int quantity = 1)
        {
            if (quantity < 1 || quantity > 100) throw new ArgumentOutOfRangeException(nameof(quantity));
            var unitCost = EconomyConfigState.CardPackGoldCost;
            var totalCost = checked(unitCost * quantity);
            var owner = AccountSessionState.AccountId;
            EnsureContext(owner, sessionToken, ct);
            using var operation = PendingAccountOperation.Begin(_baseUrl, OperationType);
            // Persist before HTTP, closing the response-to-animation crash window.
            PendingCardPackPresentation.Remember(_baseUrl, owner, operation.RequestId);
            try
            {
                var response = await operation.PostAsync<CardPackPurchaseRequest, CardPackPurchaseResponse>(
                    _baseUrl, "/shop/purchase-card-pack", sessionToken,
                    new CardPackPurchaseRequest { RequestId = operation.RequestId, ExpectedUnitGoldCost = unitCost, PackCount = quantity }, DescribeError, ct);
                ValidateReceipt(response, operation.RequestId, owner);
                if (response.ResolvedResourceGoldCost != totalCost ||
                    (response.IsInventoryPurchase ? response.ResolvedPackCount : 1) != quantity ||
                    (response.IsInventoryPurchase && response.ResolvedPackId != "general_5"))
                    throw new InvalidOperationException(After333Localization.T("error.shop_receipt_unverified"));
                if (response.IsInventoryPurchase)
                {
                    PendingCardPackPresentation.Clear(_baseUrl, owner, operation.RequestId);
                    if (response.ResolvedPackInventory.Count > 0)
                        AccountSessionState.ApplyPackInventory(response.ResolvedPackInventory);
                }
                await RefreshCollectionAsync(owner, sessionToken, ct);
                operation.Complete(response.ResolvedRequestId, response.ResolvedAccount.ResolvedId);
                return response;
            }
            catch
            {
                // Documented pre-commit rejection cleared the intent. Uncertain outcomes keep both markers.
                if (ContextMatches(owner, sessionToken) && !PendingAccountOperation.HasPending(_baseUrl, OperationType))
                    PendingCardPackPresentation.Clear(_baseUrl, owner, operation.RequestId);
                throw;
            }
        }

        public async Task<CardPackPurchaseResponse> GetCardPackPurchaseAsync(string sessionToken, string requestId, CancellationToken ct)
        {
            if (!Guid.TryParseExact(requestId, "D", out var id) || id == Guid.Empty)
                throw new ArgumentException("A valid purchase identity is required.", nameof(requestId));
            var owner = AccountSessionState.AccountId;
            EnsureContext(owner, sessionToken, ct);
            using var request = UnityWebRequest.Get(_baseUrl + "/shop/card-pack-purchases/" + requestId);
            request.SetRequestHeader("Accept", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + sessionToken);
            await AccountHttpTransport.SendAsync(request, ct);
            if (request.result != UnityWebRequest.Result.Success)
            {
                var code = ErrorCode(request);
                throw new CardPackReceiptException(code, DescribeError(request));
            }
            var response = JsonUtility.FromJson<CardPackPurchaseResponse>(request.downloadHandler.text);
            ValidateReceipt(response, requestId, owner);
            await RefreshCollectionAsync(owner, sessionToken, ct);
            return response;
        }

        private async Task RefreshCollectionAsync(string owner, string token, CancellationToken ct)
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

        internal static void ValidateReceipt(CardPackPurchaseResponse response, string requestId, string owner)
        {
            if (response?.ResolvedAccount == null || response.ResolvedWallet == null ||
                !string.Equals(response.ResolvedRequestId, requestId, StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(response.ResolvedAccount.ResolvedId, owner, StringComparison.OrdinalIgnoreCase) ||
                response.ResolvedResourceGoldCost <= 0)
                throw new InvalidOperationException(After333Localization.T("error.shop_receipt_unverified"));
            if (response.IsInventoryPurchase)
            {
                if (response.ResolvedCardIds.Count != 0)
                    throw new InvalidOperationException(After333Localization.T("error.shop_receipt_unverified"));
                return;
            }
            if (response.ResolvedCardIds.Count <= 0 || response.ResolvedCardIds.Count > MaxReceiptCardCount)
                throw new InvalidOperationException(After333Localization.T("error.shop_receipt_unverified"));
            foreach (var card in response.ResolvedCardIds)
                if (string.IsNullOrWhiteSpace(card) || card != card.Trim())
                    throw new InvalidOperationException(After333Localization.T("error.shop_cards_unverified"));
        }

        private static string ErrorCode(UnityWebRequest request)
        {
            try { return JsonUtility.FromJson<ApiErrorEnvelope>(request.downloadHandler?.text)?.ResolvedError?.ResolvedCode; }
            catch { return null; }
        }

        private static string DescribeError(UnityWebRequest request) => ErrorCode(request) switch
        {
            "insufficient_resource_gold" => After333Localization.Tf("shop.pack_no_gold", EconomyConfigState.CardPackGoldCost),
            "price_changed" => After333Localization.T("error.shop_pack_price_changed"),
            "client_update_required" => After333Localization.T("error.update_required"),
            "operation_cancelled" => After333Localization.T("shop.op_pack_cancel"),
            "card_pack_pool_unavailable" => After333Localization.T("error.shop_pack_unavailable"),
            "card_pack_receipt_unavailable" => After333Localization.T("error.shop_pack_receipt_unavailable"),
            "card_pack_purchase_not_found" => After333Localization.T("error.shop_pack_purchase_not_found"),
            _ => After333Localization.T("error.shop_pack_result_unverified")
        };
    }

    [Serializable] public sealed class CardPackPurchaseRequest { public int PackCount = 1; public string RequestId; public long ExpectedUnitGoldCost; }
    [Serializable] public sealed class CardPackPurchaseResponse
    {
        public string RequestId, requestId;
        public bool Replayed, replayed;
        public long ResourceGoldCost, resourceGoldCost;
        public AuthAccountDto Account, account;
        public WalletDto Wallet, wallet;
        public string[] CardIds, cardIds;
        // CC-20261213-03: drawn copies that became gold because the card already had every copy for Lv.3.
        public long SurplusGold, surplusGold;
        public CardCopyConversionDto[] SurplusConversions, surplusConversions;
        public long ResolvedSurplusGold => SurplusGold != 0 ? SurplusGold : surplusGold;
        public CardCopyConversionDto[] ResolvedSurplusConversions =>
            SurplusConversions != null && SurplusConversions.Length > 0 ? SurplusConversions : surplusConversions;
        // AG-20261213-02: new shop purchases credit user_pack_inventory instead of drawing cards immediately.
        public string PackId, packId;
        public int PackCount, packCount;
        public PackInventoryItemDto[] PackInventory, packInventory;
        public string ResolvedPackId => !string.IsNullOrWhiteSpace(PackId) ? PackId : (packId ?? string.Empty);
        public int ResolvedPackCount => PackCount != 0 ? PackCount : packCount;
        public IReadOnlyList<PackInventoryItemDto> ResolvedPackInventory =>
            PackInventory != null && PackInventory.Length > 0 ? PackInventory : (packInventory ?? Array.Empty<PackInventoryItemDto>());
        public bool IsInventoryPurchase => ResolvedPackCount > 0 && !string.IsNullOrWhiteSpace(ResolvedPackId);
        public string ResolvedRequestId => !string.IsNullOrWhiteSpace(RequestId) ? RequestId : requestId;
        public bool ResolvedReplayed => Replayed || replayed;
        public long ResolvedResourceGoldCost => ResourceGoldCost != 0 ? ResourceGoldCost : resourceGoldCost;
        public AuthAccountDto ResolvedAccount => !string.IsNullOrWhiteSpace(Account?.ResolvedId) ? Account : account;
        public WalletDto ResolvedWallet =>
            Wallet != null && (wallet == null || Wallet.ResolvedResourceGold != 0 || Wallet.ResolvedTickets != 0 || Wallet.ResolvedStardust != 0)
                ? Wallet
                : wallet;
        public IReadOnlyList<string> ResolvedCardIds =>
            CardIds != null && CardIds.Length > 0 ? CardIds : (cardIds ?? Array.Empty<string>());
    }
}
