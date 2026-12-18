using System;
using NUnit.Framework;
using Project333.Runtime.Application.Accounts;

namespace Project333.Tests.EditMode
{
    // CC-20261210-01: rules shared by the app and the server (the server project links NicknameRules.cs).
    public sealed class NicknameRulesTests
    {
        [TestCase("용사", "용사")]
        [TestCase("Hero7", "Hero7")]
        [TestCase("  재원A1  ", "재원A1")]
        [TestCase("가나다라마바사아자차", "가나다라마바사아자차")]
        [TestCase("모험가A", "모험가A")]
        public void Accepts_KoreanEnglishDigits_TwoToTenCharacters(string input, string expected)
        {
            Assert.That(NicknameRules.TryNormalize(input, out var nickname, out var code, out var message), Is.True, message);
            Assert.That(nickname, Is.EqualTo(expected));
            Assert.That(code, Is.Empty);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("a")]
        [TestCase("가나다라마바사아자차카")]
        [TestCase("닉 네임")]
        [TestCase("닉네임!")]
        [TestCase("ㅋㅋㅋ")]
        [TestCase("ab\U0001F600")]
        [TestCase("<b>ab</b>")]
        public void Rejects_LengthAndCharacters(string input)
        {
            Assert.That(NicknameRules.TryNormalize(input, out _, out var code, out var message), Is.False);
            Assert.That(code, Is.EqualTo(NicknameRules.InvalidNicknameCode));
            Assert.That(message, Is.Not.Empty);
        }

        [TestCase("운영자")]
        [TestCase("공식After")]
        [TestCase("GM")]
        [TestCase("admin1")]
        [TestCase("시1발")]
        [TestCase("Fu1ck")]
        [TestCase("Team333")]
        [TestCase("33OR3")]
        [TestCase("After333")]
        [TestCase("모험가")]
        public void Rejects_BlockedWords_IgnoringCaseAndDigits(string input)
        {
            Assert.That(NicknameRules.TryNormalize(input, out _, out var code, out _), Is.False);
            Assert.That(code, Is.EqualTo(NicknameRules.NotAllowedCode));
        }

        [TestCase("Sigma")]
        [TestCase("GMaster")]
        [TestCase("운영의신")]
        public void ShortReservedWords_OnlyBlockTheWholeName(string input)
        {
            Assert.That(NicknameRules.TryNormalize(input, out _, out _, out var message), Is.True, message);
        }

        [Test]
        public void PlayerCode_HasEightUnambiguousCharacters()
        {
            Assert.That(NicknameRules.IsValidPlayerCode("ABCD2345"), Is.True);
            Assert.That(NicknameRules.IsValidPlayerCode("ABCD234"), Is.False);
            Assert.That(NicknameRules.IsValidPlayerCode("ABCD2340"), Is.False, "0 is excluded.");
            Assert.That(NicknameRules.IsValidPlayerCode("ABCDO234"), Is.False, "O is excluded.");
            Assert.That(NicknameRules.IsValidPlayerCode("abcd2345"), Is.False);
            Assert.That(NicknameRules.FormatPlayerCode("ABCD2345"), Is.EqualTo("#ABCD2345"));
            Assert.That(NicknameRules.FormatPlayerCode(""), Is.Empty);
        }

        [Test]
        public void Suggestions_AlwaysPassTheRules()
        {
            var random = new Random(333);
            for (var i = 0; i < 300; i++)
            {
                var suggestion = NicknameRules.SuggestNickname(random);
                Assert.That(NicknameRules.TryNormalize(suggestion, out _, out _, out var message), Is.True, suggestion + ": " + message);
            }
        }
    }
}
