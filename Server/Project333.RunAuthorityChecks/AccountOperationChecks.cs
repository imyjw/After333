using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Project333.PvpServer.Auth;
using Project333.PvpServer.Cards;
using Project333.PvpServer.Persistence.Db;

static class AccountOperationChecks
{
    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };
    public sealed record ReplayRequest(string Token, string Path, string Body, Guid AccountId);
    static string ReplayFile => Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("AFTER333_AUTHORITY_TEST_DATA"))!, "operation-replays.json");

    public static async Task Run(HttpClient http, NpgsqlConnection db, IConfiguration config,
        GameIdAuthResponse a, GameIdAuthResponse b, Action<string> pass, CancellationToken ct)
    {
        // Reuse two accounts created by the synthetic run-start checks; never touch live data.
        await Sql("update user_wallets set resource_gold=1000,tickets=10,stardust=1000 where account_id in (@a,@b)", ("a", a.Account.Id), ("b", b.Account.Id));
        await Sql("insert into user_card_collection(account_id,card_id,copy_count,upgrade_level) values(@a,'firebolt',500,0) on conflict(account_id,card_id) do update set copy_count=500,upgrade_level=0", ("a", a.Account.Id));
        // Max level 3 (2026-12-01): firebolt reaches Lv.3 below; Firewall stays Lv.0 for the zero-balance check.
        await Sql("insert into user_card_collection(account_id,card_id,copy_count,upgrade_level) values(@a,'Firewall',3,0) on conflict(account_id,card_id) do update set copy_count=3,upgrade_level=0", ("a", a.Account.Id));
        var ticketId = Guid.NewGuid().ToString("D");
        var ticket = new { requestId = ticketId, ticketCount = 1, expectedUnitGoldCost = 3 };
        var purchases = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Send(http,a.SessionToken,"/wallet/purchase-ticket",ticket,ct)));
        Require(purchases.All(r => r.Status == HttpStatusCode.OK) && purchases.Count(r => !r.Body.Field("replayed").GetBoolean()) == 1, "Concurrent ticket retries must have one original and seven replays.");
        await Totals(a.Account.Id,997,11,500,0,1);
        pass("eight authenticated concurrent ticket retries charge exactly 3 gold, grant one ticket and write one receipt/ledger entry");

        var upgradeId = Guid.NewGuid().ToString("D");
        var upgrade = new { requestId = upgradeId, cardId = "firebolt", expectedUpgradeLevel = 0, expectedCopyCount = 3, expectedGoldCost = 10, expectedStardustCost = 1 };
        var upgrades = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Send(http,a.SessionToken,"/cards/upgrade",upgrade,ct)));
        Require(upgrades.All(r => r.Status == HttpStatusCode.OK) && upgrades.Count(r => !r.Body.Field("replayed").GetBoolean()) == 1, "Concurrent upgrade retries must advance one level.");
        // Migration0034 (2026-12-13): Lv.0 -> Lv.1 costs 3 copies, 10 Gold and 1 Stardust.
        await Totals(a.Account.Id,987,11,497,1,2,999);
        pass("eight authenticated concurrent upgrade retries consume 3 copies, 10 gold and 1 Stardust only once and stop at level 1");

        var snapshot = await Snapshot(db,a.Account.Id,ct);
        await Error("/wallet/purchase-ticket",new { requestId=ticketId,ticketCount=2 },409,"request_id_conflict");
        await Error("/cards/upgrade",new { requestId=ticketId,cardId="firebolt",expectedUpgradeLevel=1 },409,"request_id_conflict");
        await Error("/cards/upgrade",new { requestId=upgradeId,cardId="firebolt",expectedUpgradeLevel=1 },409,"request_id_conflict");
        await Error("/cards/upgrade",new { requestId=upgradeId,cardId="Firewall",expectedUpgradeLevel=0 },409,"request_id_conflict");
        Require(await Snapshot(db,a.Account.Id,ct)==snapshot,"Conflicting receipt payload changed data.");
        var other = await Send(http,b.SessionToken,"/wallet/purchase-ticket",ticket,ct);
        Require(other.Status==HttpStatusCode.OK && !other.Body.Field("replayed").GetBoolean(),"A different account must own its own request-id namespace.");
        Require(await Snapshot(db,a.Account.Id,ct)==snapshot,"Cross-account reuse affected original account.");
        pass("same request id with changed count/card/level/operation returns 409 unchanged; another account gets an independent receipt");

        var levelRaces = await Task.WhenAll(Enumerable.Range(0,8).Select(_=>Send(http,a.SessionToken,"/cards/upgrade",
            new { requestId=Guid.NewGuid().ToString("D"),cardId="firebolt",expectedUpgradeLevel=1,expectedCopyCount=10,expectedGoldCost=100,expectedStardustCost=5 },ct)));
        Require(levelRaces.Count(r=>r.Status==HttpStatusCode.OK)==1 && levelRaces.Count(r=>r.Status==HttpStatusCode.Conflict && Code(r.Body)=="card_upgrade_conflict")==7,"Different request ids from the same displayed level must not chain upgrades.");
        // Migration0034: Lv.1 -> Lv.2 costs 10 copies, 100 Gold and 5 Stardust.
        await Totals(a.Account.Id,887,11,487,2,3,994);
        pass("eight different request ids for the same displayed upgrade level produce one upgrade and seven stale-level conflicts");

        snapshot=await Snapshot(db,a.Account.Id,ct);
        var replay=await Send(http,a.SessionToken,"/cards/upgrade",new {requestId=upgradeId,cardId=" FIREBOLT ",expectedUpgradeLevel=0},ct);
        Require(replay.Status==HttpStatusCode.OK && replay.Body.Field("replayed").GetBoolean() && replay.Body.Field("wallet").Field("resourceGold").GetInt64()==887 && replay.Body.Field("wallet").Field("stardust").GetInt64()==994 && replay.Body.Field("upgradeCost").Field("requiredStardust").GetInt64()==1 && replay.Body.Field("upgradedCard").Field("upgradeLevel").GetInt32()==2 && replay.Body.Field("upgradeCost").Field("levelTo").GetInt32()==1,"Replay must retain original cost but return current wallet/collection, accepting canonical card spelling.");
        var ticketReplay=await Send(http,a.SessionToken,"/wallet/purchase-ticket",ticket,ct);
        Require(ticketReplay.Body.Field("wallet").Field("resourceGold").GetInt64()==887 && await Snapshot(db,a.Account.Id,ct)==snapshot,"Ticket replay returned stale balance or mutated data.");
        pass("older committed receipts replay after later spending with current wallet/card state and original cost, without stale-state rollback");

        foreach(var value in new object[] { new {ticketCount=1,expectedUnitGoldCost=3},new {ticketCount=1,requestId=""},new {ticketCount=1,requestId=Guid.Empty.ToString("D")},new {ticketCount=1,requestId="malformed"} })
            await Error("/wallet/purchase-ticket",value,400,"invalid_request_id");
        await Error("/cards/upgrade",new {cardId="firebolt"},400,"invalid_request_id");
        await Error("/cards/upgrade",new {cardId="firebolt",requestId=Guid.NewGuid().ToString("D")},400,"invalid_expected_upgrade_level");
        await Error("/cards/upgrade",new {cardId="firebolt",requestId=Guid.NewGuid().ToString("D"),expectedUpgradeLevel=-1},400,"invalid_expected_upgrade_level");
        await Error("/wallet/purchase-ticket",new {ticketCount=101,requestId=Guid.NewGuid().ToString("D")},400,"invalid_ticket_count");
        // CC-20261213-02: a purchase must carry the unit price the app showed; old apps send none.
        await Error("/wallet/purchase-ticket",new {requestId=Guid.NewGuid().ToString("D"),ticketCount=1},409,"client_update_required");
        await Error("/wallet/purchase-ticket",new {requestId=Guid.NewGuid().ToString("D"),ticketCount=1,expectedUnitGoldCost=333},409,"price_changed");
        await Error("/wallet/purchase-stardust",new {requestId=Guid.NewGuid().ToString("D"),stardustCount=1},409,"client_update_required");
        await Error("/wallet/purchase-stardust",new {requestId=Guid.NewGuid().ToString("D"),stardustCount=1,expectedUnitGoldCost=33},409,"price_changed");
        // CC-20261213-03: upgrades also carry the cost the app showed (firebolt is Lv.2 here: 30 copies, 333 gold, 20 Stardust).
        await Error("/cards/upgrade",new {requestId=Guid.NewGuid().ToString("D"),cardId="firebolt",expectedUpgradeLevel=2},409,"client_update_required");
        await Error("/cards/upgrade",new {requestId=Guid.NewGuid().ToString("D"),cardId="firebolt",expectedUpgradeLevel=2,expectedCopyCount=33,expectedGoldCost=333,expectedStardustCost=333},409,"price_changed");
        Require(await Snapshot(db,a.Account.Id,ct)==snapshot,"Missing/invalid id or level changed data.");
        pass("legacy bodies without a request id, empty/malformed ids, missing/negative expected levels and invalid ticket counts fail closed without charges");
        pass("ticket, Stardust and upgrade requests without the shown price (old app) or with a stale price are refused before any charge");

        // Simulate a crash/failure at the last write, after gold/copies/tickets/ledger changed.
        var failedTicket=new {requestId=Guid.NewGuid().ToString("D"),ticketCount=1,expectedUnitGoldCost=3};
        var failedUpgrade=new {requestId=Guid.NewGuid().ToString("D"),cardId="firebolt",expectedUpgradeLevel=2,expectedCopyCount=30,expectedGoldCost=333,expectedStardustCost=20};
        await Sql("""
            create function check_fail_operation_receipt() returns trigger language plpgsql as $$ begin
              raise exception 'synthetic receipt write failure'; end; $$;
            create trigger check_fail_operation_receipt before insert on account_operation_receipts
              for each row execute function check_fail_operation_receipt();
            """);
        try
        {
            Require((int)(await Send(http,a.SessionToken,"/wallet/purchase-ticket",failedTicket,ct)).Status==500,"Injected receipt failure must fail purchase.");
            Require((int)(await Send(http,a.SessionToken,"/cards/upgrade",failedUpgrade,ct)).Status==500,"Injected receipt failure must fail upgrade.");
        }
        finally { await Sql("drop trigger check_fail_operation_receipt on account_operation_receipts; drop function check_fail_operation_receipt();"); }
        Require(await Snapshot(db,a.Account.Id,ct)==snapshot,"Late receipt failure did not roll back all economic writes.");
        Require((await Send(http,a.SessionToken,"/wallet/purchase-ticket",failedTicket,ct)).Status==HttpStatusCode.OK,"Rolled-back purchase id must be safely retryable.");
        Require((await Send(http,a.SessionToken,"/cards/upgrade",failedUpgrade,ct)).Status==HttpStatusCode.OK,"Rolled-back upgrade id must be safely retryable.");
        // Migration0034: Lv.2 -> Lv.3 costs 30 copies, 333 Gold and 20 Stardust (after the 3-Gold ticket).
        await Totals(a.Account.Id,551,12,457,3,5,974);
        pass("failure at receipt insert rolls back wallet, ticket/card grants, level and ledger; the same ids then succeed exactly once");

        var marker="operation-cancel-"+Guid.NewGuid().ToString("N");
        var cs=new NpgsqlConnectionStringBuilder(config[DbConnectionFactory.ConnectionStringKey]!){ApplicationName=marker};
        var cfg=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{[DbConnectionFactory.ConnectionStringKey]=cs.ConnectionString}).Build();
        var service=new CardUpgradeService(new DbConnectionFactory(cfg));
        var authenticated=new AuthenticatedAccount(a.Account,a.Wallet,new CollectionSummaryDto(0,Array.Empty<OwnedCardDto>()));
        snapshot=await Snapshot(db,a.Account.Id,ct);
        await using var observer = new NpgsqlConnection(config[DbConnectionFactory.ConnectionStringKey]!);
        await observer.OpenAsync(ct);
        await using(var block=await db.BeginTransactionAsync(ct))
        {
            using var canceled=CancellationTokenSource.CreateLinkedTokenSource(ct);
            await using(var command=new NpgsqlCommand("select account_id from user_wallets where account_id=@id for update",db,block))
            { command.Parameters.AddWithValue("id",a.Account.Id);await command.ExecuteScalarAsync(ct); }
            var waiting=service.UpgradeCardAsync(authenticated,new UpgradeCardRequest("firebolt",Guid.NewGuid().ToString("D"),3),canceled.Token);
            try
            {
                var blocked=false;
                for(var i=0;i<100;i++)
                {
                    await using var query=new NpgsqlCommand("select count(*) from pg_stat_activity where application_name=@name and wait_event_type='Lock'",observer);
                    query.Parameters.AddWithValue("name",marker);
                    if((long)(await query.ExecuteScalarAsync(ct))!>0){blocked=true;break;}
                    await Task.Delay(20,ct);
                }
                Require(blocked,"Upgrade must reach wallet lock before cancellation.");
                canceled.Cancel();
                try { await waiting;throw new Exception("Canceled upgrade succeeded."); }catch(OperationCanceledException){ }
            }
            finally { canceled.Cancel();await block.RollbackAsync(CancellationToken.None); }
        }
        Require(await Snapshot(db,a.Account.Id,ct)==snapshot,"Canceled lock wait changed data.");
        pass("cancellation while waiting for a wallet lock leaves no charge, upgrade or receipt");

        await Sql("update user_wallets set stardust=0 where account_id=@a",("a",a.Account.Id));
        snapshot=await Snapshot(db,a.Account.Id,ct);
        await Error("/cards/upgrade",new {requestId=Guid.NewGuid().ToString("D"),cardId="Firewall",expectedUpgradeLevel=0,expectedCopyCount=3,expectedGoldCost=10,expectedStardustCost=1},409,"insufficient_stardust");
        Require(await Snapshot(db,a.Account.Id,ct)==snapshot,"A Stardust shortage must not charge gold or copies.");
        await Sql("update user_wallets set stardust=974 where account_id=@a",("a",a.Account.Id));
        pass("an upgrade with enough copies and gold but too little Stardust fails with insufficient_stardust and changes nothing");

        await Sql("update user_wallets set resource_gold=0 where account_id=@a",("a",a.Account.Id));
        snapshot=await Snapshot(db,a.Account.Id,ct);
        await Error("/wallet/purchase-ticket",new {requestId=Guid.NewGuid().ToString("D"),ticketCount=1,expectedUnitGoldCost=3},409,"insufficient_resource_gold");
        await Error("/cards/upgrade",new {requestId=Guid.NewGuid().ToString("D"),cardId="Firewall",expectedUpgradeLevel=0,expectedCopyCount=3,expectedGoldCost=10,expectedStardustCost=1},409,"insufficient_resource_gold");
        await Error("/cards/upgrade",new {requestId=Guid.NewGuid().ToString("D"),cardId="firebolt",expectedUpgradeLevel=3},409,"max_level_reached");
        await Error("/cards/upgrade",new {requestId=Guid.NewGuid().ToString("D"),cardId="firebolt",expectedUpgradeLevel=4},400,"invalid_expected_upgrade_level");
        Require((await Send(http,a.SessionToken,"/wallet/purchase-ticket",ticket,ct)).Status==HttpStatusCode.OK && (await Send(http,a.SessionToken,"/cards/upgrade",upgrade,ct)).Status==HttpStatusCode.OK && await Snapshot(db,a.Account.Id,ct)==snapshot,"Zero balance must block new requests but still replay committed ones.");
        pass("insufficient balance and Lv.3 max level reject new operations while previously committed purchase and upgrade remain replayable without funds");


        const string resolvePath = "/account/operations/resolve";
        snapshot = await Snapshot(db,a.Account.Id,ct);
        foreach (var id in new[] { ticketId, upgradeId })
        {
            var resolved = await Send(http,a.SessionToken,resolvePath,new { requestId=id },ct);
            Require(resolved.Status == HttpStatusCode.OK && resolved.Body.Field("status").GetString()=="completed"
                && resolved.Body.Field("accountId").GetString()==a.Account.Id.ToString("D"),
                "Committed operation must resolve as completed with authenticated ownership.");
        }
        Require(await Snapshot(db,a.Account.Id,ct)==snapshot,"Resolving committed operations changed economy.");
        pass("lost purchase/upgrade responses resolve from committed records without resubmitting or charging");

        foreach (var kind in new[] { "ticket", "upgrade" })
        {
            var id = Guid.NewGuid().ToString("D");
            var cancellations = await Task.WhenAll(Enumerable.Range(0,8).Select(_ =>
                Send(http,a.SessionToken,resolvePath,new { requestId=id },ct)));
            Require(cancellations.All(r=>r.Status==HttpStatusCode.OK && r.Body.Field("status").GetString()=="cancelled"),
                "Absent operations must cancel idempotently.");
            if(kind=="ticket") await Error("/wallet/purchase-ticket",new {requestId=id,ticketCount=1,expectedUnitGoldCost=3},400,"operation_cancelled");
            else await Error("/cards/upgrade",new {requestId=id,cardId="firebolt",expectedUpgradeLevel=3},400,"operation_cancelled");
        }
        Require(await Snapshot(db,a.Account.Id,ct)==snapshot,"Cancelled requests or delayed arrivals changed economy.");
        pass("concurrent absent-operation resolution cancels permanently; late ticket/upgrade arrivals cannot charge");

        var cancelledByB = await Send(http,b.SessionToken,resolvePath,new {requestId=ticketId},ct);
        Require(cancelledByB.Status==HttpStatusCode.OK && cancelledByB.Body.Field("status").GetString()=="completed",
            "Each account resolves only its own receipt for a reused id.");
        var foreign = await Send(http,b.SessionToken,resolvePath,new {requestId=upgradeId},ct);
        Require(foreign.Status==HttpStatusCode.OK && foreign.Body.Field("status").GetString()=="cancelled",
            "Another account must not discover the original account's receipt.");
        var original = await Send(http,a.SessionToken,resolvePath,new {requestId=upgradeId},ct);
        Require(original.Body.Field("status").GetString()=="completed","Another account's cancellation affected the original.");
        await Error(resolvePath,new {requestId=""},400,"invalid_request_id");
        Require((await Send(http,"invalid-token",resolvePath,new {requestId=Guid.NewGuid().ToString("D")},ct)).Status==HttpStatusCode.Unauthorized,
            "Unauthenticated cancellation must fail.");
        pass("resolution validates request ids and authentication and remains scoped to the owning account");

        await Sql("update user_wallets set resource_gold=100 where account_id=@a",("a",a.Account.Id));
        for(var race=0;race<8;race++)
        {
            var id=Guid.NewGuid().ToString("D");
            var buy=Send(http,a.SessionToken,"/wallet/purchase-ticket",new {requestId=id,ticketCount=1,expectedUnitGoldCost=3},ct);
            var cancel=Send(http,a.SessionToken,resolvePath,new {requestId=id},ct);
            await Task.WhenAll(buy,cancel);
            var purchase=await buy;var resolution=await cancel;
            Require(resolution.Status==HttpStatusCode.OK,"Race resolution failed.");
            var completed=resolution.Body.Field("status").GetString()=="completed";
            Require(completed ? purchase.Status==HttpStatusCode.OK : Code(purchase.Body)=="operation_cancelled",
                "Completion/cancellation race reported contradictory outcomes.");
            await using var check=new NpgsqlCommand("""
                select (select count(*) from account_operation_receipts where account_id=@id and request_id=@r),
                       (select count(*) from account_operation_cancellations where account_id=@id and request_id=@r)
                """,db);
            check.Parameters.AddWithValue("id",a.Account.Id);check.Parameters.AddWithValue("r",Guid.Parse(id));
            await using var reader=await check.ExecuteReaderAsync(ct);await reader.ReadAsync(ct);
            Require(reader.GetInt64(0)==(completed?1:0) && reader.GetInt64(1)==(completed?0:1),
                "A request must have exactly one terminal outcome.");
        }
        await Sql("update user_wallets set resource_gold=0 where account_id=@a",("a",a.Account.Id));
        pass("eight purchase-versus-cancel races each produce exactly one durable terminal outcome");

        // CC-20261213-02: the shop sells Stardust for 50 gold each (was 33), with the same receipts as tickets.
        var stardustId=Guid.NewGuid().ToString("D");
        var stardustBuy=new {requestId=stardustId,stardustCount=2,expectedUnitGoldCost=50};
        await Sql("update user_wallets set resource_gold=100,stardust=0 where account_id=@b",("b",b.Account.Id));
        var stardustBuys=await Task.WhenAll(Enumerable.Range(0,8).Select(_=>Send(http,b.SessionToken,"/wallet/purchase-stardust",stardustBuy,ct)));
        Require(stardustBuys.All(r=>r.Status==HttpStatusCode.OK) && stardustBuys.Count(r=>!r.Body.Field("replayed").GetBoolean())==1
            && stardustBuys.All(r=>r.Body.Field("resourceGoldCost").GetInt64()==100),"Concurrent Stardust retries must have one original and seven replays.");
        await using(var stardustCheck=new NpgsqlCommand("""
            select w.resource_gold,w.stardust,
              (select count(*) from account_transactions where account_id=@id and source_table='stardust_purchase' and resource_gold_delta=-100 and stardust_delta=2),
              (select count(*) from account_operation_receipts where account_id=@id and operation_type='stardust_purchase')
            from user_wallets w where w.account_id=@id
            """,db))
        {
            stardustCheck.Parameters.AddWithValue("id",b.Account.Id);
            await using var reader=await stardustCheck.ExecuteReaderAsync(ct);await reader.ReadAsync(ct);
            Require(reader.GetInt64(0)==0 && reader.GetInt64(1)==2 && reader.GetInt64(2)==1 && reader.GetInt64(3)==1,
                "A Stardust purchase must charge 50 gold per Stardust once with one ledger row and one receipt.");
        }
        var stardustReplay=await Send(http,b.SessionToken,"/wallet/purchase-stardust",stardustBuy,ct);
        Require(stardustReplay.Status==HttpStatusCode.OK && stardustReplay.Body.Field("replayed").GetBoolean() && stardustReplay.Body.Field("wallet").Field("stardust").GetInt64()==2,
            "A Stardust purchase replay must return the committed receipt without charging again.");
        var tooMany=await Send(http,b.SessionToken,"/wallet/purchase-stardust",new {requestId=Guid.NewGuid().ToString("D"),stardustCount=101,expectedUnitGoldCost=50},ct);
        var poor=await Send(http,b.SessionToken,"/wallet/purchase-stardust",new {requestId=Guid.NewGuid().ToString("D"),stardustCount=2,expectedUnitGoldCost=50},ct);
        Require((int)tooMany.Status==400 && Code(tooMany.Body)=="invalid_stardust_count" && (int)poor.Status==409 && Code(poor.Body)=="insufficient_resource_gold",
            "Invalid counts and a gold shortage must fail closed.");
        pass("eight concurrent Stardust purchase retries charge 100 gold for 2 Stardust exactly once; invalid count and gold shortage fail closed");

        // Synthetic tokens only; runner reuses these after stopping/restarting its own server.
        await File.WriteAllTextAsync(ReplayFile,JsonSerializer.Serialize(new[]{
            new ReplayRequest(a.SessionToken,"/wallet/purchase-ticket",JsonSerializer.Serialize(ticket),a.Account.Id),
            new ReplayRequest(a.SessionToken,"/cards/upgrade",JsonSerializer.Serialize(upgrade),a.Account.Id)}),ct);

        async Task Error(string path,object payload,int status,string code)
        {var r=await Send(http,a.SessionToken,path,payload,ct);Require((int)r.Status==status && Code(r.Body)==code,$"Expected {status}/{code}, got {r.Status}/{Code(r.Body)}.");}
        async Task Sql(string text,params (string Key,object Value)[] args)
        {await using var command=new NpgsqlCommand(text,db);foreach(var (key,value)in args)command.Parameters.AddWithValue(key,value);await command.ExecuteNonQueryAsync(ct);}
        async Task Totals(Guid id,long gold,int tickets,int copies,int level,int receipts,long stardust=1000)
        {
            await using var command=new NpgsqlCommand("""
                select w.resource_gold,w.tickets,c.copy_count,c.upgrade_level,w.stardust,
                  (select count(*) from account_operation_receipts where account_id=@id),
                  (select count(*) from account_transactions where account_id=@id and transaction_type in ('upgrade','purchase'))
                from user_wallets w join user_card_collection c on c.account_id=w.account_id
                where w.account_id=@id and c.card_id='firebolt'
                """,db);
            command.Parameters.AddWithValue("id",id);await using var reader=await command.ExecuteReaderAsync(ct);Require(await reader.ReadAsync(ct),"Fixture missing.");
            Require(reader.GetInt64(0)==gold && reader.GetInt32(1)==tickets && reader.GetInt32(2)==copies && reader.GetInt32(3)==level && reader.GetInt64(4)==stardust && reader.GetInt64(5)==receipts && reader.GetInt64(6)==receipts,"Wallet/card/receipt/ledger totals differ from exactly-once amounts.");
        }
    }

    public static async Task ReplayAfterRestart(HttpClient http,NpgsqlConnection db,CancellationToken ct)
    {
        var requests=JsonSerializer.Deserialize<ReplayRequest[]>(await File.ReadAllTextAsync(ReplayFile,ct))!;
        foreach(var request in requests)
        {
            var before=await Snapshot(db,request.AccountId,ct);
            var reply=await Send(http,request.Token,request.Path,JsonSerializer.Deserialize<JsonElement>(request.Body),ct);
            Require(reply.Status==HttpStatusCode.OK && reply.Body.Field("replayed").GetBoolean() && reply.Body.Field("wallet").Field("resourceGold").GetInt64()==0 && await Snapshot(db,request.AccountId,ct)==before,"Restart retry charged again or failed to retrieve receipt.");
        }

        var owner=requests[0];
        await using(var query=new NpgsqlCommand("select request_id from account_operation_cancellations where account_id=@id limit 1",db))
        {
            query.Parameters.AddWithValue("id",owner.AccountId);
            var cancelled=(Guid)(await query.ExecuteScalarAsync(ct))!;
            var before=await Snapshot(db,owner.AccountId,ct);
            var result=await Send(http,owner.Token,"/account/operations/resolve",new {requestId=cancelled.ToString("D")},ct);
            var late=await Send(http,owner.Token,"/wallet/purchase-ticket",new {requestId=cancelled.ToString("D"),ticketCount=1,expectedUnitGoldCost=3},ct);
            Require(result.Status==HttpStatusCode.OK && result.Body.Field("status").GetString()=="cancelled"
                && Code(late.Body)=="operation_cancelled" && await Snapshot(db,owner.AccountId,ct)==before,
                "Restart lost cancellation tombstone or allowed a delayed charge.");
        }
        Console.WriteLine("PASS: cancellation survives server restart and prevents a delayed original request.");
        Console.WriteLine("PASS: 2 committed operations replay after a real isolated server process restart with zero balance and unchanged wallet/collection/ledger/receipts.");
    }
    static async Task<(HttpStatusCode Status,JsonElement Body)> Send(HttpClient http,string token,string path,object payload,CancellationToken ct)
    {
        using var request=new HttpRequestMessage(HttpMethod.Post,path){Content=new StringContent(JsonSerializer.Serialize(payload),Encoding.UTF8,"application/json")};
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        using var response=await http.SendAsync(request,ct);
        var text=await response.Content.ReadAsStringAsync(ct);
        return(response.StatusCode,string.IsNullOrWhiteSpace(text) ? default : JsonSerializer.Deserialize<JsonElement>(text));
    }
    static string? Code(JsonElement body)=>body.ValueKind==JsonValueKind.Object && body.TryGetProperty("error",out var error)?error.Field("code").GetString():null;
    static async Task<string> Snapshot(NpgsqlConnection db,Guid id,CancellationToken ct)
    {
        await using var command=new NpgsqlCommand("""
            select jsonb_build_object(
              'wallet',(select to_jsonb(w) from user_wallets w where account_id=@id),
              'collection',(select jsonb_agg(to_jsonb(c) order by card_id) from user_card_collection c where account_id=@id),
              'ledger',(select jsonb_agg(to_jsonb(t) order by id) from account_transactions t where account_id=@id),
              'receipts',(select jsonb_agg(to_jsonb(r) order by request_id) from account_operation_receipts r where account_id=@id))::text
            """,db);
        command.Parameters.AddWithValue("id",id);return (string)(await command.ExecuteScalarAsync(ct))!;
    }
    static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
