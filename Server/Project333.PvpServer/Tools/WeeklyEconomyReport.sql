-- 33OR3 Pre-Launch Weekly Economy Report (READ-ONLY)
-- Reference: docs/economy_design.md §14 ("출시 전: 주간 경제 보고서")
--
-- Safety:
--   - Runs strictly inside a REPEATABLE READ READ ONLY transaction and ends with ROLLBACK.
--   - Outputs aggregate counts, sums, ratios, medians, and percentiles ONLY.
--   - Never prints PII (account_id, display_name, email, provider_user_id, match_id, etc.).
--
-- Usage (Lightsail Ubuntu production DB):
--   sudo -u postgres psql -d project333_live -v ON_ERROR_STOP=1 -v days=7 -f WeeklyEconomyReport.sql
--
-- Usage (Windows PowerShell wrapper on isolated/dev DB):
--   .\Server\Project333.PvpServer\Tools\GetWeeklyEconomyReport.ps1 -DatabaseConnection "..." -Days 7
--
-- Optional psql variables:
--   -v days=7                         Report window length in days (default: 7).
--   -v end_utc='2026-12-20T00:00:00Z' Optional UTC end timestamp (default: transaction now()).

\set QUIET on
\set ON_ERROR_STOP on
\pset pager off
\pset border 2
\pset format aligned
\pset null '-'
\timing off

\if :{?days}
\else
  \set days 7
\endif

\if :{?end_utc}
\else
  \set end_utc ''
\endif

BEGIN TRANSACTION ISOLATION LEVEL REPEATABLE READ READ ONLY;

\echo ''
\echo '========================================================================'
\echo '33OR3 주간 경제 보고서 (READ-ONLY / 비식별 집계)'
\echo '========================================================================'

\echo ''
\echo '[1] 보고서 기간 및 계정 요약'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT
        end_ts - make_interval(days => window_days) AS start_ts,
        end_ts,
        window_days
    FROM params
),
active_accounts AS (
    SELECT DISTINCT account_id FROM (
        SELECT brr.account_id
        FROM battle_run_results brr
        JOIN battle_result_receipts r ON r.result_id = brr.result_id
        CROSS JOIN win w
        WHERE r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
        UNION ALL
        SELECT aca.account_id
        FROM ai_challenge_attempts aca
        CROSS JOIN win w
        WHERE coalesce(aca.completed_at, aca.created_at) >= w.start_ts
          AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
        UNION ALL
        SELECT dr.account_id
        FROM draft_runs dr
        CROSS JOIN win w
        WHERE dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
        UNION ALL
        SELECT t.account_id
        FROM account_transactions t
        CROSS JOIN win w
        WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
          AND coalesce(t.source_table, '') <> 'account_deletion'
        UNION ALL
        SELECT dr.account_id
        FROM draft_runs dr
        CROSS JOIN win w
        WHERE dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
        UNION ALL
        SELECT ad.account_id
        FROM rewarded_ad_attempts ad
        CROSS JOIN win w
        WHERE ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
        UNION ALL
        SELECT a.id AS account_id
        FROM accounts a
        CROSS JOIN win w
        WHERE a.account_status = 'active'
          AND a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts
        UNION ALL
        SELECT ad.account_id
        FROM rewarded_ad_attempts ad
        CROSS JOIN win w
        WHERE ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
        UNION ALL
        SELECT a.id AS account_id
        FROM accounts a
        CROSS JOIN win w
        WHERE a.account_status = 'active'
          AND a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts
    ) s
),
battle_accounts AS (
    SELECT DISTINCT account_id FROM (
        SELECT brr.account_id
        FROM battle_run_results brr
        JOIN battle_result_receipts r ON r.result_id = brr.result_id
        CROSS JOIN win w
        WHERE r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
        UNION ALL
        SELECT aca.account_id
        FROM ai_challenge_attempts aca
        CROSS JOIN win w
        WHERE aca.status = 'completed'
          AND aca.completed_at >= w.start_ts AND aca.completed_at < w.end_ts
    ) s
)
SELECT
    to_char(w.start_ts AT TIME ZONE 'Asia/Seoul', 'YYYY-MM-DD HH24:MI') AS start_kst,
    to_char(w.end_ts   AT TIME ZONE 'Asia/Seoul', 'YYYY-MM-DD HH24:MI') AS end_kst,
    w.window_days AS days,
    (SELECT count(*) FROM accounts WHERE account_status = 'active') AS total_active_accounts,
    (SELECT count(*) FROM active_accounts aa JOIN accounts a ON a.id = aa.account_id WHERE a.account_status = 'active') AS weekly_active_accounts,
    (SELECT count(*) FROM battle_accounts ba JOIN accounts a ON a.id = ba.account_id WHERE a.account_status = 'active') AS weekly_battle_accounts,
    (SELECT count(*) FROM accounts a WHERE a.created_at >= w.start_ts AND a.created_at < w.end_ts) AS new_accounts,
    (SELECT count(*) FROM accounts a WHERE a.deleted_at >= w.start_ts AND a.deleted_at < w.end_ts) AS deleted_accounts
FROM win w;

\echo ''
\echo '[2] 계정별 일반 전투 판수 분포 및 유저 묶음 (§2 가정 비교: 가벼운 9판 / 꾸준한 35판)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
weekly_active AS (
    SELECT DISTINCT a.id AS account_id
    FROM accounts a
    CROSS JOIN win w
    WHERE a.account_status = 'active'
      AND (
          (a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts)
          OR EXISTS (
              SELECT 1 FROM account_transactions t
              WHERE t.account_id = a.id AND t.created_at >= w.start_ts AND t.created_at < w.end_ts
                AND coalesce(t.source_table, '') <> 'account_deletion'
          )
          OR EXISTS (
              SELECT 1 FROM battle_run_results brr
              JOIN battle_result_receipts r ON r.result_id = brr.result_id
              WHERE brr.account_id = a.id AND r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM draft_runs dr
              WHERE dr.account_id = a.id AND dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM rewarded_ad_attempts ad
              WHERE ad.account_id = a.id AND ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM ai_challenge_attempts aca
              WHERE aca.account_id = a.id AND coalesce(aca.completed_at, aca.created_at) >= w.start_ts
                AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
          )
      )
),
per_account_games AS (
    SELECT
        wa.account_id,
        count(brr.result_id)::int AS normal_games
    FROM weekly_active wa
    LEFT JOIN (
        SELECT brr.account_id, brr.result_id
        FROM battle_run_results brr
        JOIN battle_result_receipts r ON r.result_id = brr.result_id
        CROSS JOIN win w
        WHERE r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
    ) brr ON brr.account_id = wa.account_id
    GROUP BY wa.account_id
)
SELECT
    count(*) AS weekly_active_accounts,
    coalesce(sum(normal_games), 0) AS total_normal_game_seats,
    round(coalesce(avg(normal_games), 0)::numeric, 2) AS avg_games_per_active,
    round(coalesce(percentile_cont(0.50) WITHIN GROUP (ORDER BY normal_games), 0)::numeric, 2) AS p50_games,
    round(coalesce(percentile_cont(0.90) WITHIN GROUP (ORDER BY normal_games), 0)::numeric, 2) AS p90_games,
    coalesce(max(normal_games), 0) AS max_games
FROM per_account_games;

WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
weekly_active AS (
    SELECT DISTINCT a.id AS account_id
    FROM accounts a
    CROSS JOIN win w
    WHERE a.account_status = 'active'
      AND (
          (a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts)
          OR EXISTS (
              SELECT 1 FROM account_transactions t
              WHERE t.account_id = a.id AND t.created_at >= w.start_ts AND t.created_at < w.end_ts
                AND coalesce(t.source_table, '') <> 'account_deletion'
          )
          OR EXISTS (
              SELECT 1 FROM battle_run_results brr
              JOIN battle_result_receipts r ON r.result_id = brr.result_id
              WHERE brr.account_id = a.id AND r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM draft_runs dr
              WHERE dr.account_id = a.id AND dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM rewarded_ad_attempts ad
              WHERE ad.account_id = a.id AND ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM ai_challenge_attempts aca
              WHERE aca.account_id = a.id AND coalesce(aca.completed_at, aca.created_at) >= w.start_ts
                AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
          )
      )
),
per_account_games AS (
    SELECT
        wa.account_id,
        count(brr.result_id)::int AS normal_games
    FROM weekly_active wa
    LEFT JOIN (
        SELECT brr.account_id, brr.result_id
        FROM battle_run_results brr
        JOIN battle_result_receipts r ON r.result_id = brr.result_id
        CROSS JOIN win w
        WHERE r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
    ) brr ON brr.account_id = wa.account_id
    GROUP BY wa.account_id
),
bucketed AS (
    SELECT
        CASE
            WHEN normal_games = 0 THEN '0_meta_only (0판)'
            WHEN normal_games BETWEEN 1 AND 4 THEN '1_very_light (1~4판)'
            WHEN normal_games BETWEEN 5 AND 14 THEN '2_light_ref9 (5~14판)'
            WHEN normal_games BETWEEN 15 AND 29 THEN '3_medium (15~29판)'
            ELSE '4_steady_ref35 (30판+)'
        END AS player_tier,
        normal_games
    FROM per_account_games
),
totals AS (
    SELECT count(*) AS total_accounts FROM per_account_games
)
SELECT
    b.player_tier,
    count(*) AS accounts,
    round(100.0 * count(*) / nullif(t.total_accounts, 0), 1) AS share_pct,
    round(avg(b.normal_games)::numeric, 2) AS avg_normal_games
FROM bucketed b
CROSS JOIN totals t
GROUP BY b.player_tier, t.total_accounts
ORDER BY b.player_tier;

\echo ''
\echo '[3a] 완료 런 승수 구간 분포 (보너스 던전 승 포함)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
completed_runs AS (
    SELECT dr.wins, dr.ended_reason
    FROM draft_runs dr
    CROSS JOIN win w
    WHERE dr.status = 'completed'
      AND dr.completed_at >= w.start_ts AND dr.completed_at < w.end_ts
),
buckets AS (
    SELECT
        CASE
            WHEN wins = 0 THEN '00_wins_0'
            WHEN wins = 1 THEN '01_wins_1'
            WHEN wins = 2 THEN '02_wins_2'
            WHEN wins BETWEEN 3 AND 4 THEN '03_wins_3_4 (커먼팩)'
            WHEN wins BETWEEN 5 AND 6 THEN '04_wins_5_6 (언커먼팩)'
            WHEN wins BETWEEN 7 AND 9 THEN '05_wins_7_9 (레어팩)'
            WHEN wins BETWEEN 10 AND 12 THEN '06_wins_10_12 (유니크팩)'
            WHEN wins BETWEEN 13 AND 19 THEN '07_wins_13_19 (전설팩1)'
            WHEN wins BETWEEN 20 AND 29 THEN '08_wins_20_29 (전설팩2)'
            WHEN wins BETWEEN 30 AND 32 THEN '09_wins_30_32 (전설팩3)'
            ELSE '10_wins_33 (전설팩5)'
        END AS win_bucket,
        wins
    FROM completed_runs
),
totals AS (
    SELECT count(*) AS total_runs FROM completed_runs
)
SELECT
    b.win_bucket,
    count(*) AS runs,
    round(100.0 * count(*) / nullif(t.total_runs, 0), 1) AS share_pct
FROM buckets b
CROSS JOIN totals t
GROUP BY b.win_bucket, t.total_runs
ORDER BY b.win_bucket;

\echo ''
\echo '[3b] 희귀도 카드팩 기준 승수 누적 도달률 & 0~1승 런 요약'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
completed_runs AS (
    SELECT dr.wins
    FROM draft_runs dr
    CROSS JOIN win w
    WHERE dr.status = 'completed'
      AND dr.completed_at >= w.start_ts AND dr.completed_at < w.end_ts
),
thresholds(sort_ord, milestone, min_wins, max_wins) AS (
    VALUES
        (1, '0승 런 (카드팩 없음)', 0, 0),
        (2, '0~1승 런 (초반 탈락)', 0, 1),
        (3, '1승+ (일반 카드팩 1+)', 1, 33),
        (4, '3승+ (커먼 카드팩)', 3, 33),
        (5, '5승+ (언커먼 카드팩)', 5, 33),
        (6, '7승+ (레어 카드팩)', 7, 33),
        (7, '10승+ (유니크 카드팩)', 10, 33),
        (8, '13승+ (전설 카드팩 1)', 13, 33),
        (9, '20승+ (전설 카드팩 2)', 20, 33),
        (10, '30승+ (전설 카드팩 3)', 30, 33),
        (11, '33승 (전설 카드팩 5)', 33, 33)
)
SELECT
    th.milestone,
    count(cr.wins) FILTER (WHERE cr.wins BETWEEN th.min_wins AND th.max_wins) AS runs,
    count(cr.wins) AS total_completed_runs,
    round(100.0 * count(cr.wins) FILTER (WHERE cr.wins BETWEEN th.min_wins AND th.max_wins)
          / nullif(count(cr.wins), 0), 1) AS rate_pct
FROM thresholds th
LEFT JOIN completed_runs cr ON true
GROUP BY th.sort_ord, th.milestone
ORDER BY th.sort_ord;

\echo ''
\echo '[3c] 0~1승 런 종료 후 72시간 내 이탈률 (종료 후 72시간 경과 코호트만 집계)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
eligible_runs AS (
    SELECT
        dr.account_id,
        dr.completed_at,
        CASE WHEN dr.wins <= 1 THEN '0~1승 런' ELSE '2승+ 런' END AS run_group,
        (
            EXISTS (
                SELECT 1 FROM draft_runs dr2
                WHERE dr2.account_id = dr.account_id
                  AND dr2.started_at > dr.completed_at
                  AND dr2.started_at <= dr.completed_at + interval '72 hours'
            )
            OR EXISTS (
                SELECT 1 FROM battle_run_results brr
                JOIN battle_result_receipts r ON r.result_id = brr.result_id
                WHERE brr.account_id = dr.account_id
                  AND r.recorded_at > dr.completed_at
                  AND r.recorded_at <= dr.completed_at + interval '72 hours'
            )
            OR EXISTS (
                SELECT 1 FROM ai_challenge_attempts aca
                WHERE aca.account_id = dr.account_id
                  AND aca.created_at > dr.completed_at
                  AND aca.created_at <= dr.completed_at + interval '72 hours'
            )
        ) AS returned_within_72h
    FROM draft_runs dr
    CROSS JOIN win w
    WHERE dr.status = 'completed'
      AND dr.completed_at >= w.start_ts
      AND dr.completed_at < w.end_ts - interval '72 hours'
)
SELECT
    run_group,
    count(*) AS cohort_runs,
    count(*) FILTER (WHERE returned_within_72h) AS returned_72h,
    count(*) FILTER (WHERE NOT returned_within_72h) AS churned_72h,
    round(100.0 * count(*) FILTER (WHERE NOT returned_within_72h) / nullif(count(*), 0), 1) AS churn_72h_pct
FROM eligible_runs
GROUP BY run_group
ORDER BY run_group;

\echo ''
\echo '[4] 보너스 던전 · 요일 던전 도전 수 및 승률'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
)
SELECT
    aca.challenge_kind,
    coalesce(aca.daily_reward_kind, 'bonus_gold10_runwin1') AS reward_kind,
    count(*) FILTER (WHERE aca.status = 'completed') AS completed,
    count(*) FILTER (WHERE aca.status = 'completed' AND aca.won = true) AS wins,
    count(*) FILTER (WHERE aca.status = 'completed' AND aca.won = false) AS losses,
    round(100.0 * count(*) FILTER (WHERE aca.status = 'completed' AND aca.won = true)
          / nullif(count(*) FILTER (WHERE aca.status = 'completed'), 0), 1) AS win_rate_pct,
    count(*) FILTER (WHERE aca.status = 'canceled') AS canceled,
    count(*) FILTER (WHERE aca.refunded_at IS NOT NULL) AS refunded
FROM ai_challenge_attempts aca
CROSS JOIN win w
WHERE coalesce(aca.completed_at, aca.created_at) >= w.start_ts
  AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
GROUP BY aca.challenge_kind, coalesce(aca.daily_reward_kind, 'bonus_gold10_runwin1')
ORDER BY aca.challenge_kind, reward_kind;

\echo ''
\echo '[5] 일반 전투 상대 종류별 승률 (사람 vs 서버 AI · 무승부 포함; 사람 대전은 좌석 합계라 구조상 50%, 격차는 [6] 참조)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
normal_receipts AS (
    SELECT
        r.result_id,
        CASE
            WHEN coalesce((r.payload->>'UseServerAiOpponent')::boolean, m.opponent_kind = 'ai', false)
                THEN 'server_ai'
            ELSE 'human_pvp'
        END AS opponent_kind,
        coalesce((r.payload->>'IsDraw')::boolean, false) AS is_draw
    FROM battle_result_receipts r
    LEFT JOIN pvp_matches m ON m.match_id = r.match_id
    CROSS JOIN win w
    WHERE r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
      AND (r.payload->>'AiChallengeAttemptId') IS NULL
      AND NOT EXISTS (SELECT 1 FROM ai_challenge_attempts aca WHERE aca.match_id = r.match_id)
),
seat_outcomes AS (
    SELECT
        nr.opponent_kind,
        count(DISTINCT nr.result_id) AS matches,
        count(DISTINCT nr.result_id) FILTER (WHERE nr.is_draw) AS draw_matches,
        count(brr.result_id) AS decided_player_seats,
        count(brr.result_id) FILTER (WHERE brr.won = true) AS player_wins,
        count(brr.result_id) FILTER (WHERE brr.won = false) AS player_losses
    FROM normal_receipts nr
    LEFT JOIN battle_run_results brr ON brr.result_id = nr.result_id
    GROUP BY nr.opponent_kind
),
totals AS (
    SELECT sum(matches) AS total_matches FROM seat_outcomes
)
SELECT
    so.opponent_kind,
    so.matches,
    round(100.0 * so.matches / nullif(t.total_matches, 0), 1) AS match_share_pct,
    so.draw_matches,
    so.player_wins,
    so.player_losses,
    round(100.0 * so.player_wins / nullif(so.decided_player_seats, 0), 1) AS player_win_rate_pct
FROM seat_outcomes so
CROSS JOIN totals t
ORDER BY so.opponent_kind;

\echo ''
\echo '[6] 사람 대전 덱 평균 레벨 차이 구간별 승률 (주의: 전투 시점이 아닌 현재 강화 레벨 근사치)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
human_seats AS (
    SELECT
        brr.result_id,
        brr.seat,
        brr.won,
        coalesce(avg(coalesce(ucc.upgrade_level, 0)), 0)::numeric AS avg_deck_level
    FROM battle_run_results brr
    JOIN battle_result_receipts r ON r.result_id = brr.result_id
    LEFT JOIN pvp_matches m ON m.match_id = r.match_id
    LEFT JOIN deck_cards dc ON dc.deck_id = brr.deck_id
    LEFT JOIN user_card_collection ucc
        ON ucc.account_id = brr.account_id AND ucc.card_id = dc.card_id
    CROSS JOIN win w
    WHERE r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
      AND NOT coalesce((r.payload->>'UseServerAiOpponent')::boolean, m.opponent_kind = 'ai', false)
      AND (r.payload->>'AiChallengeAttemptId') IS NULL
    GROUP BY brr.result_id, brr.seat, brr.won
),
paired AS (
    SELECT
        abs(a.avg_deck_level - b.avg_deck_level) AS level_diff,
        CASE
            WHEN a.avg_deck_level > b.avg_deck_level THEN a.won
            WHEN b.avg_deck_level > a.avg_deck_level THEN b.won
            ELSE NULL
        END AS higher_level_won
    FROM human_seats a
    JOIN human_seats b ON a.result_id = b.result_id AND a.seat = 'PlayerA' AND b.seat = 'PlayerB'
),
bucketed AS (
    SELECT
        CASE
            WHEN level_diff = 0 THEN '0_equal (0.00)'
            WHEN level_diff <= 0.25 THEN '1_tiny (0.01~0.25)'
            WHEN level_diff <= 0.50 THEN '2_small (0.26~0.50)'
            WHEN level_diff <= 1.00 THEN '3_medium (0.51~1.00)'
            ELSE '4_large (>1.00)'
        END AS diff_bucket,
        level_diff,
        higher_level_won
    FROM paired
)
SELECT
    diff_bucket,
    count(*) AS human_matches,
    count(*) FILTER (WHERE higher_level_won = true) AS higher_level_wins,
    round(100.0 * count(*) FILTER (WHERE higher_level_won = true)
          / nullif(count(*) FILTER (WHERE higher_level_won IS NOT NULL), 0), 1) AS higher_level_win_pct,
    round(avg(level_diff)::numeric, 3) AS avg_level_diff
FROM bucketed
GROUP BY diff_bucket
ORDER BY diff_bucket;

\echo ''
\echo '[7a] 재화 흐름 — 출처별 획득 (골드 · 별의 조각 · 티켓)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
labeled AS (
    SELECT
        CASE
            WHEN t.transaction_type = 'reward' AND t.source_table = 'reward_grants'
                THEN '01_run_reward (런 종료 보상)'
            WHEN t.transaction_type = 'reward' AND t.source_table = 'ai_challenge_attempts' AND aca.challenge_kind = 'bonus'
                THEN '02_bonus_dungeon (보너스 던전)'
            WHEN t.transaction_type = 'reward' AND t.source_table IN ('ai_challenge_attempts', 'daily_dungeon_rewards') AND aca.challenge_kind = 'daily'
                THEN '03_daily_dungeon (요일 던전)'
            WHEN t.transaction_type = 'ad_reward'
                THEN '04_rewarded_ad (보상형 광고)'
            WHEN t.transaction_type = 'admin_adjustment' AND t.source_table = 'gift_inbox' AND coalesce(gc.auto_new_account, false)
                THEN '05_welcome_gift (신규 마스터 기프트)'
            WHEN t.transaction_type = 'admin_adjustment' AND t.source_table = 'gift_inbox'
                THEN '06_admin_gift (운영 선물함)'
            WHEN t.transaction_type = 'surplus_conversion' AND t.source_table = 'reward_grants'
                THEN '07_surplus_conv_run (사본 변환: 런)'
            WHEN t.transaction_type = 'surplus_conversion' AND t.source_table = 'daily_dungeon_rewards'
                THEN '08_surplus_conv_daily (사본 변환: 요일)'
            WHEN t.transaction_type = 'surplus_conversion' AND t.source_table = 'account_operation_receipts'
                THEN '09_surplus_conv_shop (사본 변환: 상점)'
            WHEN t.transaction_type = 'surplus_conversion' AND t.source_table = 'pack_openings'
                THEN '09b_surplus_conv_pack_open (사본 변환: 카드팩 개봉)'
            WHEN t.transaction_type = 'surplus_conversion'
                THEN '10_surplus_conv_other (사본 변환: 기타)'
            WHEN t.transaction_type = 'purchase' AND t.source_table = 'ticket_purchase'
                THEN '11_shop_ticket_buy (상점 티켓 구매)'
            WHEN t.transaction_type = 'purchase' AND t.source_table = 'stardust_purchase'
                THEN '12_shop_stardust_buy (상점 별의 조각 구매)'
            ELSE '99_other (' || t.transaction_type || '/' || coalesce(t.source_table, '-') || ')'
        END AS source_label,
        greatest(t.resource_gold_delta, 0) AS gold_in,
        greatest(t.stardust_delta, 0) AS stardust_in,
        greatest(t.ticket_delta, 0) AS ticket_in
    FROM account_transactions t
    LEFT JOIN ai_challenge_attempts aca
        ON t.source_table IN ('ai_challenge_attempts', 'daily_dungeon_rewards')
       AND aca.id = t.source_id
    LEFT JOIN gift_campaigns gc
        ON t.source_table = 'gift_inbox' AND gc.id = t.source_id
    CROSS JOIN win w
    WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
      AND (t.resource_gold_delta > 0 OR t.stardust_delta > 0 OR t.ticket_delta > 0)
)
SELECT
    source_label,
    count(*) AS ledger_rows,
    sum(gold_in) AS gold_gained,
    sum(stardust_in) AS stardust_gained,
    sum(ticket_in) AS tickets_gained
FROM labeled
GROUP BY source_label
ORDER BY source_label;

\echo ''
\echo '[7b] 재화 흐름 — 사용처별 소비 (절댓값 표시, 계정 삭제 소각 분리)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
labeled AS (
    SELECT
        CASE
            WHEN t.transaction_type = 'upgrade'
                THEN '01_card_upgrade (카드 강화)'
            WHEN t.transaction_type = 'purchase' AND t.source_table = 'account_operation_receipts' AND r.operation_type = 'card_copy_purchase'
                THEN '02_card_copy_buy (카드 직접 구매)'
            WHEN t.transaction_type = 'purchase' AND t.source_table = 'account_operation_receipts' AND r.operation_type = 'card_pack_purchase'
                THEN '03_card_pack_buy (상점 카드팩)'
            WHEN t.transaction_type = 'purchase' AND t.source_table = 'stardust_purchase'
                THEN '04_stardust_buy (상점 별의 조각)'
            WHEN t.transaction_type = 'purchase' AND t.source_table = 'ticket_purchase'
                THEN '05_ticket_buy (상점 티켓)'
            WHEN t.transaction_type = 'ticket_spend'
                THEN '06_run_start (런 시작)'
            WHEN t.transaction_type = 'admin_adjustment' AND t.source_table = 'account_deletion'
                THEN '90_account_deletion (계정 삭제 소각)'
            ELSE '99_other (' || t.transaction_type || '/' || coalesce(t.source_table, '-') || ')'
        END AS sink_label,
        abs(least(t.resource_gold_delta, 0)) AS gold_out,
        abs(least(t.stardust_delta, 0)) AS stardust_out,
        abs(least(t.ticket_delta, 0)) AS ticket_out
    FROM account_transactions t
    LEFT JOIN account_operation_receipts r
        ON t.source_table = 'account_operation_receipts'
       AND r.account_id = t.account_id
       AND r.request_id = t.source_id
    CROSS JOIN win w
    WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
      AND (t.resource_gold_delta < 0 OR t.stardust_delta < 0 OR t.ticket_delta < 0)
)
SELECT
    sink_label,
    count(*) AS ledger_rows,
    sum(gold_out) AS gold_spent,
    sum(stardust_out) AS stardust_spent,
    sum(ticket_out) AS tickets_spent
FROM labeled
GROUP BY sink_label
ORDER BY sink_label;

\echo ''
\echo '[7c] 재화 순증감 요약 (계정 삭제 소각 제외)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
)
SELECT
    coalesce(sum(greatest(resource_gold_delta, 0)), 0) AS gold_in,
    coalesce(sum(abs(least(resource_gold_delta, 0))), 0) AS gold_out,
    coalesce(sum(resource_gold_delta), 0) AS gold_net,
    coalesce(sum(greatest(stardust_delta, 0)), 0) AS stardust_in,
    coalesce(sum(abs(least(stardust_delta, 0))), 0) AS stardust_out,
    coalesce(sum(stardust_delta), 0) AS stardust_net,
    coalesce(sum(greatest(ticket_delta, 0)), 0) AS tickets_in,
    coalesce(sum(abs(least(ticket_delta, 0))), 0) AS tickets_out,
    coalesce(sum(ticket_delta), 0) AS tickets_net
FROM account_transactions t
CROSS JOIN win w
WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
  AND coalesce(t.source_table, '') <> 'account_deletion';

\echo ''
\echo '[8a] 카드팩 종류별 지급/개봉 수'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
pack_rows AS (
    -- Run reward packs credited into user_pack_inventory (AG-20261213-02) + legacy Phase 3 immediate-opened run packs
    SELECT
        'run_reward:' || coalesce(t.pack_id, 'unknown') AS pack_source_kind,
        coalesce(sum(t.pack_count_delta), 0)::bigint AS pack_count
    FROM account_transactions t
    CROSS JOIN win w
    WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
      AND t.transaction_type IN ('reward', 'pack_open')
      AND t.source_table = 'reward_grants'
      AND t.pack_id IS NOT NULL
      AND t.pack_count_delta > 0
    GROUP BY t.pack_id

    UNION ALL

    -- Admin gift card-pack attachments claimed into user_pack_inventory (0038_gift_card_packs)
    SELECT
        'gift_inbox:' || coalesce(t.pack_id, 'unknown') AS pack_source_kind,
        coalesce(sum(t.pack_count_delta), 0)::bigint AS pack_count
    FROM account_transactions t
    CROSS JOIN win w
    WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
      AND t.transaction_type = 'admin_adjustment'
      AND t.source_table = 'gift_inbox_packs'
      AND t.pack_id IS NOT NULL
      AND t.pack_count_delta > 0
    GROUP BY t.pack_id

    UNION ALL

    -- Packs actually opened from user_pack_inventory in the Card Pack Opening scene (AG-20261213-02)
    SELECT
        'opened_from_inventory:' || coalesce(t.pack_id, 'unknown') AS pack_source_kind,
        coalesce(sum(abs(t.pack_count_delta)), 0)::bigint AS pack_count
    FROM account_transactions t
    CROSS JOIN win w
    WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
      AND t.transaction_type = 'pack_open'
      AND t.source_table = 'pack_openings'
      AND t.pack_count_delta < 0
    GROUP BY t.pack_id

    UNION ALL

    -- Pre-Phase 3 run rewards that granted cards without opened_packs / pack_open ledger rows
    SELECT
        'run_reward:legacy_pre_phase3_grants (런 건수)' AS pack_source_kind,
        count(*)::bigint AS pack_count
    FROM reward_grants rg
    CROSS JOIN win w
    WHERE rg.created_at >= w.start_ts AND rg.created_at < w.end_ts
      AND rg.source_type = 'draft_run'
      AND rg.opened_packs = '[]'::jsonb
      AND rg.card_rewards <> '{}'::jsonb

    UNION ALL

    -- Daily Dungeon card-pack wins
    SELECT
        'daily_dungeon:card_pack' AS pack_source_kind,
        count(*)::bigint AS pack_count
    FROM ai_challenge_attempts aca
    CROSS JOIN win w
    WHERE aca.challenge_kind = 'daily'
      AND aca.daily_reward_kind = 'card_pack'
      AND aca.status = 'completed'
      AND aca.won = true
      AND aca.completed_at >= w.start_ts AND aca.completed_at < w.end_ts

    UNION ALL

    -- Shop card packs (5-card current vs 10-card legacy)
    SELECT
        CASE
            WHEN r.request_fingerprint LIKE '%CardPack10%' THEN 'shop:general_10_legacy'
            ELSE 'shop:general_5'
        END AS pack_source_kind,
        count(*)::bigint AS pack_count
    FROM account_operation_receipts r
    CROSS JOIN win w
    WHERE r.operation_type = 'card_pack_purchase'
      AND r.created_at >= w.start_ts AND r.created_at < w.end_ts
    GROUP BY 1
)
SELECT pack_source_kind, pack_count
FROM pack_rows
WHERE pack_count > 0
ORDER BY pack_source_kind;

\echo ''
\echo '[8b] 출처별 카드 사본 지급 장수 및 남는 사본 골드 변환'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
card_sources AS (
    SELECT
        CASE
            WHEN t.transaction_type = 'reward' AND t.source_table = 'reward_grants'
                THEN '01_run_reward (런 보상)'
            WHEN t.transaction_type = 'reward' AND t.source_table = 'daily_dungeon_rewards'
                THEN '02_daily_dungeon (요일 던전)'
            WHEN t.transaction_type = 'purchase' AND t.source_table = 'account_operation_receipts' AND r.operation_type = 'card_pack_purchase'
                THEN '03_shop_card_pack (상점 카드팩)'
            WHEN t.transaction_type = 'pack_open' AND t.source_table = 'pack_openings'
                THEN '03b_pack_opening (카드팩 개봉)'
            WHEN t.transaction_type = 'purchase' AND t.source_table = 'account_operation_receipts' AND r.operation_type = 'card_copy_purchase'
                THEN '04_direct_card_copy (카드 직접 구매)'
            ELSE '99_other (' || t.transaction_type || '/' || coalesce(t.source_table, '-') || ')'
        END AS card_source,
        coalesce(t.card_count_delta, 0)::bigint AS copies_added
    FROM account_transactions t
    LEFT JOIN account_operation_receipts r
        ON t.source_table = 'account_operation_receipts'
       AND r.account_id = t.account_id
       AND r.request_id = t.source_id
    CROSS JOIN win w
    WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
      AND t.card_id IS NOT NULL
      AND coalesce(t.card_count_delta, 0) > 0
),
surplus_sources AS (
    SELECT
        CASE
            WHEN t.source_table = 'reward_grants' THEN '01_run_reward (런 보상)'
            WHEN t.source_table = 'daily_dungeon_rewards' THEN '02_daily_dungeon (요일 던전)'
            WHEN t.source_table = 'account_operation_receipts' THEN '03_shop_card_pack (상점 카드팩)'
            WHEN t.source_table = 'pack_openings' THEN '03b_pack_opening (카드팩 개봉)'
            ELSE '99_other (' || coalesce(t.source_table, '-') || ')'
        END AS card_source,
        count(*)::bigint AS converted_card_rows,
        coalesce(sum(t.resource_gold_delta), 0)::bigint AS converted_gold
    FROM account_transactions t
    CROSS JOIN win w
    WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
      AND t.transaction_type = 'surplus_conversion'
    GROUP BY 1
),
copies_agg AS (
    SELECT card_source, sum(copies_added) AS copies_added
    FROM card_sources
    GROUP BY card_source
)
SELECT
    coalesce(c.card_source, s.card_source) AS source,
    coalesce(c.copies_added, 0) AS copies_kept_in_collection,
    coalesce(s.converted_card_rows, 0) AS surplus_conversion_rows,
    coalesce(s.converted_gold, 0) AS surplus_converted_gold
FROM copies_agg c
FULL OUTER JOIN surplus_sources s ON c.card_source = s.card_source
ORDER BY source;

\echo ''
\echo '[9a] 레벨별 카드 강화 횟수 및 소비량'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
)
SELECT
    'Lv.' || coalesce(t.upgrade_level_after::text, '?') AS target_level,
    count(*) AS upgrades,
    coalesce(sum(abs(least(t.card_count_delta, 0))), 0) AS copies_spent,
    coalesce(sum(abs(least(t.resource_gold_delta, 0))), 0) AS gold_spent,
    coalesce(sum(abs(least(t.stardust_delta, 0))), 0) AS stardust_spent
FROM account_transactions t
CROSS JOIN win w
WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
  AND t.transaction_type = 'upgrade'
GROUP BY t.upgrade_level_after
ORDER BY t.upgrade_level_after;

\echo ''
\echo '[9b] 계정별 덱 평균 레벨 분포 (기간 내 생성·사용된 런 덱 기준, 현재 보유 강화 레벨 기준)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
recent_decks AS (
    SELECT DISTINCT d.id AS deck_id, d.account_id
    FROM decks d
    CROSS JOIN win w
    WHERE d.deck_type = 'draft_run'
      AND (
          (d.created_at >= w.start_ts AND d.created_at < w.end_ts)
          OR EXISTS (
              SELECT 1 FROM battle_run_results brr
              JOIN battle_result_receipts r ON r.result_id = brr.result_id
              WHERE brr.deck_id = d.id AND r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
          )
      )
),
deck_levels AS (
    SELECT
        rd.deck_id,
        coalesce(avg(coalesce(ucc.upgrade_level, 0)), 0)::numeric AS avg_deck_level
    FROM recent_decks rd
    JOIN deck_cards dc ON dc.deck_id = rd.deck_id
    LEFT JOIN user_card_collection ucc
        ON ucc.account_id = rd.account_id AND ucc.card_id = dc.card_id
    GROUP BY rd.deck_id
)
SELECT
    count(*) AS decks_measured,
    round(coalesce(min(avg_deck_level), 0), 3) AS min_avg_lv,
    round(coalesce(percentile_cont(0.50) WITHIN GROUP (ORDER BY avg_deck_level), 0)::numeric, 3) AS p50_avg_lv,
    round(coalesce(avg(avg_deck_level), 0), 3) AS mean_avg_lv,
    round(coalesce(percentile_cont(0.90) WITHIN GROUP (ORDER BY avg_deck_level), 0)::numeric, 3) AS p90_avg_lv,
    round(coalesce(max(avg_deck_level), 0), 3) AS max_avg_lv
FROM deck_levels;

WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
recent_decks AS (
    SELECT DISTINCT d.id AS deck_id, d.account_id
    FROM decks d
    CROSS JOIN win w
    WHERE d.deck_type = 'draft_run'
      AND (
          (d.created_at >= w.start_ts AND d.created_at < w.end_ts)
          OR EXISTS (
              SELECT 1 FROM battle_run_results brr
              JOIN battle_result_receipts r ON r.result_id = brr.result_id
              WHERE brr.deck_id = d.id AND r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
          )
      )
),
deck_levels AS (
    SELECT
        rd.deck_id,
        coalesce(avg(coalesce(ucc.upgrade_level, 0)), 0)::numeric AS avg_deck_level
    FROM recent_decks rd
    JOIN deck_cards dc ON dc.deck_id = rd.deck_id
    LEFT JOIN user_card_collection ucc
        ON ucc.account_id = rd.account_id AND ucc.card_id = dc.card_id
    GROUP BY rd.deck_id
),
bucketed AS (
    SELECT
        CASE
            WHEN avg_deck_level = 0 THEN '0_lv_0.00'
            WHEN avg_deck_level <= 0.50 THEN '1_lv_0.01_0.50'
            WHEN avg_deck_level <= 1.00 THEN '2_lv_0.51_1.00'
            WHEN avg_deck_level <= 2.00 THEN '3_lv_1.01_2.00'
            ELSE '4_lv_2.01_3.00'
        END AS level_bucket
    FROM deck_levels
)
SELECT
    level_bucket,
    count(*) AS decks,
    round(100.0 * count(*) / nullif((SELECT count(*) FROM deck_levels), 0), 1) AS share_pct
FROM bucketed
GROUP BY level_bucket
ORDER BY level_bucket;

\echo ''
\echo '[9c] 별의 조각 병목 — 사본은 충분하지만 별의 조각 부족으로 강화를 못 하는 카드 수 (현재 스냅샷)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
weekly_active AS (
    SELECT DISTINCT a.id AS account_id
    FROM accounts a
    CROSS JOIN win w
    WHERE a.account_status = 'active'
      AND (
          (a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts)
          OR EXISTS (
              SELECT 1 FROM account_transactions t
              WHERE t.account_id = a.id AND t.created_at >= w.start_ts AND t.created_at < w.end_ts
                AND coalesce(t.source_table, '') <> 'account_deletion'
          )
          OR EXISTS (
              SELECT 1 FROM battle_run_results brr
              JOIN battle_result_receipts r ON r.result_id = brr.result_id
              WHERE brr.account_id = a.id AND r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM draft_runs dr
              WHERE dr.account_id = a.id AND dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM rewarded_ad_attempts ad
              WHERE ad.account_id = a.id AND ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM ai_challenge_attempts aca
              WHERE aca.account_id = a.id AND coalesce(aca.completed_at, aca.created_at) >= w.start_ts
                AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
          )
      )
),
copy_ready AS (
    SELECT
        ucc.account_id,
        (wa.account_id IS NOT NULL) AS is_weekly_active,
        c.level_to,
        (uw.stardust < c.required_stardust) AS blocked_by_stardust,
        (uw.resource_gold >= c.required_resource_gold AND uw.stardust < c.required_stardust) AS blocked_stardust_only,
        (uw.resource_gold < c.required_resource_gold AND uw.stardust >= c.required_stardust) AS blocked_gold_only,
        (uw.resource_gold >= c.required_resource_gold AND uw.stardust >= c.required_stardust) AS ready_now
    FROM user_card_collection ucc
    JOIN accounts a ON a.id = ucc.account_id AND a.account_status = 'active'
    JOIN user_wallets uw ON uw.account_id = ucc.account_id
    JOIN card_upgrade_costs c ON c.level_from = ucc.upgrade_level
    LEFT JOIN weekly_active wa ON wa.account_id = ucc.account_id
    WHERE ucc.upgrade_level < 3
      AND ucc.copy_count >= c.required_copy_count
),
scoped AS (
    SELECT 'all_active' AS scope, level_to, blocked_by_stardust, blocked_stardust_only, blocked_gold_only, ready_now
    FROM copy_ready
    UNION ALL
    SELECT 'weekly_active' AS scope, level_to, blocked_by_stardust, blocked_stardust_only, blocked_gold_only, ready_now
    FROM copy_ready
    WHERE is_weekly_active
)
SELECT
    scope,
    'Lv.' || level_to::text AS target_level,
    count(*) AS copy_ready_cards,
    count(*) FILTER (WHERE blocked_by_stardust) AS blocked_by_stardust,
    count(*) FILTER (WHERE blocked_stardust_only) AS blocked_stardust_only,
    count(*) FILTER (WHERE blocked_gold_only) AS blocked_gold_only,
    count(*) FILTER (WHERE ready_now) AS upgradable_now
FROM scoped
GROUP BY scope, level_to
ORDER BY scope, level_to;

WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
weekly_active AS (
    SELECT DISTINCT a.id AS account_id
    FROM accounts a
    CROSS JOIN win w
    WHERE a.account_status = 'active'
      AND (
          (a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts)
          OR EXISTS (
              SELECT 1 FROM account_transactions t
              WHERE t.account_id = a.id AND t.created_at >= w.start_ts AND t.created_at < w.end_ts
                AND coalesce(t.source_table, '') <> 'account_deletion'
          )
          OR EXISTS (
              SELECT 1 FROM battle_run_results brr
              JOIN battle_result_receipts r ON r.result_id = brr.result_id
              WHERE brr.account_id = a.id AND r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM draft_runs dr
              WHERE dr.account_id = a.id AND dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM rewarded_ad_attempts ad
              WHERE ad.account_id = a.id AND ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM ai_challenge_attempts aca
              WHERE aca.account_id = a.id AND coalesce(aca.completed_at, aca.created_at) >= w.start_ts
                AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
          )
      )
),
per_account AS (
    SELECT
        wa.account_id,
        count(ucc.card_id) FILTER (
            WHERE c.level_to IS NOT NULL AND uw.stardust < c.required_stardust
        ) AS blocked_cards
    FROM weekly_active wa
    JOIN user_wallets uw ON uw.account_id = wa.account_id
    LEFT JOIN user_card_collection ucc
        ON ucc.account_id = wa.account_id AND ucc.upgrade_level < 3
    LEFT JOIN card_upgrade_costs c
        ON c.level_from = ucc.upgrade_level AND ucc.copy_count >= c.required_copy_count
    GROUP BY wa.account_id
)
SELECT
    count(*) AS weekly_active_accounts,
    count(*) FILTER (WHERE blocked_cards > 0) AS accounts_with_stardust_block,
    coalesce(sum(blocked_cards), 0) AS total_blocked_cards,
    round(coalesce(percentile_cont(0.50) WITHIN GROUP (ORDER BY blocked_cards), 0)::numeric, 2) AS p50_blocked_per_account,
    round(coalesce(avg(blocked_cards), 0)::numeric, 2) AS avg_blocked_per_account,
    round(coalesce(percentile_cont(0.90) WITHIN GROUP (ORDER BY blocked_cards), 0)::numeric, 2) AS p90_blocked_per_account
FROM per_account;

\echo ''
\echo '[10a] 보상형 광고 시도 · 지급 · 실패 (rewarded_ad_attempts)'
\echo '  ※ 주의: 클라이언트 SDK 로드 실패/no-fill(서버 attempt 생성 전)은 DB에 저장되지 않아 LevelPlay 대시보드 별도 확인 필요'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
)
SELECT
    ad.attempt_status,
    coalesce(ad.failure_code, '-') AS failure_code,
    count(*) AS attempts,
    coalesce(sum(ad.reward_ticket_count) FILTER (WHERE ad.attempt_status = 'granted'), 0) AS tickets_granted
FROM rewarded_ad_attempts ad
CROSS JOIN win w
WHERE ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
GROUP BY ad.attempt_status, coalesce(ad.failure_code, '-')
ORDER BY ad.attempt_status, attempts DESC;

\echo ''
\echo '[10b] 보상형 광고 서버 콜백 이벤트 (rewarded_ad_events)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
)
SELECT
    ev.processing_result,
    ev.signature_verified,
    count(*) AS callbacks
FROM rewarded_ad_events ev
CROSS JOIN win w
WHERE ev.received_at >= w.start_ts AND ev.received_at < w.end_ts
GROUP BY ev.processing_result, ev.signature_verified
ORDER BY ev.processing_result, ev.signature_verified DESC;

\echo ''
\echo '[11] 재화 보유량 분포 (중앙값 · 상위 10%, 현재 스냅샷)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT end_ts - make_interval(days => window_days) AS start_ts, end_ts FROM params
),
weekly_active AS (
    SELECT DISTINCT a.id AS account_id
    FROM accounts a
    CROSS JOIN win w
    WHERE a.account_status = 'active'
      AND (
          (a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts)
          OR EXISTS (
              SELECT 1 FROM account_transactions t
              WHERE t.account_id = a.id AND t.created_at >= w.start_ts AND t.created_at < w.end_ts
                AND coalesce(t.source_table, '') <> 'account_deletion'
          )
          OR EXISTS (
              SELECT 1 FROM battle_run_results brr
              JOIN battle_result_receipts r ON r.result_id = brr.result_id
              WHERE brr.account_id = a.id AND r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM draft_runs dr
              WHERE dr.account_id = a.id AND dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM rewarded_ad_attempts ad
              WHERE ad.account_id = a.id AND ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
          )
          OR EXISTS (
              SELECT 1 FROM ai_challenge_attempts aca
              WHERE aca.account_id = a.id AND coalesce(aca.completed_at, aca.created_at) >= w.start_ts
                AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
          )
      )
),
wallets AS (
    SELECT 'all_active' AS scope, uw.resource_gold, uw.stardust, uw.tickets
    FROM user_wallets uw
    JOIN accounts a ON a.id = uw.account_id AND a.account_status = 'active'
    UNION ALL
    SELECT 'weekly_active' AS scope, uw.resource_gold, uw.stardust, uw.tickets
    FROM user_wallets uw
    JOIN weekly_active wa ON wa.account_id = uw.account_id
),
unpivoted AS (
    SELECT scope, '1_gold' AS currency, resource_gold::numeric AS amount FROM wallets
    UNION ALL
    SELECT scope, '2_stardust' AS currency, stardust::numeric AS amount FROM wallets
    UNION ALL
    SELECT scope, '3_tickets' AS currency, tickets::numeric AS amount FROM wallets
)
SELECT
    scope,
    currency,
    count(*) AS accounts,
    coalesce(sum(amount), 0)::bigint AS total,
    coalesce(min(amount), 0)::bigint AS min_val,
    round(coalesce(percentile_cont(0.50) WITHIN GROUP (ORDER BY amount), 0)::numeric, 1) AS p50_median,
    round(coalesce(avg(amount), 0), 1) AS mean_val,
    round(coalesce(percentile_cont(0.90) WITHIN GROUP (ORDER BY amount), 0)::numeric, 1) AS p90_top10pct,
    coalesce(max(amount), 0)::bigint AS max_val
FROM unpivoted
GROUP BY scope, currency
ORDER BY scope, currency;

\echo ''
\echo '[12a] 가벼운 유저 주간 이탈률 (전주 일반 전투 판수 코호트 → 금주 복귀 비교)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT
        end_ts - make_interval(days => window_days * 2) AS prev_start_ts,
        end_ts - make_interval(days => window_days) AS start_ts,
        end_ts
    FROM params
),
prev_cohort AS (
    SELECT
        brr.account_id,
        count(*)::int AS prev_games,
        count(*) FILTER (WHERE brr.won = true)::int AS prev_wins
    FROM battle_run_results brr
    JOIN battle_result_receipts r ON r.result_id = brr.result_id
    JOIN accounts a ON a.id = brr.account_id AND a.account_status = 'active'
    CROSS JOIN win w
    WHERE r.recorded_at >= w.prev_start_ts AND r.recorded_at < w.start_ts
    GROUP BY brr.account_id
),
curr_active AS (
    SELECT DISTINCT account_id FROM (
        SELECT brr.account_id
        FROM battle_run_results brr
        JOIN battle_result_receipts r ON r.result_id = brr.result_id
        CROSS JOIN win w
        WHERE r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
        UNION ALL
        SELECT aca.account_id
        FROM ai_challenge_attempts aca
        CROSS JOIN win w
        WHERE coalesce(aca.completed_at, aca.created_at) >= w.start_ts
          AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
        UNION ALL
        SELECT t.account_id
        FROM account_transactions t
        CROSS JOIN win w
        WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
          AND coalesce(t.source_table, '') <> 'account_deletion'
        UNION ALL
        SELECT dr.account_id
        FROM draft_runs dr
        CROSS JOIN win w
        WHERE dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
        UNION ALL
        SELECT ad.account_id
        FROM rewarded_ad_attempts ad
        CROSS JOIN win w
        WHERE ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
        UNION ALL
        SELECT a.id AS account_id
        FROM accounts a
        CROSS JOIN win w
        WHERE a.account_status = 'active'
          AND a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts
    ) s
),
bucketed AS (
    SELECT
        CASE
            WHEN pc.prev_games BETWEEN 1 AND 4 THEN '1_very_light (1~4판)'
            WHEN pc.prev_games BETWEEN 5 AND 14 THEN '2_light (5~14판)'
            WHEN pc.prev_games BETWEEN 15 AND 29 THEN '3_medium (15~29판)'
            ELSE '4_steady (30판+)'
        END AS prev_volume_tier,
        (ca.account_id IS NOT NULL) AS returned_this_week
    FROM prev_cohort pc
    LEFT JOIN curr_active ca ON ca.account_id = pc.account_id
)
SELECT
    prev_volume_tier,
    count(*) AS prev_week_accounts,
    count(*) FILTER (WHERE returned_this_week) AS returned,
    count(*) FILTER (WHERE NOT returned_this_week) AS churned,
    round(100.0 * count(*) FILTER (WHERE NOT returned_this_week) / nullif(count(*), 0), 1) AS churn_pct
FROM bucketed
GROUP BY prev_volume_tier
ORDER BY prev_volume_tier;

\echo ''
\echo '[12b] 저승률 유저 주간 이탈률 (전주 일반 전투 승률 코호트 → 금주 복귀 비교)'
WITH params AS (
    SELECT
        coalesce(nullif(:'end_utc', '')::timestamptz, now()) AS end_ts,
        greatest(1, (:'days')::int) AS window_days
),
win AS (
    SELECT
        end_ts - make_interval(days => window_days * 2) AS prev_start_ts,
        end_ts - make_interval(days => window_days) AS start_ts,
        end_ts
    FROM params
),
prev_cohort AS (
    SELECT
        brr.account_id,
        count(*)::int AS prev_games,
        (100.0 * count(*) FILTER (WHERE brr.won = true) / nullif(count(*), 0)) AS prev_win_pct
    FROM battle_run_results brr
    JOIN battle_result_receipts r ON r.result_id = brr.result_id
    JOIN accounts a ON a.id = brr.account_id AND a.account_status = 'active'
    CROSS JOIN win w
    WHERE r.recorded_at >= w.prev_start_ts AND r.recorded_at < w.start_ts
    GROUP BY brr.account_id
),
curr_active AS (
    SELECT DISTINCT account_id FROM (
        SELECT brr.account_id
        FROM battle_run_results brr
        JOIN battle_result_receipts r ON r.result_id = brr.result_id
        CROSS JOIN win w
        WHERE r.recorded_at >= w.start_ts AND r.recorded_at < w.end_ts
        UNION ALL
        SELECT aca.account_id
        FROM ai_challenge_attempts aca
        CROSS JOIN win w
        WHERE coalesce(aca.completed_at, aca.created_at) >= w.start_ts
          AND coalesce(aca.completed_at, aca.created_at) < w.end_ts
        UNION ALL
        SELECT t.account_id
        FROM account_transactions t
        CROSS JOIN win w
        WHERE t.created_at >= w.start_ts AND t.created_at < w.end_ts
          AND coalesce(t.source_table, '') <> 'account_deletion'
        UNION ALL
        SELECT dr.account_id
        FROM draft_runs dr
        CROSS JOIN win w
        WHERE dr.updated_at >= w.start_ts AND dr.updated_at < w.end_ts
        UNION ALL
        SELECT ad.account_id
        FROM rewarded_ad_attempts ad
        CROSS JOIN win w
        WHERE ad.created_at >= w.start_ts AND ad.created_at < w.end_ts
        UNION ALL
        SELECT a.id AS account_id
        FROM accounts a
        CROSS JOIN win w
        WHERE a.account_status = 'active'
          AND a.last_login_at >= w.start_ts AND a.last_login_at < w.end_ts
    ) s
),
bucketed AS (
    SELECT
        CASE
            WHEN pc.prev_win_pct < 35.0 THEN '1_low (<35%)'
            WHEN pc.prev_win_pct < 45.0 THEN '2_below_avg (35~45%)'
            WHEN pc.prev_win_pct < 55.0 THEN '3_mid (45~55%)'
            ELSE '4_high (>=55%)'
        END AS prev_winrate_tier,
        (ca.account_id IS NOT NULL) AS returned_this_week
    FROM prev_cohort pc
    LEFT JOIN curr_active ca ON ca.account_id = pc.account_id
)
SELECT
    prev_winrate_tier,
    count(*) AS prev_week_accounts,
    count(*) FILTER (WHERE returned_this_week) AS returned,
    count(*) FILTER (WHERE NOT returned_this_week) AS churned,
    round(100.0 * count(*) FILTER (WHERE NOT returned_this_week) / nullif(count(*), 0), 1) AS churn_pct
FROM bucketed
GROUP BY prev_winrate_tier
ORDER BY prev_winrate_tier;

ROLLBACK;
