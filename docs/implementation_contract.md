# Implementation contract reference

2026-10-20 문서 동기화: 현재 기본값은 [전투 규칙](battle_rules.md)·[카드 목록](card_catalog.md), 운영 전환/백업은 [현재 상태](current_project_status.md)를 따른다. 아래 보존된 과거 whitelist·운영/미구현 표현으로 이미 구현된6단계 튜토리얼·카드팩·트랩·온라인 계정 기능을 되돌리지 않는다.

Extracted from the active project's AGENTS.md on 2026-09-21 so detailed rules are read only when relevant. This is a reference document, not an instruction to preload its entire contents.

## Authority and known legacy wording

User-confirmed decisions and the current rule documents take precedence: battle_rules.md, game_design.md, draft_rules.md, then meta_rules.md. Read the section needed for the task, not this complete file by default. Keep all relevant Golden Tests obligations.

The following retained wording is historical where it conflicts with those sources:
- Power Plant now uses its owner-activated, once-per-turn ability from the summon turn; its historical automatic turn-start conversion is removed. See active_effects.md.
- Unit races supersede the legacy Robot special-effect/classification wording. Erasure does not suppress races; see battle_rules.md and unit_races.md.
- Resource Gold is implemented persistent meta currency, not outside current scope.
- The summarized turn sequence below is incomplete; use battle_rules.md for Timed Bomb, Power Plant, upkeep and Sealbound timing.
- Broad whitelist prohibitions do not ban effects already explicitly locked in current battle/card rules, including revival, stat changes and persistent damage. Stun/Freeze were explicitly requested on 2026-10-01; use their current battle_rules.md definitions instead of the historical prohibition on adding such statuses.
- Ad placement wording differs between older instructions and rewarded_ads.md; verify the current task, implementation and dedicated ad document before changing placement.
- "Deferred shop" does not prohibit confirmed server ticket purchases or the 33 Resource Gold/10-card pack purchase and opening presentation. Pack rarity probabilities are fixed at 40/30/18/9/3%; see [shop_card_packs.md](shop_card_packs.md).
- Confirmed current TrapSpell installation/activation, permanent defense spells, paid ManaCannon attacks, live Gold-based ATK and source-bound Orc auras are implemented features; the historical whitelist below does not prohibit them. Use battle_rules.md and the per-card definitions rather than asking again for already accepted behavior.
- New cards still require explicit upgrade eligibility and Lv.1–13 increments. The current authoring/release process is in card_authoring_checklist.md, including native catalog, draft and actual reward-pool eligibility.
- Current battle modes are normal human-first/20-second AI fallback plus a per-run Bonus Dungeon (formerly Gold Dungeon). Reconnect is 70 seconds; historical offline-only or separate PVE/PVP launch descriptions below do not override battle_modes.md.
- special_effects.md is descriptive and may record unresolved discrepancies; it does not override battle_rules.md.

The unmodified original is in archive/AGENTS_Project333_before_2026-09-21.md. The content below is retained to avoid dropping implementation constraints during this harness-only cleanup.

---
# AGENTS

## Purpose

This file defines the non-negotiable implementation contract for the current project.

- Do not invent missing rules.
- If a behavior is not fixed in the source documents, stop and ask.
- If this file and a rules document conflict, the rules document wins.

## Source Of Truth

Use documents in this order:

1. `docs/battle_rules.md`
2. `docs/game_design.md`
3. `docs/draft_rules.md`
4. `docs/meta_rules.md`

If a rule is still marked `TBD`, do not guess.

For the card-authoring workflow, use `docs/card_authoring_checklist.md`.

## New Card Upgrade Contract

User requirement confirmed 2026-09-12:

- For every new card, request its upgrade eligibility and exact stat/effect increments at each level 1 through 13 before implementing that card's upgrade behavior.
- Do not assign a default schedule based on card type, rarity, attack capability, similarity to another card, or existing shared-code fallback. Unit/building classification does not authorize automatic standard or HP-only growth.
- The user may supply grouped levels or explicitly select an existing schedule for that card, provided all levels are unambiguous. Reuse an already supplied answer; do not ask for the same confirmation again.
- If any required level or changed stat is unclear, keep that part unimplemented and ask for the missing information. Unrelated card work can continue.
- Record the accepted schedule in docs/meta_rules.md and the card documentation; verify per-level gains, Lv.3 totals and actual summoned/spell values. Existing cards change only when the user requests that change.
- Current explicit corrections (max Lv.3, cumulative gains, 2026-12-11): Cerberus gets HP +1 at Lv.1, ATK +1/HP +2 at Lv.2 and ATK +1/HP +3 at Lv.3; ManaPond gets HP +1/+2/+3 at Lv.1/2/3 and never ATK. Full table: `meta_rules.md#card-upgrade-costs`.

## Product Naming

- The public game name is `33OR3` (digits 33, capital letters O and R, digit 3; user decision 2026-12-18). The previous public name was `After333`.
- The separate per-paid-run mode is publicly named `보너스 던전` / `Bonus Dungeon` (2026-12-12: one attempt per run, a win also adds one run win; previously `골드 던전` with three attempts). Keep its existing `ai_challenge` mode key and `/ai-challenge/*` API routes; the public naming change does not rename internal identifiers. The 2026-10-09 rule change gave each 3-ticket run its own attempts without midnight resets; since 2026-12-12 that is one attempt.
- Player-facing titles, build names, server display names, and public test documents must use `33OR3`.
- Existing internal identifiers remain `Project333` or `After333*` for compatibility unless a dedicated migration is explicitly requested.
- Do not rename the `Project333` C# namespaces, assembly names, asset/resource paths, `PROJECT333_*` environment variables, PostgreSQL database name, command-line switches, or PlayerPrefs keys as part of a branding-only change.

## Current Implementation Scope

Implement the current account-backed online PvP foundation:

- server-backed guest account login and session restore
- first-party Game ID, implemented Google login and extensible social-login account schema
- account-owned tickets, Resource Gold, card collection, and card upgrade state
- server-authoritative 33 Resource Gold card packs with atomic immediate 10-card grants, durable receipts/cancellation, saved request recovery and opening presentation (shop_card_packs.md)
- server-verified rewarded video ticket grants
- administrator gift inbox for tickets and Resource Gold; local-only dispatch and server-authoritative one-time claim (docs/gift_inbox.md)
- draft deck building, draft resume data, and saved run decks
- 33 wins / 3 losses run loop with run-end rewards
- normal matchmaking with a human opponent first and a server AI fallback after 20 seconds
- separate Bonus Dungeon (formerly Gold Dungeon) using the completed active run deck: 1 admission per run started with 3 tickets (2026-12-12), no midnight reset, 10 Resource Gold plus one run win per win, no run loss on a loss, server-cancellation refund only to the original run (docs/battle_modes.md)
- server-authoritative 1:1 PvP command handling
- account-based PvP matchmaking and reconnect groundwork
- Unity clients sending intended commands only
- server-authored StateView/BattleEvents as the source of presented battle state

Do not implement yet unless explicitly requested:

- ranked matchmaking
- MMR or seasons
- real-money purchase flows beyond the confirmed Resource Gold ticket/card-pack purchases
- additional social OAuth providers such as Kakao and Naver
- production anti-cheat beyond server-side rule validation
- resuming unfinished battles after server restart (user policy: cancel without win/loss; see docs/battle_rules.md)

## Rewarded Ad Contract

- Rewarded ads are opt-in and currently appear only on the Game Start scene.
- One verified completion grants `1` account ticket.
- Temporary limits are `10` rewards per UTC day and a `30`-second reward cooldown per account.
- Unity ad callbacks are presentation signals only and must never mutate the wallet directly.
- Only a valid provider server-to-server callback may grant the ticket.
- Provider event IDs and reward attempts must be persisted and idempotent.
- The provider private key is server-only and must never be stored in Unity assets, scenes, builds, or source control.

## Online PvP Scope

The current PvP target is account-based matchmaking and reconnectable 1:1 battles.

- Guest accounts are real server accounts.
- Game ID login and social login must link to `auth_identities` instead of creating client-local profiles.
- A matchmaking request must be associated with an authenticated account.
- A battle seat must be recoverable from account identity, match id, and server-side match-player rows.
- Reconnect must reattach the same account to the same seat when the match is still active or in reconnect grace.

The earlier custom-room 1:1 prototype remains useful only as a smoke-test path.

- The server owns the true battle state.
- Unity clients send intended battle commands only.
- Clients must not decide final battle results.
- Clients must not send damage, healing, resource, draw, or winner results as authority.
- Server-side battle resolution must use the same command/rules model as local battle.
- Hidden information must be filtered per viewer.
- A player may see their own hand and public board state.
- A player may see only the opponent's public board state and hidden-zone counts.
- Start with fixed decks or already drafted deck lists.
- Do not add ranked matchmaking until custom-room PvP works.

## Battle Gateway Contract

Online work must pass through a gateway boundary.

- Presentation code should depend on `IBattleGateway` for battle actions.
- `LocalBattleGateway` must preserve the existing offline behavior.
- Future online gateways must treat the remote server as authoritative.
- Do not make UI code directly decide command success for online play.
- Do not bypass existing battle services when resolving local commands.

## Battle Invariants

### Board And Coordinates

- Each player has a `5x2` field.
- Coordinates use `(column, row)`.
- `column = 0..4` from left to right.
- `row = 0` is the front row.
- `row = 1` is the back row.
- One tile can hold at most one occupant.
- Units and buildings occupy field tiles.
- Persistent spells do not occupy field tiles.

### Master Unit

- Each player starts with a Master Unit already on the field.
- Master start position is `(2,1)`.
- Master occupies `1x1`.
- Master is movable.
- Master is a melee attacker.
- Master stats are `333 HP` and `3 ATK`.
- Master follows the same targeting and melee-versus-melee counterattack rules as a normal melee unit.
- A player loses when their Master HP reaches `0` or below.

### Battle Start

- First player is random.
- Each player's deck is shuffled independently before either opening hand is drawn.
- First player starts with `5` cards.
- Second player starts with `5` cards.
- Starting resources are:
  - mana `0`
  - qi `0`
  - power `0`
  - gold `3` for the first player / `4` for the second player, assigned before mulligan

### Mulligan

- Each player may mulligan once.
- Mulligan is partial.
- Selected copies stay outside the deck while the same number of replacements are drawn.
- Another copy of the same card type may still be drawn.
- Selected copies return after the replacement draw, then the deck is shuffled.
- PvE AI keeps its opening hand without replacing cards.
- PvP players choose simultaneously and battle waits for both confirmations.
- Mulligan selection has a server-authoritative `33`-second limit; timeout keeps the current hand.
- Mulligan does not grant a Coin card.
- Opening cards are presented as large card images in a dedicated center-screen overlay.
- A player selects replacement cards in that overlay and confirms once.
- Confirmed replacement cards appear in the selected positions immediately.
- The first PvP player to confirm sees their replacement result while `상대의 멀리건을 기다리는 중...` remains visible.
- After both players confirm, the final mulligan result remains visible for `3` seconds before the overlay closes.

### Turn Structure

Confirmed 2026-10-26. Turn start uses this authoritative order:

1. Refresh the active occupants' attack readiness and remaining attack counts (Sealbound restrictions stay in force).
2. Grant base Gold: no extra Gold on battle turns 1/2; +3 from turn 3 onward (opening balances stay 3/4).
3. Resolve scheduled direct destruction such as Cheonra Jimang, including destruction chains.
4. Resolve persistent turn-start damage: Fallout on both fields, then Timed Bomb countdown/detonation, then Firewall/Biochemical Bomb tile hazards. Bombs retain creation order; Firewall and Biochemical Bomb share cast order. Resolve destruction chains after each effect group.
5. Surviving active occupants produce resources, then owned persistent spells grant resources and advance their owner-start duration.
6. Charge surviving occupants' Power consumption and update Drained, preserving Power-first / Gold 1:1 substitution and fixed tile order.
7. Resolve active Robot Factory card generation.
8. Resolve the base draw (1 card) and any empty-deck damage.
9. Resolve Demon King revival on both fields, then ordinary Sealbound owner-start countdown/release.
10. Enter the actionable Main phase.

If damage or a destruction chain ends the battle, stop immediately; no later production, payment, factory, draw, release or Main transition occurs. Base Gold and readiness have already resolved. A producer killed before step 5 produces nothing, and a dead occupant pays no Power or substitute Gold. The following Turn End remains separate from this start sequence.

### Resources

- Battle resources are mana, qi, power, and gold.
- Resource Gold is meta currency and is out of scope for the current slice.
- Base turn gain:
  - draw `1`
  - gold `3`
  - mana `0`
  - qi `0`
  - power `0`
- Exception: on battle turns `1` and `2`, neither player receives base gold; the initial `3` / `4` gold has already been assigned during battle setup.
- From battle turn `3` onward, the active player gains the normal base `gold +3`. Card-based resource gains are unchanged, including on opening turns.
- Units and buildings may grant `mana +n`, `qi +n`, `power +n`, or `gold +n` at turn start.
- All battle resources have no maximum.
- Unspent battle resources persist between turns.
- Unit, building, and spell cards all pay their listed battle-resource costs.
- Gold can substitute for missing mana, qi, and power at a `1:1` rate for every resource payment,
  including card costs and ongoing upkeep.
- Typed resources are spent first when available, then gold covers any remaining mana/qi/power deficit, and finally any listed gold cost is paid from gold.
- Ongoing payment exists only when a rule or card text explicitly says so.

### Hand, Deck, And Draw Failure

- Maximum hand size is `13`.
- If a draw would exceed hand size:
  - the card is not drawn
  - it does not remain in the deck
  - it does not go to discard
  - it is removed
- Discard pile is never reshuffled into the deck.
- If a player attempts to draw from an empty deck, the draw fails and that player's Master takes damage instead.
- Draw-failure damage sequence is `3, 6, 9, 12, 15, ...`

### Main Phase Actions

Legal main-phase actions are:

- summon unit
- summon building
- move movable unit
- attack with eligible attacker
- play spell
- end turn

No separate global action-point system exists.

### Movement

- A movable unit can move to any empty tile on its owner's field.
- If the chosen destination tile contains another allied movable unit, the two units swap positions instead of blocking the action.
- Movement is direct.
- Occupied tiles that do not contain another allied movable unit cannot be moved onto.
- Buildings cannot move.
- Immobile units cannot move.
- A movable unit may move on the turn it is summoned.

### Attack Availability

- Units normally attack once per turn.
- Some effects may allow more than one attack.
- Units normally cannot attack on the turn they are summoned unless an effect says otherwise.
- Rush (`hasRush: true`) removes only that summon-turn attack restriction for a unit played from hand.
- Rush does not grant extra attacks or bypass targeting, `0` ATK, Drained, or other attack restrictions.
- Erasure applied during the summon turn suppresses Rush and restores normal summoning sickness.
- Replicate (`hasReplicate: true`) creates one temporary same-CardId hand copy only after a successful play.
- Replicate is legal on units, buildings, and spells, including cards whose printed total cost is `0`.
- Replicate copies retain Replicate, use original definition costs/rules, retain account upgrade level resolution, and do not inherit temporary in-hand changes.
- Unused Replicate copies vanish without entering discard at the end of their owner's turn.
- Some buildings can attack.
- Any attack-capable building is always ranged.
- Attack-capable buildings normally cannot attack on the turn they are summoned unless an effect says otherwise.

### Targeting

- Melee obeys front-row blocking.
- In a given enemy column, if the front-row tile is occupied by a blocker, melee cannot target the back-row tile in that column.
- If the front-row tile is empty, or occupied only by a drained unit, melee may target the back-row tile.
- Ranged can target any enemy occupied tile regardless of front-row blockers.
- Units, buildings, and Master Units are valid field occupants.

### Combat Resolution

- Only melee-versus-melee causes counterattack.
- Melee-versus-melee damage is simultaneous.
- Both sides can die in the same combat.
- Normal attacks and counterattacks use the acting occupant's own damage type.
- Physical damage uses `max(0, original damage - Physical Defense)`.
- Magic damage uses `max(0, original damage - Magic Defense)`.
- Fixed damage ignores Physical Defense and Magic Defense.
- Every active `hitsPerAttack: n` effect applies to both normal attacks and eligible melee counterattacks for all cards. Apply defense and prevention separately to every hit.
- Each declared attack causes one counterattack sequence using the initial counterattacker's own effective hit count and per-hit ATK captured at action start. Attack and counterattack hit counts are independent, never multiplied together.
- The final melee hit and the complete counterattack sequence resolve before survivor-only LifeSteal and defeat removal. The initially eligible counterattacker completes its captured hits even if either participant reaches `0` HP during that attack action.
- Erasure reduces an otherwise eligible counterattack to one hit; Drained and Sealbound prevent it. Existing melee-only and initial-Shielder counterattacker selection rules remain in force.
- LifeSteal heals only the actual HP removed after damage mitigation.
- Normal attacks/Piercing resolve the protected target's mitigation before Shielder mitigation; overflow does not repeat target mitigation. Single-target damage spells retain Shielder-first mitigation followed by target mitigation on overflow.
- Apply all damage from one attack or effect first.
- After that single attack or effect finishes resolving, remove any unit or building with `0` or less HP immediately.
- Vacated tiles become empty immediately.

### Buildings

- Buildings occupy tiles.
- Buildings can be targeted.
- Buildings participate in front-row blocking.
- Some buildings can attack.
- Any attacking building is always ranged.

### Spells

- Spell cards can only be used during their owner's main phase.
- Spell targets are defined by card text.
- Non-persistent spells resolve immediately and then go to discard immediately.
- Persistent spells create effects in a separate persistent zone outside the field.
- Persistent spells do not occupy tiles.
- Persistent spells are not normal attack targets.
- The spell card itself goes to discard when cast.
- Persistent spells have no default duration.
- Their end condition must be defined by card text.

### Power Consumption (전력 소모)

- The `전력 소모:n` special effect uses the existing `sciencePowerUpkeep > 0` numeric field on units/buildings. Pay n Power each owner turn start; Power-first and 1:1 Gold substitution remain confirmed rules. Preview tooltip `전력소모: n` always includes the explanatory `방전` side tooltip. Existing saved fields and gateway state are unchanged.
- Power payment happens after direct destruction and turn-start damage (Fallout, Timed Bomb, Firewall/Biochemical Bomb and destruction chains), then survivor/persistent-spell resource gains, and before Robot Factory and the base draw. Dead occupants pay neither Power nor substitute Gold.
- Payment is automatic in this fixed order:
  - `(0,0), (0,1), (1,0), (1,1), (2,0), (2,1), (3,0), (3,1), (4,0), (4,1)`
- Empty tiles are skipped.
- Occupants with `sciencePowerUpkeep <= 0` are skipped.
- Power is spent first, then gold substitutes for any missing power at a `1:1` rate.
- If full payment can be made, pay it and keep the occupant active.
- If full payment cannot be made, do not partially pay.
- Any unit or building that cannot be fully paid becomes or remains drained.

### Drained State

When drained, the occupant:

- cannot attack
- cannot move
- cannot counterattack
- cannot activate effects
- has its effects and special effects nullified
- treats Physical Defense and Magic Defense as `0`
- takes triple damage from every incoming physical, magic, or fixed damage instance
- still occupies its tile
- can still be targeted
- does not participate in front-row blocking

A drained occupant remains drained through that turn's draw/resource step.
It does not contribute effects during that step.
After resources are gained, if power payment succeeds, it becomes active from that point onward.

### Erasure State

When affected by Erasure (`망각`), the occupant:

- may attack, counterattack, and move when its baseline rules allow
- cannot activate card effects or special traits
- has all combat-time ATK, max-HP, Physical Defense, and Magic Defense modifiers present at application removed
- returns to its account-upgraded summon baseline without healing current HP
- immediately clears Drained, pays no science power upkeep, and cannot become Drained
- keeps baseline attack type, damage type, movement permission, tile size, ATK/HP, defenses, and account upgrade stats
- accepts buffs and debuffs applied after Erasure normally
- retains unit races, but has effects such as Berserker, multi-hit, extra attacks, Endure, Shielder, LifeSteal, Rush, resource production, Robot Factory, SpellPower, Hiding, Flying, and Invincible suppressed
- still occupies its tile, uses baseline defenses, takes normal damage, and participates in front-row blocking
- remains Erasure until it leaves the field
- cannot be applied to a Sealbound occupant; a Sealbound target remains unchanged and its attached effects are not removed

### Sealbound State

- Unit and Building cards use `sealboundOwnerTurnStarts: n`; omitted or `0` means no Sealbound.
- A value of `1` or greater applies Sealbound immediately on summon. Master Units cannot be Sealbound.
- The counter decreases only at the final step of each later owner turn start. Release therefore contributes no resources, upkeep, or turn-start effects during that same turn start.
- Sealbound occupants occupy their tiles but cannot attack, counterattack, move, exchange positions, activate effects, pay upkeep, receive Erasure, or participate in front-row blocking.
- Sealbound occupants cannot be targeted or affected by attacks, spells, area damage, healing, buffs, or debuffs and are excluded from Shielder and Robot searches.
- A released occupant may attack on the release turn only if it has Rush. Otherwise it can attack from its following owner turn.
- StateView and reconnect snapshots preserve Sealbound, its remaining counter, and Rush.

### Hiding State

- Only Unit cards may use `hasHiding: true`; Buildings and Master Units cannot have Hiding.
- A Hiding Unit cannot be targeted by an opponent's normal attack or opponent's single-target spell, but area effects still affect it.
- A Hiding Unit does not participate in front-row blocking and its Shielder is inactive.
- A legal normal-attack declaration reveals Hiding before the first hit, LifeSteal, and counterattack resolve. Rejected attacks do not reveal it.
- Actual HP loss from any damage source (normal attack, counterattack, Piercing, spell, or effect) reveals Hiding; fully prevented damage does not.
- Entering Drained or Erasure permanently reveals Hiding. Clearing Drained does not restore it.
- Sealbound takes priority. Erasure cannot reveal a Sealbound Hiding Unit, and it becomes hidden when released unless already revealed.
- StateView and reconnect snapshots preserve `HasHiding` and `HidingRevealed`.

### Flying State

- Unit and Building cards may use `hasFlying: true`; Master Units may receive Flying through runtime battle setup.
- A non-Flying melee normal attack may target an active Flying occupant under ordinary Hiding, Sealbound and front-row rules. Its direct and Piercing damage is halved after defense/state modifiers, rounded down; ranged and active Flying attacks are not reduced.
- A Flying melee attacker ignores front-row blocking, and an active Flying occupant does not participate in front-row blocking.
- Normal melee counterattack rules still apply when a Flying melee attacker legally attacks a melee defender.
- Flying does not prevent spells, effects, healing, buffs, or debuffs and does not change movement rules.
- A Flying Shielder may redirect a non-Flying melee normal attack. For normal attacks/Piercing, resolve the protected target's defense/state/Flying first, then the Shielder's defense/state; never apply the Shielder's Flying or repeat target mitigation on overflow. Counterattacks from non-Flying melee occupants also apply Flying reduction per hit after defense. Spells do not receive Flying damage reduction.
- Drained and Erasure suppress Flying. Clearing Drained restores it; an Erasure occupant remains suppressed and blocks normally.
- Hiding and Sealbound targeting rules take priority. Robot Fusion never transfers Flying from absorbed materials.
- StateView and reconnect snapshots preserve `HasFlying` for Units, Buildings, and Master Units.

### SpellPower

- Units and Buildings use `spellPower: n`; Master Units may receive SpellPower through runtime battle setup.
- All Magic damage receives the source owner's current allied SpellPower, including normal attacks, counterattacks, Unit/Building/Master effects, and immediate/persistent/delayed Spell effects. Physical and Fixed damage never receive it.
- Sum every living allied occupant's active SpellPower plus the owner's unexpired MagicAmplificationCircle bonuses (+10 per cast until owner turn-end effects finish). Drained, Erasure, and Sealbound suppress it; Hiding and Flying do not.
- Add SpellPower to the original damage after applicable upgrades/buffs and before defense, Drained multiplication, Shielder, Endure, removal, and victory resolution. Add it once; redirection and overflow do not add it again.
- Area Magic damage receives the full bonus per target, and multi-hit Magic damage receives it per hit. Preserve simultaneous area damage and final melee hit/counterattack timing as defined in docs/battle_rules.md.
- Persistent/delayed Magic damage recalculates SpellPower at every trigger. Sources gained, lost, suppressed, or reactivated after casting affect later damage. `CapturedSpellPower` is a legacy wire/snapshot field only and must not affect damage.
- Tooltip: `마법 데미지를 입힐 때, 주문력만큼 증폭된 마법 데미지를 입힙니다.`
- Robot Fusion does not transfer SpellPower, and card upgrades do not increase it unless a card-specific rule says otherwise.

### Invincible

- Unit and Building cards use `invincibleDuration`; Master Units may receive Invincible through runtime battle setup.
- Supported durations are `Always`, `SummonTurn`, `OwnerTurnOnly`, `OpponentTurnOnly`, `UntilTurnEnd`, and `OwnerTurns`. `OwnerTurns` requires `invincibleOwnerTurns > 0`.
- Invincible keeps the occupant targetable but reduces Physical, Magic, and Fixed HP damage to `0`. Non-damage removal, sacrifice, fusion-material removal, and set-HP effects are not prevented.
- Drained temporarily suppresses Invincible, Erasure suppresses it for the occupant's remaining battlefield lifetime, and duration counters continue to advance while suppressed or Sealbound.
- An Invincible Shielder absorbs the eligible hit with no overflow. LifeSteal heals `0`, damage-based Berserker does not trigger, and Endure is not consumed.
- Multi-hit attacks resolve each hit for presentation but each hit deals `0`; clients show `무적` feedback instead of a damage number.
- Robot Fusion does not transfer Invincible. StateView and reconnect snapshots preserve every effect's duration, application context, and remaining owner-turn count.

## Card Effect Whitelist v1

Only the following effect families are allowed in the current slice.
If a card needs anything outside this list, stop and ask before implementing it.

### Allowed

- unit summon
- building summon
- normal spell cast
- persistent spell cast
- listed battle-resource costs on all card types
- melee or ranged attack type
- movable or immobile
- turn-start resource gain `+n`
- power upkeep through `sciencePowerUpkeep > 0`
- Rush (`hasRush: true`) summon-turn attack permission
- Flying (`hasFlying: true`) normal-attack targeting and front-row bypass rules
- SpellPower (`spellPower: n`) for all Magic damage, using the source owner's current total at damage resolution
- Invincible (`invincibleDuration`) damage prevention with explicit duration rules
- Replicate (`hasReplicate: true`) temporary same-turn hand copies with runtime identity and end-turn cleanup
- additional attacks
- attack-capable buildings
- physical, magic, fixed, or none normal-attack damage type
- physical defense and magic defense
- LifeSteal based on actual HP removed after defense
- Shielder redirection with protected-target-then-Shielder mitigation for normal attacks/Piercing, and Shielder-then-overflow-target mitigation for single-target spells
- non-persistent spell single-target damage
- explicitly defined area damage effects such as Red Dragon
- Nuclear Power Plant destruction trigger and chained all-field Physical damage
- Robot Factory card generation from equally weighted draft-enabled Robot unit definitions
- persistent spell turn-start resource gain `+n` with explicit card-text end condition

### Not Allowed

- melee front-row blocking bypass outside the explicitly locked Flying rule
- reaction spells or interrupts
- healing
- max HP increase or decrease
- attack increase or decrease
- extra draw
- card generation, copy, discovery, or theft outside an explicitly locked effect such as Robot Factory or Replicate
- transform
- resurrection
- death, attack, hit, summon, or leave triggers outside the explicitly locked Nuclear Power Plant destruction rule
- random effects outside an explicitly locked server-authoritative candidate pool and weighting rule
- multi-tile cards
- persistent effects without explicit end condition
- damage-over-time
- new status ailments such as freeze, silence, poison, or stun

## Golden Tests v1

All current-slice implementations must preserve these locked scenarios:

1. battle start setup
2. one-time partial mulligan
3. turn-start draw and resource gain
4. over-hand draw removal
5. empty-deck failed draw damage
6. movement rules
7. summon-turn attack restriction
8. melee front-row blocking
9. ranged ignores blockers
10. Master targeting matches normal melee rules
11. melee-versus-melee simultaneous damage
12. no ranged counterattack
13. immediate removal after resolution
14. attack-capable buildings are always ranged
15. normal spells resolve immediately and discard immediately
16. persistent spell card and persistent effect are separated
17. power-upkeep payment order
18. drained-unit occupancy, targeting, non-blocking, and triple-damage behavior
19. physical and magic damage use only their matching defense
20. fixed damage ignores both defenses
21. drained recipients ignore both defenses and take triple damage, including fixed damage
22. multi-hit normal attacks and eligible counterattacks use independent hit counts and apply defense separately per hit
23. Shielder normal-attack/Piercing overflow does not repeat target mitigation; single-target spells retain their separate transfer order
24. LifeSteal uses actual HP removed after defense
25. Turn-start damage/destruction resolves before occupant production and upkeep; only survivors produce/pay. Base Gold and readiness resolve before destruction/damage. Persistent grants follow occupant production. Robot Factory resolves after damage/destruction and upkeep, before the base draw
26. Robot Factory hides the generated card identity from the opponent
27. Flying normal-attack targeting, front-row bypass, Shielder interaction, and suppression rules
28. SpellPower on all Magic sources, damage-time recalculation, suppression, persistent triggers, and snapshot projection ignoring legacy captured values
29. Invincible damage prevention, duration advancement, suppression, Shielder, and snapshot projection
30. Critical doubles final mitigation once; Hiding normal attacks keep critical for all hits/Piercing, but counters do not; actual HP loss from any damage source reveals Hiding; fully prevented damage preserves it.

If a code change breaks any of the above, it is not valid for the current slice.

## AI Behavior

The current planner and its evaluation policy are documented in `docs/pve_ai.md`.

- AI uses only its own hand and public state; opponent hand identities and deck order remain hidden.
- Generate legal candidates and simulate them in independent copies using the shared battle rules. Never mutate the real battle or consume its RNG during planning.
- Attacks, spells, summons, protection moves, persistent-hazard escape moves, fusion and ending the turn compete by their resulting value. The old fixed action/target priority ladder is not the current policy.
- Search is bounded (default depth 3, beam width 5, 1,200 simulations and 80 ms per decision) and performs only the chosen first command, then recalculates.
- Compare ending now against action outcomes through the next opponent turn start; active opponent Red Dragon effects also inform the existing survival forecast. Destruction chains use shared resolution.
- Protection moves may move or swap under the actual movement rules. Empty-tile escapes from Biochemical Bomb/Firewall can be considered without a protection bonus when shared turn resolution confirms an actual HP/survival improvement.
- Moving does not require creating an immediate attack. Preserve movement costs, lost-cover penalties, visited-state protection, and simulation/time budgets; do not add purposeless shuffling.
- Candidate coordinate order stays `(2,1), (2,0), (1,1), (1,0), (3,1), (3,0), (0,1), (0,0), (4,1), (4,0)`. Tie ordering is stable and must not depend on generated runtime GUIDs.

## Deferred Rules

The following are intentionally not fixed yet and must not be invented:

- multi-tile footprint rules
- multi-tile targeting or resolution rules
- full civilization roster beyond the confirmed science power-upkeep rule
- ranked matchmaking rules
- MMR, season, and ladder rules
- OAuth provider integration details for Kakao and Naver; existing Google integration is documented in docs/google_auth_setup.md
- additional pack products or guarantees beyond the confirmed 33 Resource Gold, 10 independent reward-eligible cards and 40/30/18/9/3% rarity probabilities (shop_card_packs.md)
- individual-card shop inventory, pricing or refresh rules beyond the confirmed ticket and card-pack products
- crafting rules
- paid purchase rules
- resuming unfinished battles after server restart (user policy: cancel without win/loss; see docs/battle_rules.md)

## Implementation Guardrails

- Account, draft, reward, upgrade, and PvP persistence must flow through the server/API layer.
- Draft offers, pick validation, copy limits, and final deck creation are server-authoritative; Unity sends selection intent only.
- Unity may cache display data and tokens, but must not be authoritative for account progression.
- PvP clients must send intended commands only; the server decides command validity and battle results.
- Presentation code must not directly mutate online battle truth.
- Guest, Game ID, and social login must attach to `auth_identities`.
- Reconnect behavior must be account-based, not local object based.
- Do not implement card effects outside the whitelist.
- Do not invent hidden exceptions for unclear card interactions.
- Prefer simple, testable implementations over speculative systems.
- If a card or feature requires a rule that is not already locked, stop and ask.


## Legacy death effects (2026-10-29)

Registered summons trigger once on actual death/destruction through OccupantDestructionService, not board moves/returns/fusion removal. Zombie/SkeletonArcher/Skeleton draw1 for the current owner; NuclearPowerPlant keeps global Physical30 plus existing turn-start Power3. Suppression and duplicate removal remain enforced. Draw events use source CardId/owner and existing hand/deck/fatigue rules; fatigue winner resolution is deferred only within the death-effect batch so simultaneous lethal draws resolve fairly. Existing CardId/erasure state reconstruct HasLegacy in clones/projection/persistence. No added protocol fields, card IDs, upgrade growth or DB migration.

### Firewall cast contract (2026-10-29)

Canonical Firewall costs4Mana. The shared spell path applies Magic damage immediately to the five selected tiles and retains2 later global turn-start triggers (3hits total). Both paths use FirewallEffectService, current SpellPower and the existing damage/destruction rules. Only later hits consume triggers and record AreaSpellEffect events; immediate cast damage belongs to the existing SpellCast presentation group. Base damage15 and +1per upgrade level are unchanged.
