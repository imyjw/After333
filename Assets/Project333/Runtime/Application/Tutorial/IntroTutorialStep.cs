using System.Collections.Generic;

namespace Project333.Runtime.Application.Tutorial
{
    public enum IntroCue
    {
        Welcome,
        StartRun,
        Legendary,
        SecondPick,
        CompleteDeck,
        StartBattle,
        Mulligan,
        ConfirmMulligan,
        Goal,
        Boards,
        Resources,
        SelectWeaver,
        SummonWeaver,
        EndFirst,
        EnemyGoblin,
        AfterGoblin,
        Income,
        SelectMaster,
        BlockedAttack,
        AttackGoblin,
        WaitForCounter,
        Counter,
        SummonArcher,
        Payment,
        EndSecond,
        EnemySpell,
        AfterSpell,
        Spell,
        Assist,
        FinishFight,
        LastHit,
        WaitForVictory,
        Victory,
        Gift,
    }

    public enum IntroInput
    {
        Next, StartRun, Pick, Continue, StartBattle, SelectGoblin, ConfirmMulligan, SelectWeaver, Command, EndTurn, Automatic, SelectMaster, Finish
    }

    public readonly struct IntroTutorialStep
    {
        public readonly int ScriptNumber;
        public readonly IntroCue Cue;
        public readonly IntroInput Input;
        public readonly string Dialogue;

        private IntroTutorialStep(int number, IntroCue cue, IntroInput input, string dialogue)
        {
            ScriptNumber = number;
            Cue = cue;
            Input = input;
            Dialogue = dialogue;
        }

        // Script numbers stay aligned with docs/intro_tutorial_script_ko.md.
        // Empty dialogue cues gate input or animation without adding a Next button.
        internal static readonly IReadOnlyList<IntroTutorialStep> Script = System.Array.AsReadOnly(new[]
        {
            new IntroTutorialStep(1, IntroCue.Welcome, IntroInput.Next, "안녕하신가! 나는 개방 방주라네. 누군가의 부탁을 받고 자네에게 게임에 대한 가르침을 주러 왔지."),
            new IntroTutorialStep(1, IntroCue.StartRun, IntroInput.StartRun, "먼저 게임을 시작해보세. 게임 시작을 누르게."),
            new IntroTutorialStep(2, IntroCue.Legendary, IntroInput.Pick, "먼저 전투에 사용할 덱을 만들어 보세. 세 장의 전설 카드 중 마음에 드는 카드 한 장을 골라보게."),
            new IntroTutorialStep(3, IntroCue.SecondPick, IntroInput.Pick, "잘 했네. 마음에 드는 카드 한 장만 더 골라보게."),
            new IntroTutorialStep(4, IntroCue.CompleteDeck, IntroInput.Continue, "이렇게 카드를 한 장씩 골라 총 33장의 덱을 만드는 것이네. 이번에는 처음이니 나머지 카드를 내가 골라주겠네!"),
            new IntroTutorialStep(5, IntroCue.StartBattle, IntroInput.StartBattle, "덱이 준비되었으니 전투를 해야겠지. 전투 버튼을 눌러보게."),
            new IntroTutorialStep(6, IntroCue.Mulligan, IntroInput.SelectGoblin, "전투를 시작하기 전에 첫 손패에 들고 갈 카드 중 바꾸고 싶은 카드를 교체할 수 있네.\n고블린 카드를 선택하고 확인 버튼을 눌러서 교체해보게."),
            new IntroTutorialStep(7, IntroCue.ConfirmMulligan, IntroInput.ConfirmMulligan, ""),
            new IntroTutorialStep(8, IntroCue.Goal, IntroInput.Next, "전투에서 승리하려면 상대 마스터의 체력을 0으로 만들어야 하네. 양쪽 마스터는 체력 333, 공격력 3으로 시작하지."),
            new IntroTutorialStep(9, IntroCue.Boards, IntroInput.Next, "왼쪽은 자네의 전장이고 오른쪽은 상대의 전장이라네. 자네의 유닛과 건물은 왼쪽 전장에 소환할 수 있지."),
            new IntroTutorialStep(10, IntroCue.Resources, IntroInput.Next, "왼쪽 아래에는 자네의 자원이, 위에는 상대의 자원이 표시되네. 자원의 종류는 마나, 기, 전력, 골드 이렇게 총 4가지가 있네. 내 턴이 될 때마다 3골드를 기본적으로 지급받네."),
            new IntroTutorialStep(11, IntroCue.SelectWeaver, IntroInput.SelectWeaver, "이제 유닛을 소환해보세. 손패의 마나 위버 카드를 선택해보게."),
            new IntroTutorialStep(12, IntroCue.SummonWeaver, IntroInput.Command, "마나 위버를 소환하려면 마나 2가 필요하네. 우린 마나가 아직 없지만, 만능 자원인 골드 2로 대신 낼 수 있네. 표시된 빈칸을 누르거나 빈칸으로 카드를 드래그하여 소환해보게."),
            new IntroTutorialStep(13, IntroCue.EndFirst, IntroInput.EndTurn, "마나 위버는 자네의 턴이 돌아올 때마다 마나를 1씩 생산하네. 턴을 종료해보게."),
            new IntroTutorialStep(13, IntroCue.EnemyGoblin, IntroInput.Automatic, ""),
            new IntroTutorialStep(13, IntroCue.AfterGoblin, IntroInput.Automatic, ""),
            new IntroTutorialStep(14, IntroCue.Income, IntroInput.Next, "자네의 턴이 돌아왔군! 턴당 기본 골드 3과 추가로 마나 위버가 생산한 마나 1을 획득했네."),
            new IntroTutorialStep(15, IntroCue.SelectMaster, IntroInput.SelectMaster, "이번에는 공격을 해보세. 자네의 마스터로 상대 마스터를 공격해보지. 자네의 마스터를 선택하게."),
            new IntroTutorialStep(15, IntroCue.BlockedAttack, IntroInput.Command, "이제 상대 마스터를 눌러보게."),
            new IntroTutorialStep(16, IntroCue.AttackGoblin, IntroInput.Command, "이런! 상대 고블린이 앞을 막고 있군. 자네의 마스터처럼 근접 공격을 하는 유닛은 앞을 막고 있는 적을 먼저 상대해야 하네. 마스터로 상대의 고블린을 공격해보게."),
            new IntroTutorialStep(16, IntroCue.WaitForCounter, IntroInput.Automatic, ""),
            new IntroTutorialStep(16, IntroCue.Counter, IntroInput.Next, "방금처럼 근접 유닛이 근접 유닛을 공격하면 공격받는 유닛이 반격해서 공격하는 유닛도 피해를 받는다네."),
            new IntroTutorialStep(17, IntroCue.SummonArcher, IntroInput.Command, "하지만 원거리 공격을 하는 유닛이라면 반격도 안 받고, 뒤에 있는 적도 공격할 수 있지. 스켈레톤아처를 소환해보게!"),
            new IntroTutorialStep(18, IntroCue.Payment, IntroInput.Next, "마나 1을 사용하여 소환에 성공했네. 마나, 기, 전력 자원은 만능 자원인 골드보다 먼저 지불된다네."),
            new IntroTutorialStep(19, IntroCue.EndSecond, IntroInput.EndTurn, "유닛은 보통 소환한 다음 턴부터 공격할 수 있네. 턴을 종료해보게."),
            new IntroTutorialStep(20, IntroCue.EnemySpell, IntroInput.Automatic, ""),
            new IntroTutorialStep(20, IntroCue.AfterSpell, IntroInput.Automatic, ""),
            new IntroTutorialStep(20, IntroCue.Spell, IntroInput.Next, "이런! 상대가 마법 카드로 마나 위버를 쓰러뜨렸군. 마법 카드는 이렇게 다양한 효과를 즉시 발휘할 수 있네."),
            new IntroTutorialStep(21, IntroCue.Assist, IntroInput.Automatic, "슬슬 끝낼 시간이군. 내가 상대 마스터의 체력을 조금 줄여주겠네."),
            new IntroTutorialStep(22, IntroCue.FinishFight, IntroInput.Command, "상대의 체력이 20 남았네. 스켈레톤아처와 파이어볼을 이용하면 이번 턴에 승리할 수 있겠군. 상대 마스터를 마무리해보게!"),
            new IntroTutorialStep(22, IntroCue.LastHit, IntroInput.Command, ""),
            new IntroTutorialStep(22, IntroCue.WaitForVictory, IntroInput.Automatic, ""),
            new IntroTutorialStep(23, IntroCue.Victory, IntroInput.Next, "훌륭하네! 기본적인 건 이제 다 가르쳤지만, 좀 더 자세히 배우고 싶다면 튜토리얼 버튼을 눌러서 날 찾아오게. 자네에겐 언제든지 가르침을 내려주겠네."),
            new IntroTutorialStep(24, IntroCue.Gift, IntroInput.Finish, "참, 자네를 위해 준비한 선물이 있으니 선물함도 확인해보게!"),
        });
    }
}
