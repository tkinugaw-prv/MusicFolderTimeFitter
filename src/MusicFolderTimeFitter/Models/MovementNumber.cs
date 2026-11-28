namespace MusicFolderTimeFitter.Models
{
    /// <summary>
    /// 曲名から読み取った楽章番号を表すレコード。
    /// </summary>
    /// <param name="Prefix">番号より前の部分（前後の空白を除去済み。なければ空文字列）。</param>
    /// <param name="Number">番号（ローマ数字はアラビア数字に変換済み）。</param>
    /// <param name="SubNumber">枝番（枝番がない場合は 0）。</param>
    public sealed record MovementNumber(string Prefix, int Number, int SubNumber)
    {
        /// <summary>
        /// (番号, 枝番) の組が、指定した直前の番号より大きいかを判定する。
        /// 組は番号、枝番の順に比べる。
        /// </summary>
        /// <param name="previous">直前の曲の番号。</param>
        /// <returns>大きければ true。</returns>
        public bool IsGreaterThan(MovementNumber previous)
        {
            if (Number != previous.Number)
            {
                return Number > previous.Number;
            }

            return SubNumber > previous.SubNumber;
        }
    }
}
