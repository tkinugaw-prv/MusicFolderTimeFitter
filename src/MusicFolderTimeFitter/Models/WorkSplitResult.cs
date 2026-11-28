namespace MusicFolderTimeFitter.Models
{
    /// <summary>
    /// 作品の区切りの結果の種類を表す列挙型。
    /// </summary>
    public enum WorkSplitStatus
    {
        /// <summary>2つ以上の作品に分割した。</summary>
        Split,

        /// <summary>区切る箇所がなく、フォルダー全体が1作品になった。</summary>
        SingleWork,

        /// <summary>フォルダーに <c>.nosplit</c> があるため分割しなかった。</summary>
        NoSplitFile,

        /// <summary>番号付きの作品のどれかが番号1から始まらないため分割しなかった。</summary>
        NotStartingFromOne,
    }

    /// <summary>
    /// 1フォルダー分の作品の区切りの結果を表すクラス。
    /// </summary>
    public sealed class WorkSplitResult
    {
        /// <summary>最終的な作品の一覧（分割しない場合はフォルダー全体の1作品）。</summary>
        public required IReadOnlyList<MusicWork> Works { get; init; }

        /// <summary>
        /// 区切る条件だけで分けた作品の一覧（分割しない条件を適用する前）。
        /// 分割結果の確認用。<see cref="WorkSplitStatus.NoSplitFile"/> の場合は <see cref="Works"/> と同じ。
        /// </summary>
        public required IReadOnlyList<MusicWork> CandidateWorks { get; init; }

        /// <summary>結果の種類。</summary>
        public required WorkSplitStatus Status { get; init; }
    }
}
