using System.IO;
using MusicFolderTimeFitter.Models;
using MusicFolderTimeFitter.Services;
using MusicFolderTimeFitter.ViewModels;

namespace MusicFolderTimeFitter.Tests
{
    /// <summary>
    /// <see cref="MainViewModel"/> の入力状態の復元・保存ロジックを検証するテストクラス。
    /// </summary>
    public sealed class MainViewModelTests
    {
        /// <summary>
        /// 設定をメモリ上に保持するテスト用の設定サービス。
        /// </summary>
        private sealed class FakeSettingsService : ISettingsService
        {
            /// <summary>保持している設定。</summary>
            private AppSettings _settings;

            /// <summary>
            /// コンストラクター。
            /// </summary>
            /// <param name="settings">初期状態の設定。null の場合はデフォルト値。</param>
            public FakeSettingsService(AppSettings? settings = null)
            {
                _settings = settings ?? new AppSettings();
            }

            /// <summary>最後に保存された設定。</summary>
            public AppSettings Saved
            {
                get
                {
                    return _settings;
                }
            }

            /// <inheritdoc />
            public AppSettings Load()
            {
                // 実サービスと同様、呼び出しごとに独立したインスタンスを返す
                return new AppSettings
                {
                    AimpExecutablePath = _settings.AimpExecutablePath,
                    LastRootFolderPath = _settings.LastRootFolderPath,
                    IsDurationMode = _settings.IsDurationMode,
                    DurationMinutes = _settings.DurationMinutes,
                    TargetTime = _settings.TargetTime,
                    IncludePartialWorks = _settings.IncludePartialWorks,
                };
            }

            /// <inheritdoc />
            public void Save(AppSettings settings)
            {
                _settings = settings;
            }
        }

        /// <summary>
        /// 指定したフォルダー一覧をスキャン結果として返すテスト用のフォルダースキャナー。
        /// </summary>
        private sealed class StubScanner : IMusicFolderScanner
        {
            /// <summary>スキャン結果として返すフォルダー一覧。</summary>
            private readonly IReadOnlyList<FolderScanResult> _folders;

            /// <summary>
            /// コンストラクター。
            /// </summary>
            /// <param name="folders">スキャン結果として返すフォルダー一覧。null の場合は空。</param>
            public StubScanner(IReadOnlyList<FolderScanResult>? folders = null)
            {
                _folders = folders ?? [];
            }

            /// <inheritdoc />
            public Task<FolderScanOutcome> ScanAsync(
                string rootPath,
                IProgress<ScanProgress>? progress,
                CancellationToken cancellationToken)
            {
                return Task.FromResult(new FolderScanOutcome(_folders.ToList(), _folders.Count, 0, []));
            }
        }

        /// <summary>
        /// 起動の可否を指定でき、渡された引数を記録するテスト用の AIMP ランチャー。
        /// </summary>
        private sealed class StubAimpLauncher : IAimpLauncher
        {
            /// <summary>起動可能とみなすか。</summary>
            public bool IsLaunchable { get; init; }

            /// <summary>フォルダー渡しで起動したフォルダーのパス。</summary>
            public List<string> LaunchedFolders { get; } = new();

            /// <summary>ファイル渡しで起動したファイルの一覧。</summary>
            public List<IReadOnlyList<string>> LaunchedFiles { get; } = new();

            /// <inheritdoc />
            public bool CanLaunch(string? aimpExecutablePath)
            {
                return IsLaunchable;
            }

            /// <inheritdoc />
            public void Launch(string aimpExecutablePath, string folderPath)
            {
                LaunchedFolders.Add(folderPath);
            }

            /// <inheritdoc />
            public void LaunchFiles(string aimpExecutablePath, IReadOnlyList<string> filePaths)
            {
                LaunchedFiles.Add(filePaths);
            }
        }

        /// <summary>現在時刻 14:00 固定で ViewModel を生成する。</summary>
        /// <param name="settingsService">使用する設定サービス。</param>
        /// <param name="scanner">使用するフォルダースキャナー。null の場合は空の結果を返すスタブ。</param>
        /// <returns>テスト用 ViewModel。</returns>
        /// <param name="aimpLauncher">使用する AIMP ランチャー。null の場合は起動不可のスタブ。</param>
        private static MainViewModel CreateViewModelAt1400(
            ISettingsService settingsService,
            IMusicFolderScanner? scanner = null,
            IAimpLauncher? aimpLauncher = null)
        {
            var timeProvider = new FixedTimeProvider(
                new DateTimeOffset(2026, 7, 12, 14, 0, 0, TimeSpan.Zero));

            return new MainViewModel(
                scanner ?? new StubScanner(),
                new RemainingTimeCalculator(timeProvider),
                settingsService,
                aimpLauncher ?? new StubAimpLauncher());
        }

        /// <summary>
        /// 設定が未保存の場合、時間指定入力がデフォルト値になることを検証する。
        /// </summary>
        [Fact]
        public void コンストラクター_設定なしはデフォルト値()
        {
            MainViewModel viewModel = CreateViewModelAt1400(new FakeSettingsService());

            Assert.True(viewModel.IsDurationMode);
            Assert.Equal(Const.DEFAULT_DURATION_MINUTES.ToString(), viewModel.DurationMinutesText);

            // 所要時間モードでは目標時刻欄は現在時刻 + 所要時間で上書きされる
            Assert.Equal("15:30", viewModel.TargetTimeText);
        }

        /// <summary>
        /// 目標時刻モードで保存された設定が、モード・時刻ともに復元されることを検証する。
        /// </summary>
        [Fact]
        public void コンストラクター_目標時刻モードの設定が復元される()
        {
            var settingsService = new FakeSettingsService(new AppSettings
            {
                IsDurationMode = false,
                DurationMinutes = 45,
                TargetTime = "19:45",
            });

            MainViewModel viewModel = CreateViewModelAt1400(settingsService);

            Assert.False(viewModel.IsDurationMode);
            Assert.True(viewModel.IsTargetTimeMode);
            Assert.Equal("45", viewModel.DurationMinutesText);
            Assert.Equal("19:45", viewModel.TargetTimeText);
        }

        /// <summary>
        /// 所要時間モードで保存された分数が復元されることを検証する。
        /// </summary>
        [Fact]
        public void コンストラクター_所要時間モードの分数が復元される()
        {
            var settingsService = new FakeSettingsService(new AppSettings
            {
                IsDurationMode = true,
                DurationMinutes = 30,
            });

            MainViewModel viewModel = CreateViewModelAt1400(settingsService);

            Assert.True(viewModel.IsDurationMode);
            Assert.Equal("30", viewModel.DurationMinutesText);
            Assert.Equal("14:30", viewModel.TargetTimeText);
        }

        /// <summary>
        /// 不正な値が保存されていた場合、デフォルト値にフォールバックすることを検証する。
        /// </summary>
        [Fact]
        public void コンストラクター_不正な保存値はデフォルトにフォールバック()
        {
            var settingsService = new FakeSettingsService(new AppSettings
            {
                IsDurationMode = false,
                DurationMinutes = 0,
                TargetTime = "not-a-time",
            });

            MainViewModel viewModel = CreateViewModelAt1400(settingsService);

            Assert.Equal(Const.DEFAULT_DURATION_MINUTES.ToString(), viewModel.DurationMinutesText);
            Assert.Equal(Const.DEFAULT_TARGET_TIME, viewModel.TargetTimeText);
        }

        /// <summary>
        /// 現在の入力内容が設定へ保存されることを検証する。
        /// </summary>
        [Fact]
        public void SaveInputSettings_現在の入力が保存される()
        {
            var settingsService = new FakeSettingsService();
            MainViewModel viewModel = CreateViewModelAt1400(settingsService);

            viewModel.RootFolderPath = @"D:\Music\Library";
            viewModel.IsDurationMode = false;
            viewModel.DurationMinutesText = "120";
            viewModel.TargetTimeText = "2015";

            viewModel.SaveInputSettings();

            Assert.Equal(@"D:\Music\Library", settingsService.Saved.LastRootFolderPath);
            Assert.False(settingsService.Saved.IsDurationMode);
            Assert.Equal(120, settingsService.Saved.DurationMinutes);

            // コロン省略入力は正規化して保存する
            Assert.Equal("20:15", settingsService.Saved.TargetTime);
        }

        /// <summary>
        /// パースできない入力は保存対象から除外され、前回の保存値が維持されることを検証する。
        /// </summary>
        [Fact]
        public void SaveInputSettings_不正な入力は前回値を維持する()
        {
            var settingsService = new FakeSettingsService(new AppSettings
            {
                DurationMinutes = 45,
                TargetTime = "19:45",
            });

            MainViewModel viewModel = CreateViewModelAt1400(settingsService);

            viewModel.DurationMinutesText = "abc";
            viewModel.TargetTimeText = "xx:yy";

            viewModel.SaveInputSettings();

            Assert.Equal(45, settingsService.Saved.DurationMinutes);
            Assert.Equal("19:45", settingsService.Saved.TargetTime);
        }

        /// <summary>
        /// 目標時刻モードのプロパティが所要時間モードと排他で連動することを検証する。
        /// </summary>
        [Fact]
        public void IsTargetTimeMode_IsDurationModeと排他で連動する()
        {
            MainViewModel viewModel = CreateViewModelAt1400(new FakeSettingsService());

            Assert.False(viewModel.IsTargetTimeMode);

            viewModel.IsTargetTimeMode = true;

            Assert.False(viewModel.IsDurationMode);

            viewModel.IsDurationMode = true;

            Assert.False(viewModel.IsTargetTimeMode);
        }

        /// <summary>
        /// 絞り込みテスト用のフォルダーを生成するヘルパー。
        /// </summary>
        /// <param name="relativePath">相対パス。</param>
        /// <param name="minutes">合計時間（分）。</param>
        /// <param name="composer">作曲者。</param>
        /// <param name="artist">アーティスト。</param>
        /// <returns>テスト用の集計結果。</returns>
        private static FolderScanResult CreateFolder(string relativePath, int minutes, string composer, string artist)
        {
            return new FolderScanResult
            {
                AbsolutePath = Path.Combine(@"D:\Music", relativePath),
                RelativePath = relativePath,
                TotalDuration = TimeSpan.FromMinutes(minutes),
                Composer = composer,
                Artist = artist,
                Album = "(不明)",
                AlbumArtist = "(不明)",
                Year = "(不明)",
            };
        }

        /// <summary>
        /// 3件のフォルダーを返すスキャナーで、所要時間 90 分のスキャンを実行済みの ViewModel を生成する。
        /// </summary>
        /// <returns>スキャン済みのテスト用 ViewModel。</returns>
        private static async Task<MainViewModel> CreateScannedViewModelAsync()
        {
            var scanner = new StubScanner(
            [
                CreateFolder("Goldberg", 50, "Bach", "Glenn Gould"),
                CreateFolder("Requiem", 60, "Mozart", "Karajan"),
                CreateFolder("Partitas", 70, "Bach", "Hilary Hahn"),
            ]);

            MainViewModel viewModel = CreateViewModelAt1400(new FakeSettingsService(), scanner);
            viewModel.RootFolderPath = Path.GetTempPath();
            viewModel.DurationMinutesText = "90";

            await viewModel.StartScanCommand.ExecuteAsync(null);

            return viewModel;
        }

        /// <summary>
        /// 絞り込みなしではスキャン該当の全件が合計時間降順で表示されることを検証する。
        /// </summary>
        [Fact]
        public async Task 絞り込みなしは全件表示()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();

            Assert.False(viewModel.IsFiltering);
            Assert.Equal(["Partitas", "Requiem", "Goldberg"], viewModel.Results.Select(r => r.RelativePath));
            Assert.Equal(3, viewModel.MatchedCount);
            Assert.Equal(3, viewModel.DisplayedCount);
        }

        /// <summary>
        /// 絞り込み文字列に一致する行だけが、並び順を保ったまま表示されることを検証する。
        /// </summary>
        [Fact]
        public async Task FilterText_一致する行だけが順序を保って表示される()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();

            viewModel.FilterText = "bach";

            Assert.True(viewModel.IsFiltering);
            Assert.Equal(["Partitas", "Goldberg"], viewModel.Results.Select(r => r.RelativePath));
            Assert.Equal(2, viewModel.DisplayedCount);
            Assert.Equal(3, viewModel.MatchedCount);
        }

        /// <summary>
        /// 複数語は AND 条件で絞り込まれることを検証する。
        /// </summary>
        [Fact]
        public async Task FilterText_複数語はAND条件()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();

            viewModel.FilterText = "Bach Gould";

            Assert.Equal(["Goldberg"], viewModel.Results.Select(r => r.RelativePath));
        }

        /// <summary>
        /// クリアコマンドで絞り込みが解除され全件表示に戻ることを検証する。
        /// </summary>
        [Fact]
        public async Task ClearFilterCommand_全件表示に戻る()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();
            viewModel.FilterText = "Mozart";

            viewModel.ClearFilterCommand.Execute(null);

            Assert.Equal(string.Empty, viewModel.FilterText);
            Assert.False(viewModel.IsFiltering);
            Assert.Equal(3, viewModel.Results.Count);
            Assert.Equal(3, viewModel.DisplayedCount);
        }

        /// <summary>
        /// 絞り込み文字列を入力したまま再スキャンしても、新しい結果に絞り込みが適用されることを検証する。
        /// </summary>
        [Fact]
        public async Task StartScan_絞り込みは再スキャン後も適用される()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();
            viewModel.FilterText = "Mozart";

            await viewModel.StartScanCommand.ExecuteAsync(null);

            Assert.Equal(["Requiem"], viewModel.Results.Select(r => r.RelativePath));
            Assert.Equal(1, viewModel.DisplayedCount);
        }

        /// <summary>
        /// 絞り込みで 0 件になった場合、空状態に絞り込み用のメッセージが表示されることを検証する。
        /// </summary>
        [Fact]
        public async Task EmptyStateText_絞り込みで0件なら専用メッセージ()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();

            viewModel.FilterText = "Beethoven";

            Assert.Empty(viewModel.Results);
            Assert.True(viewModel.IsEmptyStateVisible);
            Assert.Equal("絞り込み条件に一致するフォルダーがありません", viewModel.EmptyStateText);
        }

        /// <summary>
        /// 作曲者の選択肢が「すべて」+ 表示中の作曲者（重複なし）になることを検証する。
        /// </summary>
        [Fact]
        public async Task ComposerOptions_表示中の作曲者が重複なしで並ぶ()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();

            Assert.Equal([MainViewModel.ALL_COMPOSERS_LABEL, "Bach", "Mozart"], viewModel.ComposerOptions);
            Assert.Equal(MainViewModel.ALL_COMPOSERS_LABEL, viewModel.SelectedComposer);
        }

        /// <summary>
        /// 作曲者を選択すると、その作曲者の行だけが順序を保って表示されることを検証する。
        /// </summary>
        [Fact]
        public async Task SelectedComposer_選択した作曲者の行だけが表示される()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();

            viewModel.SelectedComposer = "Bach";

            Assert.True(viewModel.IsFiltering);
            Assert.Equal(["Partitas", "Goldberg"], viewModel.Results.Select(r => r.RelativePath));
            Assert.Equal(2, viewModel.DisplayedCount);

            // 作曲者を選んでも選択肢は変わらない（別の作曲者に切り替えられる）
            Assert.Equal([MainViewModel.ALL_COMPOSERS_LABEL, "Bach", "Mozart"], viewModel.ComposerOptions);
        }

        /// <summary>
        /// 作曲者とフリーワードが AND 条件で適用されることを検証する。
        /// </summary>
        [Fact]
        public async Task SelectedComposer_フリーワードとAND条件()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();

            viewModel.SelectedComposer = "Bach";
            viewModel.FilterText = "Hahn";

            Assert.Equal(["Partitas"], viewModel.Results.Select(r => r.RelativePath));
        }

        /// <summary>
        /// フリーワードで絞り込むと、作曲者の選択肢が表示中の作曲者だけに減ることを検証する。
        /// </summary>
        [Fact]
        public async Task ComposerOptions_フリーワードで選択肢が絞られる()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();

            viewModel.FilterText = "Karajan";

            Assert.Equal([MainViewModel.ALL_COMPOSERS_LABEL, "Mozart"], viewModel.ComposerOptions);
        }

        /// <summary>
        /// 選択中の作曲者がフリーワードで選択肢から消えたら「すべて」に戻ることを検証する。
        /// </summary>
        [Fact]
        public async Task SelectedComposer_選択肢から消えたらすべてに戻る()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();
            viewModel.SelectedComposer = "Bach";

            viewModel.FilterText = "Karajan";

            Assert.Equal(MainViewModel.ALL_COMPOSERS_LABEL, viewModel.SelectedComposer);
            Assert.Equal(["Requiem"], viewModel.Results.Select(r => r.RelativePath));
        }

        /// <summary>
        /// 選択中の作曲者が残る範囲でフリーワードを変えても、選択が維持されることを検証する。
        /// </summary>
        [Fact]
        public async Task SelectedComposer_選択肢に残っていれば維持される()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();
            viewModel.SelectedComposer = "Bach";

            viewModel.FilterText = "Gould";

            Assert.Equal("Bach", viewModel.SelectedComposer);
            Assert.Equal(["Goldberg"], viewModel.Results.Select(r => r.RelativePath));
        }

        /// <summary>
        /// クリアコマンドでフリーワードと作曲者の両方が解除されることを検証する。
        /// </summary>
        [Fact]
        public async Task ClearFilterCommand_作曲者も解除される()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();
            viewModel.SelectedComposer = "Mozart";
            viewModel.FilterText = "Req";

            viewModel.ClearFilterCommand.Execute(null);

            Assert.Equal(MainViewModel.ALL_COMPOSERS_LABEL, viewModel.SelectedComposer);
            Assert.False(viewModel.IsFiltering);
            Assert.Equal(3, viewModel.Results.Count);
        }

        /// <summary>
        /// 作曲者を選択したまま再スキャンしても、新しい結果に絞り込みが適用されることを検証する。
        /// </summary>
        [Fact]
        public async Task StartScan_作曲者の選択は再スキャン後も維持される()
        {
            MainViewModel viewModel = await CreateScannedViewModelAsync();
            viewModel.SelectedComposer = "Mozart";

            await viewModel.StartScanCommand.ExecuteAsync(null);

            Assert.Equal("Mozart", viewModel.SelectedComposer);
            Assert.Equal(["Requiem"], viewModel.Results.Select(r => r.RelativePath));
        }

        /// <summary>
        /// スキャン該当が 0 件の場合、空状態に従来のメッセージが表示されることを検証する。
        /// </summary>
        [Fact]
        public void EmptyStateText_該当0件なら従来のメッセージ()
        {
            MainViewModel viewModel = CreateViewModelAt1400(new FakeSettingsService());

            Assert.Equal("条件に一致するフォルダーがありません", viewModel.EmptyStateText);
        }

        /// <summary>
        /// 一部の行のテスト用に、交響曲（50 分）と序曲（10 分）からなる 60 分のフォルダーを作る。
        /// </summary>
        /// <returns>フォルダー全体の行。</returns>
        private static FolderScanResult CreateSymphonyWithOverture()
        {
            MusicFileInfo[] files =
            [
                new(TimeSpan.FromMinutes(20), "Beethoven", "Bohm", null, null, 0, "1. Allegro con brio"),
                new(TimeSpan.FromMinutes(15), "Beethoven", "Bohm", null, null, 0, "2. Marcia funebre"),
                new(TimeSpan.FromMinutes(5), "Beethoven", "Bohm", null, null, 0, "3. Scherzo"),
                new(TimeSpan.FromMinutes(10), "Beethoven", "Bohm", null, null, 0, "4. Finale"),
                new(TimeSpan.FromMinutes(10), "Beethoven", "Bohm", null, null, 0, "Overture Egmont"),
            ];

            string directory = @"D:\Music\Beethoven 3";
            string[] paths = Enumerable.Range(1, files.Length)
                .Select(i => Path.Combine(directory, $"{i:00}.flac"))
                .ToArray();

            return FolderResultBuilder.CreateWhole(@"D:\Music", directory, paths, files, hasNoSplitFile: false);
        }

        /// <summary>
        /// 一部の行のテスト用に、55 分のスキャンを実行済みの ViewModel を生成する。
        /// 対象は 40 分のフォルダー（全体が収まる）と、60 分の交響曲＋序曲のフォルダー（一部だけ収まる）。
        /// </summary>
        /// <param name="settingsService">使用する設定サービス。</param>
        /// <param name="aimpLauncher">使用する AIMP ランチャー。</param>
        /// <returns>スキャン済みのテスト用 ViewModel。</returns>
        private static async Task<MainViewModel> CreatePartialScannedViewModelAsync(
            FakeSettingsService settingsService,
            IAimpLauncher? aimpLauncher = null)
        {
            var scanner = new StubScanner(
            [
                CreateFolder("Goldberg", 40, "Bach", "Glenn Gould"),
                CreateSymphonyWithOverture(),
            ]);

            MainViewModel viewModel = CreateViewModelAt1400(settingsService, scanner, aimpLauncher);
            viewModel.RootFolderPath = Path.GetTempPath();
            viewModel.DurationMinutesText = "55";

            await viewModel.StartScanCommand.ExecuteAsync(null);

            return viewModel;
        }

        /// <summary>
        /// チェックがオフの一覧は、全体が収まるフォルダーだけ（現行と同じ）になることを検証する。
        /// </summary>
        [Fact]
        public async Task IncludePartialWorks_オフは全体の行だけ()
        {
            MainViewModel viewModel = await CreatePartialScannedViewModelAsync(new FakeSettingsService());

            Assert.False(viewModel.IncludePartialWorks);
            Assert.Equal(["Goldberg"], viewModel.Results.Select(r => r.RelativePath));
            Assert.Equal(1, viewModel.MatchedCount);
        }

        /// <summary>
        /// チェックをオンにすると、再スキャンなしで一部の行が合計時間順に加わり、該当件数に反映されることを検証する。
        /// </summary>
        [Fact]
        public async Task IncludePartialWorks_オンで一部の行が加わる()
        {
            MainViewModel viewModel = await CreatePartialScannedViewModelAsync(new FakeSettingsService());

            viewModel.IncludePartialWorks = true;

            Assert.Equal(["Beethoven 3", "Goldberg"], viewModel.Results.Select(r => r.RelativePath));
            Assert.Equal(2, viewModel.MatchedCount);

            FolderScanResult partial = viewModel.Results[0];
            Assert.True(partial.IsPartial);
            Assert.Equal("Beethoven 3 [一部]", partial.DisplayName);
            Assert.Equal(TimeSpan.FromMinutes(50), partial.TotalDuration);
            Assert.Equal(TimeSpan.FromMinutes(5), partial.Slack);
            Assert.Equal("Tr.1-4（1作品・4曲）", partial.PartialDescription);
            Assert.False(partial.IsExpanded);

            viewModel.IncludePartialWorks = false;

            Assert.Equal(["Goldberg"], viewModel.Results.Select(r => r.RelativePath));
            Assert.Equal(1, viewModel.MatchedCount);
        }

        /// <summary>
        /// チェックの切り替えがその時点で設定に保存されることを検証する。
        /// </summary>
        [Fact]
        public void IncludePartialWorks_切り替えで設定に保存される()
        {
            var settingsService = new FakeSettingsService();
            MainViewModel viewModel = CreateViewModelAt1400(settingsService);

            viewModel.IncludePartialWorks = true;
            Assert.True(settingsService.Saved.IncludePartialWorks);

            viewModel.IncludePartialWorks = false;
            Assert.False(settingsService.Saved.IncludePartialWorks);
        }

        /// <summary>
        /// 保存されたチェックの状態が起動時に復元されることを検証する。
        /// </summary>
        [Fact]
        public void IncludePartialWorks_設定から復元される()
        {
            var settingsService = new FakeSettingsService(new AppSettings { IncludePartialWorks = true });

            MainViewModel viewModel = CreateViewModelAt1400(settingsService);

            Assert.True(viewModel.IncludePartialWorks);
        }

        /// <summary>
        /// 絞り込みのクリアではチェックの状態が変わらないことを検証する。
        /// </summary>
        [Fact]
        public async Task ClearFilterCommand_チェックは変わらない()
        {
            var settingsService = new FakeSettingsService(new AppSettings { IncludePartialWorks = true });
            MainViewModel viewModel = await CreatePartialScannedViewModelAsync(settingsService);
            viewModel.FilterText = "bach";

            viewModel.ClearFilterCommand.Execute(null);

            Assert.True(viewModel.IncludePartialWorks);
            Assert.Equal(2, viewModel.Results.Count);
        }

        /// <summary>
        /// 一部の行は、再生対象の曲名でもフリーワード絞り込みに一致することを検証する。
        /// </summary>
        [Fact]
        public async Task FilterText_一部の行は再生対象の曲名に一致する()
        {
            var settingsService = new FakeSettingsService(new AppSettings { IncludePartialWorks = true });
            MainViewModel viewModel = await CreatePartialScannedViewModelAsync(settingsService);

            viewModel.FilterText = "funebre";
            Assert.Equal(["Beethoven 3"], viewModel.Results.Select(r => r.RelativePath));

            // 再生対象外の曲名（序曲）には一致しない
            viewModel.FilterText = "Egmont";
            Assert.Empty(viewModel.Results);
        }

        /// <summary>
        /// 一部の行の再生ではファイルの一覧を、全体の行の再生ではフォルダーを AIMP に渡すことを検証する。
        /// </summary>
        [Fact]
        public async Task PlayFolder_一部の行はファイルを渡す()
        {
            var launcher = new StubAimpLauncher { IsLaunchable = true };
            var settingsService = new FakeSettingsService(new AppSettings { IncludePartialWorks = true });
            MainViewModel viewModel = await CreatePartialScannedViewModelAsync(settingsService, launcher);

            viewModel.PlayFolderCommand.Execute(viewModel.Results[0]);
            viewModel.PlayFolderCommand.Execute(viewModel.Results[1]);

            IReadOnlyList<string> files = Assert.Single(launcher.LaunchedFiles);
            Assert.Equal(
                Enumerable.Range(1, 4).Select(i => Path.Combine(@"D:\Music\Beethoven 3", $"{i:00}.flac")),
                files);
            Assert.Equal([Path.Combine(@"D:\Music", "Goldberg")], launcher.LaunchedFolders);
        }
    }
}
