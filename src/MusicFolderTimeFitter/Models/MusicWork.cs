namespace MusicFolderTimeFitter.Models
{
    /// <summary>
    /// フォルダー直下で連続するファイルのまとまり（作品）を表すレコード。
    /// </summary>
    /// <param name="StartIndex">先頭ファイルの位置（ファイル名順、0始まり）。</param>
    /// <param name="Count">含まれるファイル数（1以上）。</param>
    /// <param name="Duration">含まれるファイルの合計再生時間。</param>
    public sealed record MusicWork(int StartIndex, int Count, TimeSpan Duration)
    {
        /// <summary>末尾ファイルの位置（ファイル名順、0始まり）。</summary>
        public int EndIndex
        {
            get
            {
                return StartIndex + Count - 1;
            }
        }
    }
}
