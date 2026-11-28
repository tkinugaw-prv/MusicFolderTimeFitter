namespace MusicFolderTimeFitter.Models
{
    /// <summary>
    /// 一部の行で再生対象になっている1曲を表すレコード（行を開いたときの曲の一覧に使う）。
    /// </summary>
    /// <param name="TrackNumber">トラックの番号（フォルダー内のファイル名順の位置、1始まり）。</param>
    /// <param name="Title">曲名（曲名タグがなければファイル名）。</param>
    /// <param name="Duration">再生時間。</param>
    public sealed record PartialTrack(int TrackNumber, string Title, TimeSpan Duration)
    {
        /// <summary>トラックの番号の表示用文字列（例: "Tr.5"）。</summary>
        public string TrackText
        {
            get
            {
                return $"Tr.{TrackNumber}";
            }
        }

        /// <summary>再生時間の表示用文字列（1時間未満は m:ss、以上は h:mm:ss）。</summary>
        public string DurationText
        {
            get
            {
                if (Duration.TotalHours >= 1)
                {
                    return $"{(int)Duration.TotalHours}:{Duration.Minutes:00}:{Duration.Seconds:00}";
                }

                return $"{Duration.Minutes}:{Duration.Seconds:00}";
            }
        }
    }
}
