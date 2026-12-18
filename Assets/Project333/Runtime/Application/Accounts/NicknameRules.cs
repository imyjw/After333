using System;

namespace Project333.Runtime.Application.Accounts
{
    // 2026-12-10 (CC-20261210-01): nickname rules shared by the app (instant feedback) and the
    // server (final check; the server project links this file). Nicknames may repeat; the
    // permanent player code tells accounts apart.
    public static class NicknameRules
    {
        public const int MinLength = 2;
        public const int MaxLength = 10;
        public const int ChangeCooldownDays = 30;
        public const string Placeholder = "모험가";
        public const int PlayerCodeLength = 8;
        public const string PlayerCodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
        public const string InvalidNicknameCode = "invalid_nickname";
        public const string NotAllowedCode = "nickname_not_allowed";
        public const string RuleDescription = "2~10자 한글·영문·숫자 (띄어쓰기·특수문자 불가)";

        // Whole-name matches (short words that appear inside ordinary names).
        private static readonly string[] ReservedExactNames =
        {
            "gm", "admin", "root", "운영", "관리", Placeholder
        };

        // Matched anywhere in the name, ignoring letter case and digits placed between letters.
        private static readonly string[] BlockedFragments =
        {
            // Impersonating the operator or the game.
            "운영자", "운영진", "운영팀", "관리자", "개발자", "공식", "33or3", "after333", "team333", "탈퇴한사용자",
            "administrator", "moderator", "official",
            // Korean profanity and slurs.
            "시발", "씨발", "씨빨", "씨팔", "시팔", "씹", "병신", "븅신", "빙신", "좆", "존나", "졸라",
            "개새끼", "개색기", "새끼", "지랄", "미친놈", "미친년", "엠창", "느금", "니애미", "니엄마",
            "애미", "애비", "섹스", "보지", "자지", "창녀", "창놈", "걸레", "한남충", "김치녀", "메갈",
            "일베", "틀딱", "장애인새", "꼴페미",
            // English profanity and slurs.
            "fuck", "shit", "bitch", "nigger", "nigga", "cunt", "pussy", "asshole", "porn", "rape",
            "hitler", "nazi", "sex", "dick"
        };

        private static readonly string[] SuggestionAdjectives =
        {
            "용감한", "날쌘", "고요한", "붉은", "푸른", "빛나는", "강철", "황금", "은빛", "그림자",
            "전설의", "떠도는", "잠든", "새벽의", "불꽃", "얼음", "번개", "작은", "거대한", "현명한"
        };

        private static readonly string[] SuggestionNouns =
        {
            "고블린", "기사", "마법사", "궁수", "드래곤", "무사", "협객", "로봇", "늑대", "여우",
            "검객", "사냥꾼", "방랑자", "탐험가", "정령", "골렘", "닌자", "주술사", "용병", "수호자"
        };

        public static bool TryNormalize(
            string input,
            out string nickname,
            out string errorCode,
            out string errorMessage)
        {
            nickname = input == null ? string.Empty : input.Trim();
            errorCode = string.Empty;
            errorMessage = string.Empty;

            if (nickname.Length < MinLength || nickname.Length > MaxLength)
            {
                errorCode = InvalidNicknameCode;
                errorMessage = $"닉네임은 {MinLength}~{MaxLength}자로 입력해주세요.";
                return false;
            }

            for (var i = 0; i < nickname.Length; i++)
            {
                if (!IsAllowedCharacter(nickname[i]))
                {
                    errorCode = InvalidNicknameCode;
                    errorMessage = "닉네임에는 한글, 영문, 숫자만 쓸 수 있습니다. (띄어쓰기·특수문자 불가)";
                    return false;
                }
            }

            if (ContainsBlockedWord(nickname))
            {
                errorCode = NotAllowedCode;
                errorMessage = "사용할 수 없는 단어가 들어 있습니다. 다른 닉네임을 입력해주세요.";
                return false;
            }

            return true;
        }

        public static bool IsAllowedCharacter(char character)
        {
            return character is >= '가' and <= '힣' ||
                   character is >= 'a' and <= 'z' ||
                   character is >= 'A' and <= 'Z' ||
                   character is >= '0' and <= '9';
        }

        public static bool ContainsBlockedWord(string nickname)
        {
            if (string.IsNullOrEmpty(nickname)) return false;
            var lower = nickname.ToLowerInvariant();
            var lettersOnly = RemoveDigits(lower);
            for (var i = 0; i < ReservedExactNames.Length; i++)
            {
                if (string.Equals(lower, ReservedExactNames[i], StringComparison.Ordinal) ||
                    string.Equals(lettersOnly, ReservedExactNames[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            for (var i = 0; i < BlockedFragments.Length; i++)
            {
                var fragment = BlockedFragments[i];
                if (lower.IndexOf(fragment, StringComparison.Ordinal) >= 0 ||
                    lettersOnly.IndexOf(fragment, StringComparison.Ordinal) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsValidPlayerCode(string code)
        {
            if (code == null || code.Length != PlayerCodeLength) return false;
            for (var i = 0; i < code.Length; i++)
            {
                if (PlayerCodeAlphabet.IndexOf(code[i]) < 0) return false;
            }

            return true;
        }

        public static string FormatPlayerCode(string code)
        {
            return string.IsNullOrWhiteSpace(code) ? string.Empty : "#" + code.Trim();
        }

        public static string SuggestNickname(Random random)
        {
            random ??= new Random();
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var candidate = SuggestionAdjectives[random.Next(SuggestionAdjectives.Length)] +
                                SuggestionNouns[random.Next(SuggestionNouns.Length)];
                if (candidate.Length <= MaxLength && !ContainsBlockedWord(candidate)) return candidate;
            }

            return "용감한고블린";
        }

        private static string RemoveDigits(string value)
        {
            var hasDigit = false;
            for (var i = 0; i < value.Length; i++)
            {
                if (value[i] is >= '0' and <= '9')
                {
                    hasDigit = true;
                    break;
                }
            }

            if (!hasDigit) return value;
            var buffer = new char[value.Length];
            var length = 0;
            for (var i = 0; i < value.Length; i++)
            {
                if (value[i] is < '0' or > '9') buffer[length++] = value[i];
            }

            return new string(buffer, 0, length);
        }
    }
}
