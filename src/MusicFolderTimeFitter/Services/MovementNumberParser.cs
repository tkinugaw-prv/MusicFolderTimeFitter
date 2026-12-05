using System.Text.RegularExpressions;
using MusicFolderTimeFitter.Models;

namespace MusicFolderTimeFitter.Services
{
    /// <summary>
    /// 曲名から楽章番号（接頭辞・番号・枝番）を読み取るクラス。
    /// 番号は「アラビア数字またはローマ数字」+ 任意の「-枝番」+「. 」または「: 」の形で、
    /// 曲名の先頭か区切り記号（": " "_ " " - "）の直後にあるもののうち最後のものを採用する。
    /// </summary>
    public static partial class MovementNumberParser
    {
        /// <summary>ローマ数字の各記号と値（大きい順、減算表記を含む）。</summary>
        private static readonly (string Symbol, int Value)[] ROMAN_SYMBOLS =
        [
            ("M", 1000), ("CM", 900), ("D", 500), ("CD", 400),
            ("C", 100), ("XC", 90), ("L", 50), ("XL", 40),
            ("X", 10), ("IX", 9), ("V", 5), ("IV", 4), ("I", 1),
        ];

        /// <summary>
        /// 番号の候補に一致する正規表現。曲名の先頭か区切り記号の直後に限る。
        /// </summary>
        /// <returns>正規表現。</returns>
        [GeneratedRegex(@"(?:^|(?<=: |_ | - ))(?<num>\d+|[IVXLCDM]+)(?:-(?<sub>\d+))?(?:\. |: )", RegexOptions.CultureInvariant)]
        private static partial Regex NumberPattern();

        /// <summary>
        /// 曲名から楽章番号を読み取る。
        /// </summary>
        /// <param name="title">曲名。</param>
        /// <param name="movementNumber">読み取った楽章番号。番号がない場合は null。</param>
        /// <returns>番号を読み取れた場合は true。</returns>
        public static bool TryParse(string? title, out MovementNumber? movementNumber)
        {
            movementNumber = null;

            if (string.IsNullOrWhiteSpace(title))
            {
                return false;
            }

            string trimmedTitle = title.Trim();

            // 有効な候補のうち最後のものを採用する（ローマ数字として不正な綴りは候補から外す）
            Match? lastValid = null;
            int lastNumber = 0;

            foreach (Match match in NumberPattern().Matches(trimmedTitle))
            {
                if (TryParseNumber(match.Groups["num"].Value, out int number) && number > 0)
                {
                    lastValid = match;
                    lastNumber = number;
                }
            }

            if (lastValid == null)
            {
                return false;
            }

            int subNumber = 0;
            Group subGroup = lastValid.Groups["sub"];

            if (subGroup.Success && !int.TryParse(subGroup.Value, out subNumber))
            {
                return false;
            }

            string prefix = trimmedTitle.Substring(0, lastValid.Index).Trim();
            movementNumber = new MovementNumber(prefix, lastNumber, subNumber);
            return true;
        }

        /// <summary>
        /// アラビア数字またはローマ数字の文字列を整数に変換する。
        /// </summary>
        /// <param name="text">数字の文字列。</param>
        /// <param name="number">変換結果。</param>
        /// <returns>変換できた場合は true。</returns>
        private static bool TryParseNumber(string text, out int number)
        {
            if (char.IsAsciiDigit(text[0]))
            {
                return int.TryParse(text, out number);
            }

            return TryParseRoman(text, out number);
        }

        /// <summary>
        /// ローマ数字を整数に変換する。標準の綴り（例: IV、IX）でないものは不正とする。
        /// </summary>
        /// <param name="text">ローマ数字の文字列（大文字）。</param>
        /// <param name="number">変換結果。</param>
        /// <returns>標準の綴りとして変換できた場合は true。</returns>
        private static bool TryParseRoman(string text, out int number)
        {
            number = 0;
            int position = 0;

            foreach ((string symbol, int value) in ROMAN_SYMBOLS)
            {
                while (string.CompareOrdinal(text, position, symbol, 0, symbol.Length) == 0)
                {
                    number += value;
                    position += symbol.Length;
                }
            }

            if (position != text.Length || number == 0)
            {
                number = 0;
                return false;
            }

            // 変換した値を書き戻して一致するか確認し、"IIII" や "VX" のような綴りを除く
            if (ToRoman(number) != text)
            {
                number = 0;
                return false;
            }

            return true;
        }

        /// <summary>
        /// 整数を標準の綴りのローマ数字に変換する。
        /// </summary>
        /// <param name="number">変換する整数（1以上）。</param>
        /// <returns>ローマ数字の文字列。</returns>
        private static string ToRoman(int number)
        {
            var builder = new System.Text.StringBuilder();
            int remaining = number;

            foreach ((string symbol, int value) in ROMAN_SYMBOLS)
            {
                while (remaining >= value)
                {
                    builder.Append(symbol);
                    remaining -= value;
                }
            }

            return builder.ToString();
        }
    }
}
