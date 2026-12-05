using MusicFolderTimeFitter.Models;
using MusicFolderTimeFitter.Services;

namespace MusicFolderTimeFitter.Tests
{
    /// <summary>
    /// <see cref="MovementNumberParser"/> の楽章番号の読み取りを検証するテストクラス。
    /// </summary>
    public sealed class MovementNumberParserTests
    {
        /// <summary>
        /// 番号を読み取れる形式で、接頭辞・番号・枝番が期待どおりになることを検証する。
        /// </summary>
        /// <param name="title">曲名。</param>
        /// <param name="prefix">期待する接頭辞。</param>
        /// <param name="number">期待する番号。</param>
        /// <param name="subNumber">期待する枝番。</param>
        [Theory]
        [InlineData("1. Allegro", "", 1, 0)]
        [InlineData("4-1. Presto", "", 4, 1)]
        [InlineData("II. Adagio", "", 2, 0)]
        [InlineData("IV. Finale", "", 4, 0)]
        [InlineData("XII. Coda", "", 12, 0)]
        [InlineData("Symphony No.15 in A major, Op.141_ II. Adagio", "Symphony No.15 in A major, Op.141_", 2, 0)]
        [InlineData("Symphony No.5: I. Allegro con brio", "Symphony No.5:", 1, 0)]
        [InlineData("Piano Sonata No.8 - 3. Rondo", "Piano Sonata No.8 -", 3, 0)]
        [InlineData("  10. Allegro  ", "", 10, 0)]
        [InlineData("Suite: 1. Prelude - 2. Allemande", "Suite: 1. Prelude -", 2, 0)]
        [InlineData("4: Finale: Bewegt, doch nicht zu schnell", "", 4, 0)]
        [InlineData("III: Scherzo", "", 3, 0)]
        [InlineData("Symphony No.4 in E flat major, _Romantic_ IV. Finale", "Symphony No.4 in E flat major, _Romantic_", 4, 0)]
        public void TryParse_ReadsNumber(string title, string prefix, int number, int subNumber)
        {
            bool result = MovementNumberParser.TryParse(title, out MovementNumber? movementNumber);

            Assert.True(result);
            Assert.Equal(new MovementNumber(prefix, number, subNumber), movementNumber);
        }

        /// <summary>
        /// 番号として読まない形式では番号なしになることを検証する。
        /// </summary>
        /// <param name="title">曲名。</param>
        [Theory]
        [InlineData("Overture Egmont")]
        [InlineData("I Got Rhythm")]
        [InlineData("1.Allegro")]
        [InlineData("1:Allegro")]
        [InlineData("5.")]
        [InlineData("0")]
        [InlineData("Symphony No.15")]
        [InlineData("Op. 67")]
        [InlineData("IIII. Wrong")]
        [InlineData("VX. Wrong")]
        [InlineData("0. Zero")]
        [InlineData("ii. lowercase")]
        [InlineData("第1楽章 Allegro")]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void TryParse_NoNumber(string? title)
        {
            bool result = MovementNumberParser.TryParse(title, out MovementNumber? movementNumber);

            Assert.False(result);
            Assert.Null(movementNumber);
        }

        /// <summary>
        /// (番号, 枝番) の組の大小比較を検証する。
        /// </summary>
        /// <param name="previousNumber">前の番号。</param>
        /// <param name="previousSub">前の枝番。</param>
        /// <param name="currentNumber">後ろの番号。</param>
        /// <param name="currentSub">後ろの枝番。</param>
        /// <param name="expected">後ろが大きいと期待するか。</param>
        [Theory]
        [InlineData(1, 0, 2, 0, true)]
        [InlineData(4, 0, 4, 1, true)]
        [InlineData(4, 1, 4, 2, true)]
        [InlineData(4, 2, 5, 0, true)]
        [InlineData(2, 0, 2, 0, false)]
        [InlineData(4, 1, 4, 0, false)]
        [InlineData(3, 0, 1, 0, false)]
        public void IsGreaterThan_ComparesPair(
            int previousNumber,
            int previousSub,
            int currentNumber,
            int currentSub,
            bool expected)
        {
            var previous = new MovementNumber(string.Empty, previousNumber, previousSub);
            var current = new MovementNumber(string.Empty, currentNumber, currentSub);

            Assert.Equal(expected, current.IsGreaterThan(previous));
        }
    }
}
