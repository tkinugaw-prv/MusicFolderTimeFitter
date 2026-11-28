using System.Diagnostics;
using System.IO;

namespace MusicFolderTimeFitter.Services
{
    /// <summary>
    /// AIMP 実行ファイルへの引数渡しによるプロセス起動で再生を委ねるクラス。
    /// AIMP の外部制御 SDK/DLL は使用しない。
    /// </summary>
    public sealed class AimpLauncher : IAimpLauncher
    {
        /// <inheritdoc />
        public bool CanLaunch(string? aimpExecutablePath)
        {
            return !string.IsNullOrWhiteSpace(aimpExecutablePath) && File.Exists(aimpExecutablePath);
        }

        /// <inheritdoc />
        public void Launch(string aimpExecutablePath, string folderPath)
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = aimpExecutablePath,
                Arguments = $"\"{folderPath}\"",
                UseShellExecute = false,
            };

            using (Process.Start(startInfo))
            {
                // 起動のみ行い、プロセスの終了は待たない
            }
        }

        /// <inheritdoc />
        public void LaunchFiles(string aimpExecutablePath, IReadOnlyList<string> filePaths)
        {
            int length = EstimateCommandLineLength(aimpExecutablePath, filePaths);

            if (length > Const.MAX_COMMAND_LINE_LENGTH)
            {
                throw new InvalidOperationException(
                    $"渡すファイルのパスが長すぎます（{length:N0} 文字、上限 {Const.MAX_COMMAND_LINE_LENGTH:N0} 文字）。");
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = aimpExecutablePath,
                UseShellExecute = false,
            };

            // ArgumentList は空白や記号を含むパスも1引数として正しく引用する
            foreach (string filePath in filePaths)
            {
                startInfo.ArgumentList.Add(filePath);
            }

            using (Process.Start(startInfo))
            {
                // 起動のみ行い、プロセスの終了は待たない
            }
        }

        /// <summary>
        /// プロセス起動時のコマンドラインの長さを見積もる（実行ファイルと各引数を引用符で囲み、空白で区切る前提）。
        /// </summary>
        /// <param name="aimpExecutablePath">AIMP 実行ファイルのパス。</param>
        /// <param name="filePaths">引数として渡すファイルの絶対パス。</param>
        /// <returns>コマンドラインの長さ（文字数）。</returns>
        public static int EstimateCommandLineLength(string aimpExecutablePath, IReadOnlyList<string> filePaths)
        {
            // 引用符 2 文字 + 区切りの空白 1 文字を各要素に加える
            return aimpExecutablePath.Length + 2 + filePaths.Sum(p => p.Length + 3);
        }
    }
}
