using MusicFolderTimeFitter.Models;

namespace MusicFolderTimeFitter.Services
{
    /// <summary>
    /// 残り時間に収まる作品の組み合わせのうち、合計時間が最長のものを選ぶクラス。
    /// 同じ長さなら作品数が少ないもの、次にファイル名順で前のもの
    /// （選んだ作品の位置を昇順に並べたリストを前から比べて小さいもの）を選ぶ。
    /// 作品数が <see cref="EXHAUSTIVE_SEARCH_MAX_WORKS"/> 以下なら全組み合わせを再生時間そのままで比べ、
    /// それより多い場合は秒単位の動的計画法で選ぶ（再生時間は秒に切り上げ、残り時間は秒に切り捨てるため、
    /// 選んだ組み合わせは必ず残り時間に収まる）。
    /// </summary>
    public static class WorkCombinationSelector
    {
        /// <summary>全組み合わせを調べる最大の作品数（2^20 ≒ 100 万通り）。</summary>
        public const int EXHAUSTIVE_SEARCH_MAX_WORKS = 20;

        /// <summary>
        /// 残り時間に収まる作品の組み合わせのうち、合計時間が最長のものを選ぶ。
        /// </summary>
        /// <param name="works">作品の一覧（ファイル名順）。</param>
        /// <param name="limit">残り時間。</param>
        /// <returns>選んだ作品（ファイル名順）。収まる作品がなければ null。</returns>
        public static IReadOnlyList<MusicWork>? SelectLongest(IReadOnlyList<MusicWork> works, TimeSpan limit)
        {
            if (works.Count == 0 || limit <= TimeSpan.Zero)
            {
                return null;
            }

            List<int>? selected = works.Count <= EXHAUSTIVE_SEARCH_MAX_WORKS
                ? SelectExhaustive(works, limit)
                : SelectBySeconds(works, limit);

            if (selected == null)
            {
                return null;
            }

            return selected.Select(i => works[i]).ToList();
        }

        /// <summary>
        /// 全組み合わせを再生時間（Tick）そのままで比べて選ぶ。
        /// 作品を先頭から「含める」「含めない」の順に試すため、同じ長さ・同じ作品数の組み合わせは
        /// ファイル名順で前のものが先に見つかる。後から見つかったものは、より長いか作品数が少ない場合だけ採用する。
        /// </summary>
        /// <param name="works">作品の一覧（ファイル名順）。</param>
        /// <param name="limit">残り時間。</param>
        /// <returns>選んだ作品の位置（昇順）。収まる作品がなければ null。</returns>
        private static List<int>? SelectExhaustive(IReadOnlyList<MusicWork> works, TimeSpan limit)
        {
            long[] durations = works.Select(w => w.Duration.Ticks).ToArray();
            long[] suffixSums = new long[works.Count + 1];

            for (int i = works.Count - 1; i >= 0; i--)
            {
                suffixSums[i] = suffixSums[i + 1] + durations[i];
            }

            var current = new List<int>();
            List<int>? best = null;
            long bestDuration = 0;

            void Search(int index, long currentDuration)
            {
                if (index == works.Count)
                {
                    bool isBetter = current.Count > 0
                        && (best == null
                            || currentDuration > bestDuration
                            || (currentDuration == bestDuration && current.Count < best.Count));

                    if (isBetter)
                    {
                        best = new List<int>(current);
                        bestDuration = currentDuration;
                    }

                    return;
                }

                // 残りをすべて含めても最良に届かない場合は打ち切る
                if (best != null && currentDuration + suffixSums[index] < bestDuration)
                {
                    return;
                }

                long withCurrent = currentDuration + durations[index];

                if (withCurrent <= limit.Ticks)
                {
                    current.Add(index);
                    Search(index + 1, withCurrent);
                    current.RemoveAt(current.Count - 1);
                }

                Search(index + 1, currentDuration);
            }

            Search(0, 0);
            return best;
        }

        /// <summary>
        /// 秒単位の動的計画法で選ぶ。各作品の再生時間は秒に切り上げ、残り時間は秒に切り捨てる。
        /// 後ろの作品から「この位置以降の作品でちょうど s 秒にする最少の作品数」を求め、
        /// 最長の秒数・最少の作品数を決めた上で、先頭から含められる作品を含めていく（ファイル名順で前のものになる）。
        /// </summary>
        /// <param name="works">作品の一覧（ファイル名順）。</param>
        /// <param name="limit">残り時間。</param>
        /// <returns>選んだ作品の位置（昇順）。収まる作品がなければ null。</returns>
        private static List<int>? SelectBySeconds(IReadOnlyList<MusicWork> works, TimeSpan limit)
        {
            const ushort UNREACHABLE = ushort.MaxValue;

            int count = works.Count;
            int[] seconds = works
                .Select(w => (int)Math.Ceiling(w.Duration.TotalSeconds))
                .ToArray();
            long totalSeconds = seconds.Sum(s => (long)s);
            int limitSeconds = (int)Math.Min(Math.Floor(limit.TotalSeconds), totalSeconds);

            // minCounts[i, s]: 位置 i 以降の作品でちょうど s 秒にする最少の作品数
            var minCounts = new ushort[count + 1, limitSeconds + 1];

            for (int s = 1; s <= limitSeconds; s++)
            {
                minCounts[count, s] = UNREACHABLE;
            }

            for (int i = count - 1; i >= 0; i--)
            {
                for (int s = 0; s <= limitSeconds; s++)
                {
                    ushort without = minCounts[i + 1, s];
                    ushort with = UNREACHABLE;

                    if (s >= seconds[i] && minCounts[i + 1, s - seconds[i]] != UNREACHABLE)
                    {
                        with = (ushort)(minCounts[i + 1, s - seconds[i]] + 1);
                    }

                    minCounts[i, s] = Math.Min(without, with);
                }
            }

            int bestSeconds = -1;

            for (int s = limitSeconds; s >= 1; s--)
            {
                if (minCounts[0, s] != UNREACHABLE)
                {
                    bestSeconds = s;
                    break;
                }
            }

            if (bestSeconds < 0)
            {
                return null;
            }

            var selected = new List<int>();
            int remainingSeconds = bestSeconds;
            int remainingCount = minCounts[0, bestSeconds];

            for (int i = 0; i < count && remainingCount > 0; i++)
            {
                // 含めても残りで同じ作品数に届くなら含める（位置が前の作品を優先する）
                if (remainingSeconds >= seconds[i]
                    && minCounts[i + 1, remainingSeconds - seconds[i]] == remainingCount - 1)
                {
                    selected.Add(i);
                    remainingSeconds -= seconds[i];
                    remainingCount--;
                }
            }

            return selected;
        }
    }
}
