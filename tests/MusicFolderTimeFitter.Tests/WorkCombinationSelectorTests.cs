using System.Diagnostics;
using MusicFolderTimeFitter.Models;
using MusicFolderTimeFitter.Services;

namespace MusicFolderTimeFitter.Tests
{
    /// <summary>
    /// <see cref="WorkCombinationSelector"/> の組み合わせの選び方を検証するテストクラス。
    /// </summary>
    public sealed class WorkCombinationSelectorTests
    {
        /// <summary>
        /// 再生時間（分）の一覧から、連続して並ぶ1曲ずつの作品の一覧を作る。
        /// </summary>
        /// <param name="minutes">各作品の再生時間（分）。</param>
        /// <returns>作品の一覧。</returns>
        private static List<MusicWork> Works(params double[] minutes)
        {
            return minutes
                .Select((m, i) => new MusicWork(i, 1, TimeSpan.FromMinutes(m)))
                .ToList();
        }

        /// <summary>
        /// 選んだ作品の位置の一覧を返す。
        /// </summary>
        /// <param name="selected">選んだ作品。</param>
        /// <returns>位置の配列。</returns>
        private static int[] Indexes(IReadOnlyList<MusicWork>? selected)
        {
            Assert.NotNull(selected);
            return selected.Select(w => w.StartIndex).ToArray();
        }

        /// <summary>
        /// 収まる作品が1つだけのときは、それを選ぶことを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_一部だけ収まる()
        {
            IReadOnlyList<MusicWork>? selected =
                WorkCombinationSelector.SelectLongest(Works(50, 10), TimeSpan.FromMinutes(55));

            Assert.Equal([0], Indexes(selected));
        }

        /// <summary>
        /// 飛び飛びの組み合わせが最長なら、それを選ぶことを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_飛び飛びが最長()
        {
            IReadOnlyList<MusicWork>? selected =
                WorkCombinationSelector.SelectLongest(Works(20, 30, 25), TimeSpan.FromMinutes(46));

            Assert.Equal([0, 2], Indexes(selected));
        }

        /// <summary>
        /// 何も収まらない場合は null を返すことを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_何も収まらない()
        {
            Assert.Null(WorkCombinationSelector.SelectLongest(Works(30, 40), TimeSpan.FromMinutes(20)));
            Assert.Null(WorkCombinationSelector.SelectLongest(Works(30), TimeSpan.Zero));
            Assert.Null(WorkCombinationSelector.SelectLongest([], TimeSpan.FromMinutes(20)));
        }

        /// <summary>
        /// 残り時間とちょうど同じ長さの組み合わせも収まるとみなすことを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_ちょうど同じ長さは収まる()
        {
            IReadOnlyList<MusicWork>? selected =
                WorkCombinationSelector.SelectLongest(Works(10, 20, 40), TimeSpan.FromMinutes(30));

            Assert.Equal([0, 1], Indexes(selected));
        }

        /// <summary>
        /// 同じ長さなら作品数が少ないものを選ぶことを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_同じ長さなら作品数が少ないもの()
        {
            // {0,1} = 30 分（2作品）と {2} = 30 分（1作品）
            IReadOnlyList<MusicWork>? selected =
                WorkCombinationSelector.SelectLongest(Works(10, 20, 30, 50), TimeSpan.FromMinutes(35));

            Assert.Equal([2], Indexes(selected));
        }

        /// <summary>
        /// 同じ長さ・同じ作品数なら、位置のリストを前から比べて小さいものを選ぶことを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_同じ長さと作品数ならファイル名順で前のもの()
        {
            // {0,3} と {1,2} はどちらも 30 分・2作品。{0,3} が前
            IReadOnlyList<MusicWork>? selected =
                WorkCombinationSelector.SelectLongest(Works(10, 15, 15, 20, 60), TimeSpan.FromMinutes(30));

            Assert.Equal([0, 3], Indexes(selected));

            // 1作品同士なら位置が前のもの
            selected = WorkCombinationSelector.SelectLongest(Works(40, 20, 20), TimeSpan.FromMinutes(25));

            Assert.Equal([1], Indexes(selected));
        }

        /// <summary>
        /// 秒より細かい差でも厳密に最長のものを選ぶことを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_秒未満の差も区別する()
        {
            var works = new List<MusicWork>
            {
                new(0, 1, TimeSpan.FromMilliseconds(600_400)),
                new(1, 1, TimeSpan.FromMilliseconds(600_500)),
                new(2, 1, TimeSpan.FromMinutes(30)),
            };

            IReadOnlyList<MusicWork>? selected = WorkCombinationSelector.SelectLongest(works, TimeSpan.FromMinutes(11));

            Assert.Equal([1], Indexes(selected));
        }

        /// <summary>
        /// 作品数が多い場合（秒単位の動的計画法）も、最長・作品数が少ない・ファイル名順で前の順で選ぶことを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_作品数が多い場合も同じ規則で選ぶ()
        {
            // 21作品: 先頭20作品は各1分、最後は5分
            double[] minutes = [.. Enumerable.Repeat(1.0, 20), 5.0];

            // 5.5 分 → 5 分が最長。1作品（最後の5分）が最少
            IReadOnlyList<MusicWork>? selected =
                WorkCombinationSelector.SelectLongest(Works(minutes), TimeSpan.FromMinutes(5.5));
            Assert.Equal([20], Indexes(selected));

            // 4.5 分 → 4 分が最長。1分×4 のうちファイル名順で前のもの
            selected = WorkCombinationSelector.SelectLongest(Works(minutes), TimeSpan.FromMinutes(4.5));
            Assert.Equal([0, 1, 2, 3], Indexes(selected));
        }

        /// <summary>
        /// 秒単位の動的計画法では再生時間を秒に切り上げるため、選んだ組み合わせが必ず残り時間に収まることを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_秒単位でも残り時間を超えない()
        {
            // 各作品 60.4 秒 × 25。残り時間 181 秒 → 切り上げ 61 秒 × 2 = 122 秒（3作品は 183 秒で超える）
            List<MusicWork> works = Enumerable.Range(0, 25)
                .Select(i => new MusicWork(i, 1, TimeSpan.FromMilliseconds(60_400)))
                .ToList();

            IReadOnlyList<MusicWork>? selected = WorkCombinationSelector.SelectLongest(works, TimeSpan.FromSeconds(181));

            Assert.Equal([0, 1], Indexes(selected));
        }

        /// <summary>
        /// 作品数が多いフォルダー（40作品）でも短時間で選べることを検証する。
        /// </summary>
        [Fact]
        public void SelectLongest_作品数が多くても短時間で終わる()
        {
            var random = new Random(12345);
            double[] minutes = Enumerable.Range(0, 40).Select(_ => 1 + (random.NextDouble() * 9)).ToArray();
            List<MusicWork> works = Works(minutes);
            TimeSpan limit = TimeSpan.FromMinutes(minutes.Sum() / 2);

            var stopwatch = Stopwatch.StartNew();
            IReadOnlyList<MusicWork>? selected = WorkCombinationSelector.SelectLongest(works, limit);
            stopwatch.Stop();

            Assert.NotNull(selected);
            Assert.True(selected.Aggregate(TimeSpan.Zero, (sum, w) => sum + w.Duration) <= limit);
            Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(5), $"所要時間: {stopwatch.Elapsed}");
        }
    }
}
