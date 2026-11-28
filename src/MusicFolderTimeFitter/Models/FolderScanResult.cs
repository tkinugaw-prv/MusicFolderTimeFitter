namespace MusicFolderTimeFitter.Models
{
    /// <summary>
    /// フォルダー1件分の集計結果を表すクラス。一覧表示の1行に対応する。
    /// </summary>
    public sealed class FolderScanResult
    {
        /// <summary>フォルダーの絶対パス（AIMP 再生用）。</summary>
        public required string AbsolutePath { get; init; }

        /// <summary>ルートフォルダーからの相対パス（一覧表示用）。</summary>
        public required string RelativePath { get; init; }

        /// <summary>直下ファイルの合計再生時間。</summary>
        public required TimeSpan TotalDuration { get; init; }

        /// <summary>代表値: 作曲者（値なしは "(不明)"）。</summary>
        public required string Composer { get; init; }

        /// <summary>代表値: アーティスト（値なしは "(不明)"）。</summary>
        public required string Artist { get; init; }

        /// <summary>代表値: アルバム（値なしは "(不明)"）。</summary>
        public required string Album { get; init; }

        /// <summary>代表値: アルバムアーティスト（値なしは "(不明)"）。</summary>
        public required string AlbumArtist { get; init; }

        /// <summary>代表値: 年（値なしは "(不明)"）。</summary>
        public required string Year { get; init; }

        /// <summary>スキャン時の残り時間に対する余裕時間（残り時間 − 合計時間）。スキャン後に設定される。</summary>
        public TimeSpan Slack { get; set; }

        /// <summary>フォルダー直下の集計対象ファイルの絶対パス（ファイル名順）。</summary>
        public IReadOnlyList<string> FilePaths { get; init; } = [];

        /// <summary>フォルダー直下の集計対象ファイルのタグ情報（<see cref="FilePaths"/> と同じ順）。</summary>
        public IReadOnlyList<MusicFileInfo> Files { get; init; } = [];

        /// <summary>フォルダー内の作品の一覧（分割しない場合はフォルダー全体の1作品）。</summary>
        public IReadOnlyList<MusicWork> Works { get; init; } = [];

        /// <summary>一部の行で再生対象にした作品（ファイル名順）。フォルダー全体の行では null。</summary>
        public IReadOnlyList<MusicWork>? SelectedWorks { get; init; }

        /// <summary>一部の行の2行目に出す、対象トラックと曲名の説明。フォルダー全体の行では空文字列。</summary>
        public string PartialDescription { get; init; } = string.Empty;

        /// <summary>フォルダー内の一部の作品だけを再生対象にした行か。</summary>
        public bool IsPartial
        {
            get
            {
                return SelectedWorks != null;
            }
        }

        /// <summary>一覧に表示するフォルダー名（一部の行は末尾に "[一部]" を付ける）。</summary>
        public string DisplayName
        {
            get
            {
                return IsPartial ? $"{RelativePath} {Const.PARTIAL_ROW_MARK}" : RelativePath;
            }
        }

        /// <summary>再生対象のファイルの絶対パス（ファイル名順）。フォルダー全体の行では空。</summary>
        public IReadOnlyList<string> PlayTargetPaths
        {
            get
            {
                if (SelectedWorks == null)
                {
                    return [];
                }

                return SelectedWorks
                    .SelectMany(w => Enumerable.Range(w.StartIndex, w.Count))
                    .Select(i => FilePaths[i])
                    .ToList();
            }
        }

        /// <summary>再生対象の曲名（フリーワード絞り込み用）。フォルダー全体の行では空。</summary>
        public IReadOnlyList<string> PlayTargetTitles
        {
            get
            {
                if (SelectedWorks == null)
                {
                    return [];
                }

                return SelectedWorks
                    .SelectMany(w => Enumerable.Range(w.StartIndex, w.Count))
                    .Select(i => Files[i].Title ?? string.Empty)
                    .ToList();
            }
        }

        /// <summary>合計再生時間の表示用文字列（HH:mm:ss、24時間超も総時間表記）。</summary>
        public string TotalDurationText
        {
            get
            {
                return FormatDuration(TotalDuration);
            }
        }

        /// <summary>余裕時間の表示用文字列（HH:mm:ss、24時間超も総時間表記）。</summary>
        public string SlackText
        {
            get
            {
                return FormatDuration(Slack);
            }
        }

        /// <summary>
        /// 時間量を HH:mm:ss 形式（24時間超も総時間表記）に整形する。
        /// </summary>
        /// <param name="duration">整形対象の時間量。</param>
        /// <returns>整形後の文字列。</returns>
        private static string FormatDuration(TimeSpan duration)
        {
            return $"{(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}";
        }
    }
}
