using MusicFolderTimeFitter.Models;
using MusicFolderTimeFitter.Services;

namespace MusicFolderTimeFitter.Tests
{
    /// <summary>
    /// <see cref="WorkSplitter"/> の作品の区切りを検証するテストクラス。
    /// </summary>
    public sealed class WorkSplitterTests
    {
        /// <summary>
        /// テスト用のファイル情報を作る（再生時間は分単位）。
        /// </summary>
        /// <param name="title">曲名。</param>
        /// <param name="composer">作曲者。</param>
        /// <param name="minutes">再生時間（分）。</param>
        /// <returns>ファイル情報。</returns>
        private static MusicFileInfo File(string? title, string? composer = "Beethoven", int minutes = 5)
        {
            return new MusicFileInfo(TimeSpan.FromMinutes(minutes), composer, null, null, null, 0, title);
        }

        /// <summary>
        /// 作品の一覧を (先頭位置, ファイル数) の組に変換する。
        /// </summary>
        /// <param name="works">作品の一覧。</param>
        /// <returns>(先頭位置, ファイル数) の配列。</returns>
        private static (int Start, int Count)[] Ranges(IReadOnlyList<MusicWork> works)
        {
            return works.Select(w => (w.StartIndex, w.Count)).ToArray();
        }

        /// <summary>
        /// 交響曲（番号付き）と序曲（番号なし）が分かれることを検証する。
        /// </summary>
        [Fact]
        public void Split_SymphonyAndOverture()
        {
            MusicFileInfo[] files =
            [
                File("1. Allegro con brio", minutes: 18),
                File("2. Marcia funebre", minutes: 16),
                File("3. Scherzo", minutes: 6),
                File("4. Finale", minutes: 12),
                File("Overture Egmont", minutes: 9),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.Split, result.Status);
            Assert.Equal([(0, 4), (4, 1)], Ranges(result.Works));
            Assert.Equal(TimeSpan.FromMinutes(52), result.Works[0].Duration);
            Assert.Equal(TimeSpan.FromMinutes(9), result.Works[1].Duration);
        }

        /// <summary>
        /// 番号が戻ったところ（2曲目の交響曲）で区切られることを検証する。
        /// </summary>
        [Fact]
        public void Split_NumberResets()
        {
            MusicFileInfo[] files =
            [
                File("I. Allegro"),
                File("II. Andante"),
                File("I. Adagio"),
                File("II. Presto"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.Split, result.Status);
            Assert.Equal([(0, 2), (2, 2)], Ranges(result.Works));
        }

        /// <summary>
        /// 枝番が増えていく間は同じ作品で、番号が戻ると区切られることを検証する。
        /// </summary>
        [Fact]
        public void Split_SubNumbers()
        {
            MusicFileInfo[] files =
            [
                File("1. Introduction"),
                File("2-1. Variation"),
                File("2-2. Variation"),
                File("3. Finale"),
                File("1-1. Allegro"),
                File("1-2. Allegro"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.Split, result.Status);
            Assert.Equal([(0, 4), (4, 2)], Ranges(result.Works));
        }

        /// <summary>
        /// 接頭辞が変わったところで区切られることを検証する。
        /// </summary>
        [Fact]
        public void Split_PrefixChanges()
        {
            MusicFileInfo[] files =
            [
                File("Sonata No.1: I. Allegro"),
                File("Sonata No.1: II. Adagio"),
                File("Sonata No.2: III. Presto"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal([(0, 2), (2, 1)], Ranges(result.CandidateWorks));

            // 2作品目が番号3から始まるため、分割しない
            Assert.Equal(WorkSplitStatus.NotStartingFromOne, result.Status);
            Assert.Equal([(0, 3)], Ranges(result.Works));
        }

        /// <summary>
        /// 接頭辞の大文字小文字の違いだけでは区切られないことを検証する。
        /// </summary>
        [Fact]
        public void Split_PrefixIgnoresCase()
        {
            MusicFileInfo[] files =
            [
                File("Symphony No.4 in E flat major_ I. Bewegt"),
                File("Symphony No.4 in E Flat major_ II. Andante"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.SingleWork, result.Status);
            Assert.Equal([(0, 2)], Ranges(result.Works));
        }

        /// <summary>
        /// 「番号: 」形式の楽章が「番号. 」形式の楽章と同じ作品になることを検証する。
        /// </summary>
        [Fact]
        public void Split_ColonNumberContinuesWork()
        {
            MusicFileInfo[] files =
            [
                File("1. Allegro"),
                File("2. Adagio"),
                File("3. Scherzo"),
                File("4: Finale: Allegro moderato"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.SingleWork, result.Status);
            Assert.Equal([(0, 4)], Ranges(result.Works));
        }

        /// <summary>
        /// 番号なしの曲が続いても、作曲者が変われば区切られることを検証する。
        /// </summary>
        [Fact]
        public void Split_ComposerChanges()
        {
            MusicFileInfo[] files =
            [
                File("Overture Egmont", "Beethoven"),
                File("Coriolan Overture", "Beethoven"),
                File("Tragic Overture", "Brahms"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.Split, result.Status);
            Assert.Equal([(0, 2), (2, 1)], Ranges(result.Works));
        }

        /// <summary>
        /// 作曲者が空の曲は区切る理由にならず、作品内の作曲者との比較が続くことを検証する。
        /// </summary>
        [Fact]
        public void Split_EmptyComposerIsIgnored()
        {
            MusicFileInfo[] files =
            [
                File("1. Allegro", "Beethoven"),
                File("2. Adagio", null),
                File("3. Scherzo", "  "),
                File("4. Finale", "Beethoven"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.SingleWork, result.Status);
            Assert.Equal([(0, 4)], Ranges(result.Works));
        }

        /// <summary>
        /// 空の作曲者を挟んで別の作曲者になった場合は区切られることを検証する。
        /// </summary>
        [Fact]
        public void Split_ComposerChangesAcrossEmpty()
        {
            MusicFileInfo[] files =
            [
                File("Overture Egmont", "Beethoven"),
                File("Unknown piece", null),
                File("Tragic Overture", "Brahms"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.Split, result.Status);
            Assert.Equal([(0, 2), (2, 1)], Ranges(result.Works));
        }

        /// <summary>
        /// 番号なしの同じ作曲者の曲が続く場合は分割されないことを検証する（分かっている限界）。
        /// </summary>
        [Fact]
        public void Split_UnnumberedSameComposerIsSingleWork()
        {
            MusicFileInfo[] files =
            [
                File("Overture Egmont"),
                File("Coriolan Overture"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.SingleWork, result.Status);
            Assert.Equal([(0, 2)], Ranges(result.Works));
        }

        /// <summary>
        /// 番号付きの作品が番号1から始まらない場合は、フォルダー全体を分割しないことを検証する。
        /// </summary>
        [Fact]
        public void Split_NotStartingFromOneKeepsWholeFolder()
        {
            MusicFileInfo[] files =
            [
                File("Overture Egmont"),
                File("2. Adagio"),
                File("3. Finale"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.NotStartingFromOne, result.Status);
            Assert.Equal([(0, 3)], Ranges(result.Works));
            Assert.Equal([(0, 1), (1, 2)], Ranges(result.CandidateWorks));
            Assert.Equal(TimeSpan.FromMinutes(15), result.Works[0].Duration);
        }

        /// <summary>
        /// 番号1・枝番2から始まる作品も「番号1から始まる」とみなすことを検証する。
        /// </summary>
        [Fact]
        public void Split_StartingFromOneWithSubNumberIsAllowed()
        {
            MusicFileInfo[] files =
            [
                File("Overture Egmont"),
                File("1-2. Allegro"),
                File("2. Adagio"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.Split, result.Status);
            Assert.Equal([(0, 1), (1, 2)], Ranges(result.Works));
        }

        /// <summary>
        /// <c>.nosplit</c> がある場合は分割しないことを検証する。
        /// </summary>
        [Fact]
        public void Split_NoSplitFile()
        {
            MusicFileInfo[] files =
            [
                File("1. Allegro"),
                File("Overture Egmont"),
            ];

            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile: true);

            Assert.Equal(WorkSplitStatus.NoSplitFile, result.Status);
            Assert.Equal([(0, 2)], Ranges(result.Works));
            Assert.Equal([(0, 2)], Ranges(result.CandidateWorks));
        }

        /// <summary>
        /// 1曲だけのフォルダーは1作品になることを検証する。
        /// </summary>
        [Fact]
        public void Split_SingleFile()
        {
            WorkSplitResult result = WorkSplitter.Split([File("1. Allegro")], hasNoSplitFile: false);

            Assert.Equal(WorkSplitStatus.SingleWork, result.Status);
            Assert.Equal([(0, 1)], Ranges(result.Works));
        }

        /// <summary>
        /// ファイルが0件の場合は例外になることを検証する。
        /// </summary>
        [Fact]
        public void Split_EmptyThrows()
        {
            Assert.Throws<ArgumentException>(() => WorkSplitter.Split([], hasNoSplitFile: false));
        }
    }
}
