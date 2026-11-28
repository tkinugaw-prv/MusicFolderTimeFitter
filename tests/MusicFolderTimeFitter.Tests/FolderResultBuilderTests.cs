using System.IO;
using MusicFolderTimeFitter.Models;
using MusicFolderTimeFitter.Services;

namespace MusicFolderTimeFitter.Tests
{
    /// <summary>
    /// <see cref="FolderResultBuilder"/> によるフォルダー全体の行・一部の行の組み立てを検証するテストクラス。
    /// </summary>
    public sealed class FolderResultBuilderTests
    {
        /// <summary>テスト用のルートフォルダー。</summary>
        private const string ROOT = @"D:\Music";

        /// <summary>テスト用のフォルダー。</summary>
        private const string DIRECTORY = @"D:\Music\Album";

        /// <summary>
        /// テスト用のファイル情報を作る。
        /// </summary>
        /// <param name="minutes">再生時間（分）。</param>
        /// <param name="title">曲名。</param>
        /// <param name="composer">作曲者。</param>
        /// <param name="year">年。</param>
        /// <returns>ファイル情報。</returns>
        private static MusicFileInfo File(double minutes, string? title, string composer = "Beethoven", uint year = 0)
        {
            return new MusicFileInfo(TimeSpan.FromMinutes(minutes), composer, "Orchestra", "Album", null, year, title);
        }

        /// <summary>
        /// ファイル情報からフォルダー全体の行を作る。
        /// </summary>
        /// <param name="files">ファイル情報（ファイル名順）。</param>
        /// <param name="hasNoSplitFile">.nosplit があるか。</param>
        /// <returns>フォルダー全体の行。</returns>
        private static FolderScanResult Whole(MusicFileInfo[] files, bool hasNoSplitFile = false)
        {
            string[] paths = Enumerable.Range(1, files.Length)
                .Select(i => Path.Combine(DIRECTORY, $"{i:00} track.flac"))
                .ToArray();

            return FolderResultBuilder.CreateWhole(ROOT, DIRECTORY, paths, files, hasNoSplitFile);
        }

        /// <summary>
        /// フォルダー全体の行に、合計時間・代表値・作品の区切りが入ることを検証する。
        /// </summary>
        [Fact]
        public void CreateWhole_集計と作品の区切り()
        {
            FolderScanResult whole = Whole(
            [
                File(20, "1. Allegro"),
                File(10, "2. Adagio"),
                File(8, "Tragic Overture", "Brahms", 1960),
            ]);

            Assert.Equal("Album", whole.RelativePath);
            Assert.Equal(TimeSpan.FromMinutes(38), whole.TotalDuration);
            Assert.Equal("Beethoven", whole.Composer);
            Assert.Equal("1960", whole.Year);
            Assert.False(whole.IsPartial);
            Assert.Equal("Album", whole.DisplayName);
            Assert.Empty(whole.PlayTargetPaths);
            Assert.Equal([(0, 2), (2, 1)], whole.Works.Select(w => (w.StartIndex, w.Count)));
        }

        /// <summary>
        /// .nosplit がある場合は作品を1つにすることを検証する。
        /// </summary>
        [Fact]
        public void CreateWhole_nosplitなら1作品()
        {
            FolderScanResult whole = Whole([File(20, "1. Allegro"), File(8, "Overture")], hasNoSplitFile: true);

            Assert.Single(whole.Works);
        }

        /// <summary>
        /// 一部の行の合計時間・余裕時間・代表値が再生対象の曲だけで計算されることを検証する。
        /// </summary>
        [Fact]
        public void TryCreatePartial_再生対象の曲だけで計算する()
        {
            FolderScanResult whole = Whole(
            [
                File(20, "1. Allegro", "Beethoven", 1970),
                File(10, "2. Adagio", "Beethoven", 1970),
                File(8, "Tragic Overture", "Brahms", 1960),
            ]);

            FolderScanResult? partial = FolderResultBuilder.TryCreatePartial(whole, TimeSpan.FromMinutes(10));

            Assert.NotNull(partial);
            Assert.True(partial.IsPartial);
            Assert.Equal("Album [一部]", partial.DisplayName);
            Assert.Equal(TimeSpan.FromMinutes(8), partial.TotalDuration);
            Assert.Equal(TimeSpan.FromMinutes(2), partial.Slack);
            Assert.Equal("Brahms", partial.Composer);
            Assert.Equal("1960", partial.Year);
            Assert.Equal("Tr.3（1作品・1曲）", partial.PartialDescription);
            Assert.Equal([new PartialTrack(3, "Tragic Overture", TimeSpan.FromMinutes(8))], partial.PartialTracks);
            Assert.Equal([Path.Combine(DIRECTORY, "03 track.flac")], partial.PlayTargetPaths);
            Assert.Equal(["Tragic Overture"], partial.PlayTargetTitles);
        }

        /// <summary>
        /// 全体が収まる・作品が1つだけ・何も収まらない場合は一部の行を作らないことを検証する。
        /// </summary>
        [Fact]
        public void TryCreatePartial_行を作らない場合()
        {
            FolderScanResult split = Whole([File(20, "1. Allegro"), File(8, "Overture")]);
            FolderScanResult single = Whole([File(20, "1. Allegro"), File(8, "2. Adagio")]);

            Assert.Null(FolderResultBuilder.TryCreatePartial(split, TimeSpan.FromMinutes(30)));
            Assert.Null(FolderResultBuilder.TryCreatePartial(single, TimeSpan.FromMinutes(25)));
            Assert.Null(FolderResultBuilder.TryCreatePartial(split, TimeSpan.FromMinutes(5)));
        }

        /// <summary>
        /// 選んだ組み合わせが3分未満なら一部の行を作らないことを検証する（拍手だけの行を避ける）。
        /// </summary>
        [Fact]
        public void TryCreatePartial_3分未満は作らない()
        {
            FolderScanResult whole = Whole(
            [
                File(1, "0"),
                File(30, "1. Allegro"),
                File(1.5, "5."),
            ]);

            // 登場（1 分）と拍手（1.5 分）だけの 2.5 分の組み合わせは出さない
            Assert.Null(FolderResultBuilder.TryCreatePartial(whole, TimeSpan.FromMinutes(5)));

            FolderScanResult? partial = FolderResultBuilder.TryCreatePartial(whole, TimeSpan.FromMinutes(31));
            Assert.NotNull(partial);
            Assert.Equal(TimeSpan.FromMinutes(31), partial.TotalDuration);
        }

        /// <summary>
        /// 2行目の説明が、作品ごとのトラックの範囲と作品数・曲数になることを検証する。
        /// </summary>
        [Fact]
        public void BuildPartialDescription_範囲と数()
        {
            MusicWork[] selected =
            [
                new(4, 2, TimeSpan.FromMinutes(5)),
                new(6, 2, TimeSpan.FromMinutes(10)),
                new(8, 1, TimeSpan.FromMinutes(3)),
                new(9, 4, TimeSpan.FromMinutes(13)),
            ];

            Assert.Equal("Tr.5-6, 7-8, 9, 10-13（4作品・9曲）", FolderResultBuilder.BuildPartialDescription(selected));
        }

        /// <summary>
        /// 行を開いたときの曲の一覧が再生対象の曲だけになり、曲名がなければファイル名で代用されることを検証する。
        /// </summary>
        [Fact]
        public void BuildPartialTracks_再生対象の曲だけ()
        {
            MusicFileInfo[] files =
            [
                File(10, "1. Allegro con brio"),
                File(2.5, "2. Adagio"),
                File(10, "3. Finale"),
                File(65.25, null),
            ];
            string[] paths = ["01 a.flac", "02 b.flac", "03 c.flac", @"D:\x\04 Overture Egmont.flac"];
            MusicWork[] selected = [new(0, 2, TimeSpan.FromMinutes(12.5)), new(3, 1, TimeSpan.FromMinutes(65.25))];

            IReadOnlyList<PartialTrack> tracks = FolderResultBuilder.BuildPartialTracks(paths, files, selected);

            Assert.Equal(["Tr.1", "Tr.2", "Tr.4"], tracks.Select(t => t.TrackText));
            Assert.Equal(["1. Allegro con brio", "2. Adagio", "04 Overture Egmont"], tracks.Select(t => t.Title));
            Assert.Equal(["10:00", "2:30", "1:05:15"], tracks.Select(t => t.DurationText));
        }

        /// <summary>
        /// 行の開閉状態の変更が通知されることを検証する（画面の RowDetails の表示に使う）。
        /// </summary>
        [Fact]
        public void IsExpanded_変更を通知する()
        {
            FolderScanResult whole = Whole([File(20, "1. Allegro"), File(8, "Overture")]);
            var changed = new List<string?>();
            whole.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            whole.IsExpanded = true;
            whole.IsExpanded = true;
            whole.IsExpanded = false;

            Assert.Equal([nameof(FolderScanResult.IsExpanded), nameof(FolderScanResult.IsExpanded)], changed);
        }

        /// <summary>
        /// コマンドラインの長さの見積もりを検証する（実行ファイルと各引数を引用符で囲み、空白で区切る）。
        /// </summary>
        [Fact]
        public void EstimateCommandLineLength_引用符と空白を含めて数える()
        {
            // "D:\a.exe" "x y" "z" → 10 + 6 + 4 = 20
            int length = AimpLauncher.EstimateCommandLineLength(@"D:\a.exe", ["x y", "z"]);

            Assert.Equal(20, length);
        }
    }
}
