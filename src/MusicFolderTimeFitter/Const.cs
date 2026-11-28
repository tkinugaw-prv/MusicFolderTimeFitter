namespace MusicFolderTimeFitter
{
    /// <summary>
    /// アプリケーション全体で使用する定数を定義するクラス。
    /// </summary>
    public static class Const
    {
        /// <summary>設定ファイルを格納するフォルダー名（%APPDATA% 配下）。</summary>
        public const string SETTINGS_FOLDER_NAME = "MusicFolderTimeFitter";

        /// <summary>設定ファイル名。</summary>
        public const string SETTINGS_FILE_NAME = "settings.json";

        /// <summary>AIMP 実行ファイルパスのデフォルト値。</summary>
        public const string DEFAULT_AIMP_EXECUTABLE_PATH = @"D:\AIMP\AIMP.exe";

        /// <summary>所要時間（分）のデフォルト値。</summary>
        public const int DEFAULT_DURATION_MINUTES = 90;

        /// <summary>目標時刻（HH:mm）のデフォルト値。</summary>
        public const string DEFAULT_TARGET_TIME = "18:30";

        /// <summary>タグ値が存在しない場合の表示文字列。</summary>
        public const string UNKNOWN_VALUE_DISPLAY = "(不明)";

        /// <summary>フォルダーに置くと作品の分割を行わない目印ファイルの名前。</summary>
        public const string NO_SPLIT_FILE_NAME = ".nosplit";

        /// <summary>一部の行のフォルダー名の後ろに付ける印。</summary>
        public const string PARTIAL_ROW_MARK = "[一部]";

        /// <summary>一部の行の説明で、作品同士を区切る文字。</summary>
        public const string PARTIAL_WORK_SEPARATOR = "／";

        /// <summary>一部の行として出す最短の合計時間（拍手・登場の曲だけの行を避けるため）。</summary>
        public static readonly TimeSpan PARTIAL_ROW_MIN_DURATION = TimeSpan.FromMinutes(3);

        /// <summary>AIMP に渡すコマンドラインの長さの上限（Windows の上限 32,767 文字に余裕を持たせた値）。</summary>
        public const int MAX_COMMAND_LINE_LENGTH = 32000;

        /// <summary>集計対象とする音楽ファイルの拡張子（小文字、ピリオド付き）。</summary>
        public static readonly IReadOnlySet<string> TARGET_EXTENSIONS =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".flac",
                ".m4a",
            };
    }
}
