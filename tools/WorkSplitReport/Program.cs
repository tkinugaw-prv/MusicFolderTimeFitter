using System.IO;
using System.Text;
using MusicFolderTimeFitter;
using MusicFolderTimeFitter.Models;
using MusicFolderTimeFitter.Services;

namespace WorkSplitReport
{
    /// <summary>
    /// ルートフォルダー配下の全フォルダーについて作品の区切りの結果を Markdown で出力する確認用ツール。
    /// 使い方: WorkSplitReport &lt;ルートフォルダー&gt; [出力ファイル] [--all]
    /// </summary>
    public static class Program
    {
        /// <summary>1作品だけのフォルダーも出力するオプション。</summary>
        private const string ALL_OPTION = "--all";

        /// <summary>出力ファイルのデフォルト名。</summary>
        private const string DEFAULT_OUTPUT_FILE_NAME = "work_split_report.md";

        /// <summary>
        /// 1フォルダー分の確認結果。
        /// </summary>
        /// <param name="RelativePath">ルートからの相対パス。</param>
        /// <param name="FileNames">ファイル名（ファイル名順）。</param>
        /// <param name="Files">ファイル情報（ファイル名順）。</param>
        /// <param name="Result">区切りの結果。</param>
        private sealed record FolderReport(
            string RelativePath,
            IReadOnlyList<string> FileNames,
            IReadOnlyList<MusicFileInfo> Files,
            WorkSplitResult Result);

        /// <summary>
        /// エントリーポイント。
        /// </summary>
        /// <param name="args">コマンドライン引数。</param>
        /// <returns>終了コード。</returns>
        public static int Main(string[] args)
        {
            bool includeAll = args.Contains(ALL_OPTION, StringComparer.OrdinalIgnoreCase);
            string[] positional = args.Where(a => !a.StartsWith("--", StringComparison.Ordinal)).ToArray();

            if (positional.Length == 0 || !Directory.Exists(positional[0]))
            {
                Console.Error.WriteLine("使い方: WorkSplitReport <ルートフォルダー> [出力ファイル] [--all]");
                return 1;
            }

            string rootPath = Path.GetFullPath(positional[0]);
            string outputPath = positional.Length >= 2 ? positional[1] : DEFAULT_OUTPUT_FILE_NAME;

            var reports = new List<FolderReport>();
            var failures = new List<string>();
            ITagReader tagReader = new TagLibTagReader();

            foreach (string directory in EnumerateDirectories(rootPath, failures))
            {
                FolderReport? report = BuildReport(rootPath, directory, tagReader, failures);

                if (report != null)
                {
                    reports.Add(report);
                }
            }

            string markdown = Render(rootPath, reports, failures, includeAll);
            File.WriteAllText(outputPath, markdown, new UTF8Encoding(false));

            Console.WriteLine($"{reports.Count} フォルダーを確認しました: {Path.GetFullPath(outputPath)}");
            return 0;
        }

        /// <summary>
        /// ルート含む全階層のフォルダーを列挙する（アクセス不可のフォルダーは飛ばして記録する）。
        /// </summary>
        /// <param name="rootPath">ルートフォルダー。</param>
        /// <param name="failures">失敗の記録先。</param>
        /// <returns>フォルダーの絶対パス（パス順）。</returns>
        private static List<string> EnumerateDirectories(string rootPath, List<string> failures)
        {
            var directories = new List<string>();
            var pending = new Stack<string>();
            pending.Push(rootPath);

            while (pending.Count > 0)
            {
                string current = pending.Pop();
                directories.Add(current);

                try
                {
                    foreach (string sub in Directory.EnumerateDirectories(current))
                    {
                        pending.Push(sub);
                    }
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
                {
                    failures.Add($"サブフォルダー列挙失敗: {current} - {ex.Message}");
                }
            }

            directories.Sort(StringComparer.OrdinalIgnoreCase);
            return directories;
        }

        /// <summary>
        /// 1フォルダー分の区切りの結果を作る。対象ファイルがない・読めない場合は null。
        /// </summary>
        /// <param name="rootPath">ルートフォルダー。</param>
        /// <param name="directory">対象フォルダー。</param>
        /// <param name="tagReader">タグリーダー。</param>
        /// <param name="failures">失敗の記録先。</param>
        /// <returns>確認結果。</returns>
        private static FolderReport? BuildReport(
            string rootPath,
            string directory,
            ITagReader tagReader,
            List<string> failures)
        {
            List<string> musicFiles;

            try
            {
                musicFiles = MusicFolderScanner.EnumerateMusicFiles(directory);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                failures.Add($"ファイル列挙失敗: {directory} - {ex.Message}");
                return null;
            }

            if (musicFiles.Count == 0)
            {
                return null;
            }

            var files = new List<MusicFileInfo>(musicFiles.Count);

            foreach (string musicFile in musicFiles)
            {
                try
                {
                    files.Add(tagReader.Read(musicFile));
                }
                catch (Exception ex)
                {
                    failures.Add($"タグ読取失敗: {musicFile} - {ex.Message}");
                    return null;
                }
            }

            bool hasNoSplitFile = File.Exists(Path.Combine(directory, Const.NO_SPLIT_FILE_NAME));
            WorkSplitResult result = WorkSplitter.Split(files, hasNoSplitFile);

            return new FolderReport(
                Path.GetRelativePath(rootPath, directory),
                musicFiles.Select(f => Path.GetFileName(f)).ToList(),
                files,
                result);
        }

        /// <summary>
        /// 確認結果を Markdown に整形する。
        /// </summary>
        /// <param name="rootPath">ルートフォルダー。</param>
        /// <param name="reports">確認結果。</param>
        /// <param name="failures">失敗の記録。</param>
        /// <param name="includeAll">1作品だけのフォルダーも出力するか。</param>
        /// <returns>Markdown 文字列。</returns>
        private static string Render(
            string rootPath,
            List<FolderReport> reports,
            List<string> failures,
            bool includeAll)
        {
            var builder = new StringBuilder();
            builder.AppendLine("# 作品の区切りの確認");
            builder.AppendLine();
            builder.AppendLine($"- ルート: `{rootPath}`");
            builder.AppendLine($"- 作成: {DateTime.Now:yyyy-MM-dd HH:mm}");
            builder.AppendLine();
            builder.AppendLine("| 結果 | フォルダー数 |");
            builder.AppendLine("|---|---:|");

            foreach (WorkSplitStatus status in Enum.GetValues<WorkSplitStatus>())
            {
                builder.AppendLine($"| {StatusLabel(status)} | {reports.Count(r => r.Result.Status == status)} |");
            }

            builder.AppendLine($"| 読み取り失敗 | {failures.Count} |");
            builder.AppendLine();
            builder.AppendLine("各表の「番号」列は `接頭辞 ‖ 番号-枝番`（番号なしは空）。「作品」列は作品の先頭の曲に付く。");
            builder.AppendLine();

            WorkSplitStatus[] sections = includeAll
                ? [WorkSplitStatus.Split, WorkSplitStatus.NotStartingFromOne, WorkSplitStatus.NoSplitFile, WorkSplitStatus.SingleWork]
                : [WorkSplitStatus.Split, WorkSplitStatus.NotStartingFromOne, WorkSplitStatus.NoSplitFile];

            foreach (WorkSplitStatus status in sections)
            {
                List<FolderReport> target = reports.Where(r => r.Result.Status == status).ToList();
                builder.AppendLine($"## {StatusLabel(status)}（{target.Count}）");
                builder.AppendLine();

                if (status == WorkSplitStatus.NotStartingFromOne)
                {
                    builder.AppendLine("分割しなかったフォルダー。表は区切る条件だけで分けた場合の作品。");
                    builder.AppendLine();
                }

                foreach (FolderReport report in target)
                {
                    RenderFolder(builder, report);
                }
            }

            if (failures.Count > 0)
            {
                builder.AppendLine($"## 読み取り失敗（{failures.Count}）");
                builder.AppendLine();

                foreach (string failure in failures)
                {
                    builder.AppendLine($"- {EscapeCell(failure)}");
                }

                builder.AppendLine();
            }

            return builder.ToString();
        }

        /// <summary>
        /// 1フォルダー分の表を出力する。
        /// </summary>
        /// <param name="builder">出力先。</param>
        /// <param name="report">確認結果。</param>
        private static void RenderFolder(StringBuilder builder, FolderReport report)
        {
            IReadOnlyList<MusicWork> works = report.Result.CandidateWorks;
            string durations = string.Join(" / ", works.Select(w => FormatDuration(w.Duration)));

            builder.AppendLine($"### {EscapeCell(report.RelativePath)}");
            builder.AppendLine();
            builder.AppendLine($"{works.Count} 作品: {durations}");
            builder.AppendLine();
            builder.AppendLine("| 作品 | Tr | 番号 | 作曲者 | 曲名 | ファイル名 | 時間 |");
            builder.AppendLine("|---:|---:|---|---|---|---|---:|");

            for (int workIndex = 0; workIndex < works.Count; workIndex++)
            {
                MusicWork work = works[workIndex];

                for (int i = work.StartIndex; i <= work.EndIndex; i++)
                {
                    MusicFileInfo file = report.Files[i];
                    string workLabel = i == work.StartIndex ? $"**{workIndex + 1}**" : string.Empty;
                    string number = MovementNumberParser.TryParse(file.Title, out MovementNumber? n) && n != null
                        ? (n.Prefix.Length > 0 ? $"{n.Prefix} ‖ " : string.Empty) + (n.SubNumber > 0 ? $"{n.Number}-{n.SubNumber}" : $"{n.Number}")
                        : string.Empty;

                    builder.AppendLine(
                        $"| {workLabel} | {i + 1} | {EscapeCell(number)} | {EscapeCell(file.Composer)} | " +
                        $"{EscapeCell(file.Title)} | {EscapeCell(report.FileNames[i])} | {FormatDuration(file.Duration)} |");
                }
            }

            builder.AppendLine();
        }

        /// <summary>
        /// 結果の種類の表示名を返す。
        /// </summary>
        /// <param name="status">結果の種類。</param>
        /// <returns>表示名。</returns>
        private static string StatusLabel(WorkSplitStatus status)
        {
            return status switch
            {
                WorkSplitStatus.Split => "分割",
                WorkSplitStatus.NotStartingFromOne => "番号1から始まらないため分割しない",
                WorkSplitStatus.NoSplitFile => ".nosplit",
                WorkSplitStatus.SingleWork => "1作品",
                _ => status.ToString(),
            };
        }

        /// <summary>
        /// Markdown の表のセルに入れられるよう文字列を整える。
        /// </summary>
        /// <param name="text">文字列。</param>
        /// <returns>整えた文字列。</returns>
        private static string EscapeCell(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
        }

        /// <summary>
        /// 時間量を (H:)mm:ss 形式に整形する。
        /// </summary>
        /// <param name="duration">時間量。</param>
        /// <returns>整形後の文字列。</returns>
        private static string FormatDuration(TimeSpan duration)
        {
            if (duration.TotalHours >= 1)
            {
                return $"{(int)duration.TotalHours}:{duration.Minutes:00}:{duration.Seconds:00}";
            }

            return $"{duration.Minutes:00}:{duration.Seconds:00}";
        }
    }
}
