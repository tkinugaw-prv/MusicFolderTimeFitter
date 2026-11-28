using MusicFolderTimeFitter.Models;

namespace MusicFolderTimeFitter.Services
{
    /// <summary>
    /// フォルダー直下のファイル（ファイル名順）を作品に区切るクラス。
    /// 隣り合う2曲の間で、作曲者・番号の有無・番号の増加・接頭辞を比べて区切る。
    /// 誤って分割するよりは分割しない側に倒す。
    /// </summary>
    public static class WorkSplitter
    {
        /// <summary>
        /// ファイルの一覧を作品に区切る。
        /// </summary>
        /// <param name="files">フォルダー直下のファイル情報（ファイル名順）。1件以上であること。</param>
        /// <param name="hasNoSplitFile">フォルダーに <c>.nosplit</c> があれば true。</param>
        /// <returns>区切りの結果。</returns>
        public static WorkSplitResult Split(IReadOnlyList<MusicFileInfo> files, bool hasNoSplitFile)
        {
            if (files.Count == 0)
            {
                throw new ArgumentException("ファイルが1件以上必要です。", nameof(files));
            }

            IReadOnlyList<MusicWork> wholeFolder = [CreateWork(files, 0, files.Count)];

            if (hasNoSplitFile)
            {
                return new WorkSplitResult
                {
                    Works = wholeFolder,
                    CandidateWorks = wholeFolder,
                    Status = WorkSplitStatus.NoSplitFile,
                };
            }

            MovementNumber?[] numbers = files
                .Select(f => MovementNumberParser.TryParse(f.Title, out MovementNumber? n) ? n : null)
                .ToArray();

            List<MusicWork> candidates = SplitByBoundaries(files, numbers);

            if (candidates.Count == 1)
            {
                return new WorkSplitResult
                {
                    Works = candidates,
                    CandidateWorks = candidates,
                    Status = WorkSplitStatus.SingleWork,
                };
            }

            // 番号付きの作品はすべて番号1から始まること（枝番は問わない）。満たさなければ分割しない
            bool allStartFromOne = candidates
                .Select(w => numbers[w.StartIndex])
                .All(n => n == null || n.Number == 1);

            if (!allStartFromOne)
            {
                return new WorkSplitResult
                {
                    Works = wholeFolder,
                    CandidateWorks = candidates,
                    Status = WorkSplitStatus.NotStartingFromOne,
                };
            }

            return new WorkSplitResult
            {
                Works = candidates,
                CandidateWorks = candidates,
                Status = WorkSplitStatus.Split,
            };
        }

        /// <summary>
        /// 区切る条件だけでファイルの一覧を作品に分ける。
        /// </summary>
        /// <param name="files">ファイル情報（ファイル名順）。</param>
        /// <param name="numbers">各ファイルの楽章番号（番号なしは null）。</param>
        /// <returns>作品の一覧。</returns>
        private static List<MusicWork> SplitByBoundaries(IReadOnlyList<MusicFileInfo> files, MovementNumber?[] numbers)
        {
            var works = new List<MusicWork>();
            int workStart = 0;

            // 作曲者が空の曲は比較から外すため、作品内で最後に現れた空でない作曲者と比べる
            string? workComposer = NormalizeComposer(files[0].Composer);

            for (int i = 1; i < files.Count; i++)
            {
                string? composer = NormalizeComposer(files[i].Composer);

                if (IsBoundary(workComposer, composer, numbers[i - 1], numbers[i]))
                {
                    works.Add(CreateWork(files, workStart, i - workStart));
                    workStart = i;
                    workComposer = composer;
                }
                else if (composer != null)
                {
                    workComposer = composer;
                }
            }

            works.Add(CreateWork(files, workStart, files.Count - workStart));
            return works;
        }

        /// <summary>
        /// 隣り合う2曲の間が作品の区切りかを判定する。
        /// </summary>
        /// <param name="workComposer">現在の作品の作曲者（空なら null）。</param>
        /// <param name="composer">後ろの曲の作曲者（空なら null）。</param>
        /// <param name="previous">前の曲の楽章番号（番号なしは null）。</param>
        /// <param name="current">後ろの曲の楽章番号（番号なしは null）。</param>
        /// <returns>区切りであれば true。</returns>
        private static bool IsBoundary(
            string? workComposer,
            string? composer,
            MovementNumber? previous,
            MovementNumber? current)
        {
            if (workComposer != null && composer != null && !string.Equals(workComposer, composer, StringComparison.Ordinal))
            {
                return true;
            }

            if ((previous == null) != (current == null))
            {
                return true;
            }

            if (previous == null || current == null)
            {
                // 両方とも番号なし: 作曲者が同じなら同じ作品とみなす
                return false;
            }

            if (!current.IsGreaterThan(previous))
            {
                return true;
            }

            // 接頭辞は大文字小文字の表記ゆれ（例: "E flat" と "E Flat"）を無視して比べる
            return !string.Equals(previous.Prefix, current.Prefix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 作曲者を比較用に正規化する（前後の空白を除去し、空なら null）。
        /// </summary>
        /// <param name="composer">作曲者タグの値。</param>
        /// <returns>正規化した作曲者。空なら null。</returns>
        private static string? NormalizeComposer(string? composer)
        {
            if (string.IsNullOrWhiteSpace(composer))
            {
                return null;
            }

            return composer.Trim();
        }

        /// <summary>
        /// 指定範囲のファイルから作品を作る。
        /// </summary>
        /// <param name="files">ファイル情報（ファイル名順）。</param>
        /// <param name="startIndex">先頭ファイルの位置（0始まり）。</param>
        /// <param name="count">ファイル数。</param>
        /// <returns>作品。</returns>
        private static MusicWork CreateWork(IReadOnlyList<MusicFileInfo> files, int startIndex, int count)
        {
            TimeSpan duration = TimeSpan.Zero;

            for (int i = startIndex; i < startIndex + count; i++)
            {
                duration += files[i].Duration;
            }

            return new MusicWork(startIndex, count, duration);
        }
    }
}
