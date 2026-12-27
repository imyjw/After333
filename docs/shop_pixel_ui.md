# Shop Pixel UI

Reviewed 2026-12-27. The saved scene is `Assets/Shop_VSlice.unity` (shop visual version 4).
See [card packs](shop_card_packs.md), [account operation recovery](account_operation_retries.md)
and [rewarded ads](rewarded_ads.md) for transaction rules.

## Layout

The shop has four product panels in the safe area, ordered left to right.

| Panel | Offer | Destination after confirmation |
|---|---|---|
| TicketProductPanel | Game tickets. Starting a game requires three. | Ticket balance |
| CardPackProductPanel | General pack. Display the configured card count and odds. | Unopened inventory and general pack counter |
| StardustProductPanel | Yellow star fragments used for upgrades | Stardust balance |
| RewardedTicketProductPanel | One free game ticket for a verified ad | Ticket balance |

- The header shows tickets, Gold, Stardust and **general packs only**. The Open Packs button has a separate numeric badge for **all** unopened packs, hidden at zero. The compact button is 196 × 65 at the reference resolution. Keep the badge inside its right edge so it clears Settings.
- The shop uses MerchantPanel, MerchantBuy and MerchantAd. MerchantPackOpen and MerchantBadge style the header. Five independent light regions animate over the fixed background. Reward icons travel from product art to wallet icons. General packs go to the general pack icon.
- Product copy uses the Korean and English UI catalogs. Leave the idle status bar empty. Show the actual purchase result, recovery notice or error when relevant.

## Purchase and recovery

- The quantity dialog shows unit price, total and balance before and after the purchase. Cancel or Back closes it without spending. Confirm rechecks account, session, server, price, quantity limit and available Gold. The upper bound is 100, subject to affordability and server support. Legacy servers accept one pack at a time.
- An unresolved account operation locks purchases, ads and Open Packs. Recovery runs automatically. A successful background refresh clears an obsolete load failure while preserving a newer purchase message.
- Remaining ad rewards come from the server. Zero disables only the ad offer. Refresh the quota after resuming and at the daily reset. A skipped or rejected ad cannot trigger a reward animation. Only a positive, confirmed grant for an ad shown on this visit and in this session can trigger it.
- Preserve the original ad button and status under RewardedTicketProductPanel. Preserve custom components such as ButtonTouchSound. The visual builder guards dirty scenes. See [editable scenes](editable_scene_layouts.md) for the shared editing workflow.

## Integration checks

Run ShopCardPackIntegrationTests, ShopStep6AnimationTests, ShopEditableLayoutTests,
AccountWalletViewTests, CardPackOpeningSceneTests, ShopCardPackRevealViewTests,
RewardedTicketStatusTests, RewardedAdServiceRegistryTests, TutorialRuntimeIsolationTests
and UiLocalizationPhase2Tests in the isolated Unity copy. For visual checks, use a separate
run and restore the previous language afterwards. Check 4:3, 16:9 and 20:9 with both
languages, including the three-digit badge and the maximum-quantity dialog.

## Historical editor layout validation (2026-10-23)

Isolated Unity6000.3.12f1: the pre-fix native scene fails the saved-card-pack check1/1. After automatic version3 preparation, 32/32 EditMode checks pass, including existing card-pack purchase/reveal UI tests. New checks open/reopen the saved scene without runtime initialization, verify all three products and native card-pack artwork, preserve both supplied ticket icons, keep custom button position/font/sound across repeated initialization, and verify an already-dirty scene is not saved over. Updating the Gold icon cannot downgrade version3. The isolated scene was also rendered without Play for visual review.

Evidence: session visualization ShopEditableLayout_20261023/{Baseline.xml,Final.xml,shop-before-play.png,verification.json,task.patch}. The source scene is not overwritten from the isolated copy: the user's Editor runs the migration under its normal dirty-scene safeguards. No app build/install, live purchase/ad/provider test, server deployment or DB operation was performed.
