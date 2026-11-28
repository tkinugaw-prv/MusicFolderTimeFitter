using System.IO;
using MusicFolderTimeFitter.Models;

namespace MusicFolderTimeFitter.Services
{
    /// <summary>
    /// 一覧の行（フォルダー全体の行・一部の行）を組み立てるクラス。
    /// </summary>
    public static class FolderResultBuilder
    {
        /// <summary>
        /// フォルダー全体の行を組み立てる。作品の区切りもここで行う。
        /// </summary>
        /// <param name="rootPath">ルートフォルダーの絶対パス。</param>
        /// <param name="directory">集計対象フォルダーの絶対パス。</param>
        /// <param name="filePaths">フォルダー直下の集計対象ファイル（ファイル名順）。</param>
        /// <param name="files">各ファイルのタグ情報（<paramref name="filePaths"/> と同じ順、1件以上）。</param>
        /// <param name="hasNoSplitFile">フォルダーに <c>.nosplit</c> があれば true。</param>
        /// <returns>フォルダー全体の行。</returns>
        public static FolderScanResult CreateWhole(
            string rootPath,
            string directory,
            IReadOnlyList<string> filePaths,
            IReadOnlyList<MusicFileInfo> files,
            bool hasNoSplitFile)
        {
            string relativePath = Path.GetRelativePath(rootPath, directory);

            // ルートフォルダー自身の場合は "." になるためフォルダー名で表示する
            if (relativePath == ".")
            {
                relativePath = Path.GetFileName(Path.TrimEndingDirectorySeparator(rootPath));
            }

            WorkSplitResult split = WorkSplitter.Split(files, hasNoSplitFile);

            return new FolderScanResult
            {
                AbsolutePath = directory,
                RelativePath = relativePath,
                TotalDuration = files.Aggregate(TimeSpan.Zero, (sum, f) => sum + f.Duration),
                Composer = SelectString(files.Select(f => f.Composer)),
                Artist = SelectString(files.Select(f => f.Artist)),
                Album = SelectString(files.Select(f => f.Album)),
                AlbumArtist = SelectString(files.Select(f => f.AlbumArtist)),
                Year = SelectYear(files.Select(f => f.Year)),
                FilePaths = filePaths,
                Files = files,
                Works = split.Works,
            };
        }

        /// <summary>
        /// 全体が残り時間に収まらないフォルダーについて、一部の行を組み立てる。
        /// 収まる作品の組み合わせのうち最長のものを選び、その合計が
        /// <see cref="Const.PARTIAL_ROW_MIN_DURATION"/> 未満なら行を出さない。
        /// </summary>
        /// <param name="whole">フォルダー全体の行。</param>
        /// <param name="remaining">残り時間。</param>
        /// <returns>一部の行（余裕時間を設定済み）。出さない場合は null。</returns>
        public static FolderScanResult? TryCreatePartial(FolderScanResult whole, TimeSpan remaining)
        {
            if (whole.Works.Count < 2 || whole.TotalDuration <= remaining)
            {
                return null;
            }

            IReadOnlyList<MusicWork>? selected = WorkCombinationSelector.SelectLongest(whole.Works, remaining);

            if (selected == null)
            {
                return null;
            }

            TimeSpan totalDuration = selected.Aggregate(TimeSpan.Zero, (sum, w) => sum + w.Duration);

            if (totalDuration < Const.PARTIAL_ROW_MIN_DURATION)
            {
                return null;
            }

            List<MusicFileInfo> targetFiles = selected
                .SelectMany(w => Enumerable.Range(w.StartIndex, w.Count))
                .Select(i => whole.Files[i])
                .ToList();

            return new FolderScanResult
            {
                AbsolutePath = whole.AbsolutePath,
                RelativePath = whole.RelativePath,
                TotalDuration = totalDuration,
                Composer = SelectString(targetFiles.Select(f => f.Composer)),
                Artist = SelectString(targetFiles.Select(f => f.Artist)),
                Album = SelectString(targetFiles.Select(f => f.Album)),
                AlbumArtist = SelectString(targetFiles.Select(f => f.AlbumArtist)),
                Year = SelectYear(targetFiles.Select(f => f.Year)),
                FilePaths = whole.FilePaths,
                Files = whole.Files,
                Works = whole.Works,
                SelectedWorks = selected,
                PartialDescription = BuildPartialDescription(selected),
                PartialTracks = BuildPartialTracks(whole.FilePaths, whole.Files, selected),
                Slack = remaining - totalDuration,
            };
        }

        /// <summary>
        /// 一部の行の2行目の説明を作る。作品ごとのトラックの範囲を「, 」で並べ、最後に作品数と曲数を付ける。
        /// 例: "Tr.5-6, 7-8, 9, 10-13（4作品・9曲）"。トラックの番号はフォルダー内のファイル名順の位置（1始まり）。
        /// </summary>
        /// <param name="selected">再生対象の作品（ファイル名順、1件以上）。</param>
        /// <returns>説明の文字列。</returns>
        public static string BuildPartialDescription(IReadOnlyList<MusicWork> selected)
        {
            IEnumerable<string> ranges = selected.Select(work => work.Count == 1
                ? $"{work.StartIndex + 1}"
                : $"{work.StartIndex + 1}-{work.EndIndex + 1}");

            int trackCount = selected.Sum(w => w.Count);

            return $"Tr.{string.Join(", ", ranges)}（{selected.Count}作品・{trackCount}曲）";
        }

        /// <summary>
        /// 一部の行で再生対象になっている曲の一覧を作る（行を開いたときに表示する）。
        /// </summary>
        /// <param name="filePaths">フォルダー直下のファイル（ファイル名順）。</param>
        /// <param name="files">各ファイルのタグ情報。</param>
        /// <param name="selected">再生対象の作品（ファイル名順）。</param>
        /// <returns>曲の一覧（ファイル名順）。</returns>
        public static IReadOnlyList<PartialTrack> BuildPartialTracks(
            IReadOnlyList<string> filePaths,
            IReadOnlyList<MusicFileInfo> files,
            IReadOnlyList<MusicWork> selected)
        {
            return selected
                .SelectMany(w => Enumerable.Range(w.StartIndex, w.Count))
                .Select(i =>
                {
                    string? title = files[i].Title;

                    // 曲名タグがない場合はファイル名（拡張子なし）で代用する
                    if (string.IsNullOrWhiteSpace(title))
                    {
                        title = Path.GetFileNameWithoutExtension(filePaths[i]);
                    }

                    return new PartialTrack(i + 1, title.Trim(), files[i].Duration);
                })
                .ToList();
        }

        /// <summary>
        /// 文字列タグの代表値を表示用文字列で返す（値なしは "(不明)"）。
        /// </summary>
        /// <param name="values">各ファイルのタグ値。</param>
        /// <returns>表示用文字列。</returns>
        private static string SelectString(IEnumerable<string?> values)
        {
            return RepresentativeValueSelector.SelectString(values) ?? Const.UNKNOWN_VALUE_DISPLAY;
        }

        /// <summary>
        /// 年タグの代表値を表示用文字列で返す（値なしは "(不明)"）。
        /// </summary>
        /// <param name="years">各ファイルの年タグ値。</param>
        /// <returns>表示用文字列。</returns>
        private static string SelectYear(IEnumerable<uint> years)
        {
            uint? year = RepresentativeValueSelector.SelectYear(years);
            return year.HasValue ? year.Value.ToString() : Const.UNKNOWN_VALUE_DISPLAY;
        }
    }
}
