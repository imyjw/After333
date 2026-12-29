using System;
using System.Threading;
using System.Threading.Tasks;
using Project333.Runtime.Presentation.Localization;
using UnityEngine;
using UnityEngine.Networking;

namespace Project333.Runtime.Application.Accounts
{
    public sealed class ServerCardCollectionClient
    {
        private readonly string _baseUrl;

        public ServerCardCollectionClient(string baseUrl)
        {
            _baseUrl = string.IsNullOrWhiteSpace(baseUrl)
                ? "http://127.0.0.1:7333"
                : baseUrl.TrimEnd('/');
        }

        public async Task<UpgradeCardResponse> UpgradeCardAsync(
            string sessionToken,
            string cardId,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                throw new InvalidOperationException(After333Localization.T("error.account_login_required"));
            }

            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new InvalidOperationException(After333Localization.T("error.upgrade_no_card"));
            }

            CheckSession(sessionToken, cancellationToken);
            if (PendingAccountOperation.HasAnyPending(_baseUrl)) throw new InvalidOperationException(After333Localization.T("collection.pending_result"));
            using var operation = PendingAccountOperation.Begin(_baseUrl, "card_upgrade", cardId,
                AccountSessionState.GetOwnedCardUpgradeLevel(cardId));
            // CC-20261213-03: send the cost shown for that level; the server refuses a different cost before charging.
            EconomyConfigState.TryGetNextUpgradeCost(operation.ExpectedUpgradeLevel, out var shownCost);
            var request = new UpgradeCardRequest { CardId = cardId, RequestId = operation.RequestId,
                ExpectedUpgradeLevel = operation.ExpectedUpgradeLevel, ExpectedCopyCount = shownCost.RequiredCopyCount,
                ExpectedGoldCost = shownCost.RequiredResourceGold, ExpectedStardustCost = shownCost.RequiredStardust };
            var response = await operation.PostAsync<UpgradeCardRequest, UpgradeCardResponse>(
                _baseUrl, "/cards/upgrade", sessionToken, request, BuildErrorMessage, cancellationToken);
            CheckSession(sessionToken, cancellationToken);
            if (response?.ResolvedUpgradedCard == null || response.ResolvedWallet == null || response.ResolvedCollectionSummary == null ||
                !string.Equals(response.ResolvedUpgradedCard.ResolvedCardId, cardId, StringComparison.OrdinalIgnoreCase) ||
                response.ResolvedUpgradedCard.ResolvedUpgradeLevel != operation.ExpectedUpgradeLevel + 1)
            {
                throw new InvalidOperationException(After333Localization.T("error.upgrade_no_result"));
            }

            operation.Complete(response.ResolvedRequestId, response.ResolvedAccount?.ResolvedId);
            return response;
        }

        public const string CopyPurchaseOperation = "card_copy_purchase";

        // CC-20261213-03: buy copies of one card for account gold (never beyond what that card still needs for Lv.3).
        public async Task<PurchaseCardCopiesResponse> PurchaseCardCopiesAsync(
            string sessionToken,
            string cardId,
            int quantity,
            long expectedUnitGoldCost,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(sessionToken)) throw new InvalidOperationException(After333Localization.T("error.account_login_required"));
            if (string.IsNullOrWhiteSpace(cardId)) throw new InvalidOperationException(After333Localization.T("error.buy_no_card"));
            if (quantity <= 0) throw new InvalidOperationException(After333Localization.T("error.buy_no_quantity"));
            CheckSession(sessionToken, cancellationToken);
            if (PendingAccountOperation.HasAnyPending(_baseUrl)) throw new InvalidOperationException(After333Localization.T("collection.pending_result"));
            using var operation = PendingAccountOperation.Begin(_baseUrl, CopyPurchaseOperation);
            var request = new PurchaseCardCopiesRequest { CardId = cardId, Quantity = quantity, RequestId = operation.RequestId,
                ExpectedUnitGoldCost = expectedUnitGoldCost };
            var response = await operation.PostAsync<PurchaseCardCopiesRequest, PurchaseCardCopiesResponse>(
                _baseUrl, "/cards/purchase-copies", sessionToken, request, BuildErrorMessage, cancellationToken);
            CheckSession(sessionToken, cancellationToken);
            ValidateCopyReceipt(response, cardId, quantity, expectedUnitGoldCost);
            operation.Complete(response.ResolvedRequestId, response.ResolvedAccount?.ResolvedId);
            return response;
        }

        private static void CheckSession(string token, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            if (!string.Equals(AccountSessionState.SessionToken, token, StringComparison.Ordinal))
                throw new OperationCanceledException(ct);
        }

        internal static void ValidateCopyReceipt(PurchaseCardCopiesResponse response, string cardId, int quantity, long unitGold)
        {
            if (response?.ResolvedCard == null || response.ResolvedWallet == null ||
                !string.Equals(response.ResolvedCard.ResolvedCardId, cardId, StringComparison.OrdinalIgnoreCase) ||
                quantity <= 0 || response.ResolvedQuantity != quantity || unitGold <= 0 ||
                response.ResolvedUnitGoldCost != unitGold || unitGold > long.MaxValue / quantity ||
                response.ResolvedResourceGoldCost != unitGold * quantity)
                throw new InvalidOperationException(After333Localization.T("error.buy_no_result"));
        }

        private static string BuildErrorMessage(UnityWebRequest webRequest)
        {
            var body = webRequest.downloadHandler?.text;
            if (!string.IsNullOrWhiteSpace(body))
            {
                try
                {
                    var error = JsonUtility.FromJson<ApiErrorEnvelope>(body);
                    var resolvedError = error?.ResolvedError;
                    if (resolvedError != null && !string.IsNullOrWhiteSpace(resolvedError.ResolvedCode))
                    {
                        switch (resolvedError.ResolvedCode)
                        {
                            case "card_upgrade_conflict":
                                return After333Localization.T("error.upgrade_level_changed");
                            case "card_not_owned":
                                return After333Localization.T("collection.upgrade_unowned");
                            case "max_level_reached":
                                return After333Localization.T("error.upgrade_max_level");
                            case "insufficient_card_copies":
                                return After333Localization.T("error.upgrade_no_copies");
                            case "insufficient_resource_gold":
                                return After333Localization.T("error.upgrade_no_gold");
                            case "insufficient_stardust":
                                return After333Localization.T("error.upgrade_no_stardust");
                            case "card_definition_not_found":
                                return After333Localization.T("error.card_not_found");
                            case "upgrade_cost_not_found":
                                return After333Localization.T("error.upgrade_cost_missing");
                            case "price_changed":
                                return After333Localization.T("error.cost_changed");
                            case "client_update_required":
                                return After333Localization.T("error.update_required");
                            case "card_copies_complete":
                                return After333Localization.T("collection.buy_maxed_status");
                            case "copy_purchase_exceeds_need":
                                return string.IsNullOrWhiteSpace(resolvedError.ResolvedMessage)
                                    ? After333Localization.T("error.buy_over_limit")
                                    : After333Localization.LocalizeKoreanMessage(resolvedError.ResolvedMessage, "error.");
                            case "card_not_purchasable":
                                return After333Localization.T("error.buy_unavailable");
                            case "invalid_copy_quantity":
                                return After333Localization.T("error.buy_invalid_quantity");
                        }

                        return $"Server error [{resolvedError.ResolvedCode}]: {resolvedError.ResolvedMessage}";
                    }
                }
                catch
                {
                    // Fall back to the raw HTTP error below.
                }
            }

            return string.IsNullOrWhiteSpace(body)
                ? $"HTTP request failed: {webRequest.responseCode} {webRequest.error}"
                : $"HTTP request failed: {webRequest.responseCode} {webRequest.error} {body}";
        }
    }

    [Serializable]
    public sealed class UpgradeCardRequest
    {
        public string CardId;
        public string RequestId;
        public int ExpectedUpgradeLevel;
        // CC-20261213-03: the cost the app showed; required by the server.
        public int ExpectedCopyCount;
        public long ExpectedGoldCost;
        public long ExpectedStardustCost;
    }

    [Serializable]
    public sealed class PurchaseCardCopiesRequest
    {
        public string CardId;
        public int Quantity;
        public string RequestId;
        public long ExpectedUnitGoldCost;
    }

    [Serializable]
    public sealed class PurchaseCardCopiesResponse
    {
        public AuthAccountDto Account, account;
        public WalletDto Wallet, wallet;
        public OwnedCardDto Card, card;
        public int Quantity, quantity;
        public long UnitGoldCost, unitGoldCost, ResourceGoldCost, resourceGoldCost;
        public string RequestId, requestId;
        public bool Replayed, replayed;
        public AuthAccountDto ResolvedAccount => !string.IsNullOrWhiteSpace(Account?.ResolvedId) ? Account : account;
        public WalletDto ResolvedWallet => !string.IsNullOrWhiteSpace(Account?.ResolvedId) ? Wallet : wallet ?? Wallet;
        public OwnedCardDto ResolvedCard => !string.IsNullOrWhiteSpace(Card?.ResolvedCardId) ? Card : card;
        public long ResolvedUnitGoldCost => UnitGoldCost != 0 ? UnitGoldCost : unitGoldCost;
        public int ResolvedQuantity => Quantity != 0 ? Quantity : quantity;
        public long ResolvedResourceGoldCost => ResourceGoldCost != 0 ? ResourceGoldCost : resourceGoldCost;
        public string ResolvedRequestId => string.IsNullOrWhiteSpace(RequestId) ? requestId : RequestId;
    }

    [Serializable]
    public sealed class UpgradeCardCostDto
    {
        public int LevelFrom;
        public int LevelTo;
        public int RequiredCopyCount;
        public long RequiredResourceGold;

        public int levelFrom;
        public int levelTo;
        public int requiredCopyCount;
        public long requiredResourceGold;

        public int ResolvedLevelFrom => LevelFrom != 0 ? LevelFrom : levelFrom;
        public int ResolvedLevelTo => LevelTo != 0 ? LevelTo : levelTo;
        public int ResolvedRequiredCopyCount => RequiredCopyCount != 0 ? RequiredCopyCount : requiredCopyCount;
        public long ResolvedRequiredResourceGold => RequiredResourceGold != 0 ? RequiredResourceGold : requiredResourceGold;
    }

    [Serializable]
    public sealed class UpgradeCardResponse
    {
        public string RequestId;
        public string requestId;
        public bool Replayed;
        public bool replayed;
        public string ResolvedRequestId => string.IsNullOrWhiteSpace(RequestId) ? requestId : RequestId;
        public bool ResolvedReplayed => Replayed || replayed;
        public AuthAccountDto Account;
        public WalletDto Wallet;
        public CollectionSummaryDto CollectionSummary;
        public OwnedCardDto UpgradedCard;
        public UpgradeCardCostDto UpgradeCost;

        public AuthAccountDto account;
        public WalletDto wallet;
        public CollectionSummaryDto collectionSummary;
        public OwnedCardDto upgradedCard;
        public UpgradeCardCostDto upgradeCost;

        public AuthAccountDto ResolvedAccount => !string.IsNullOrWhiteSpace(Account?.ResolvedId) ? Account : account;
        public WalletDto ResolvedWallet => !string.IsNullOrWhiteSpace(Account?.ResolvedId) ? Wallet : wallet ?? Wallet;
        public CollectionSummaryDto ResolvedCollectionSummary => !string.IsNullOrWhiteSpace(Account?.ResolvedId) ? CollectionSummary : collectionSummary ?? CollectionSummary;
        public OwnedCardDto ResolvedUpgradedCard => !string.IsNullOrWhiteSpace(UpgradedCard?.ResolvedCardId) ? UpgradedCard : upgradedCard;
        public UpgradeCardCostDto ResolvedUpgradeCost => UpgradeCost ?? upgradeCost;
    }
}
