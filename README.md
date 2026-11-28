# 音楽フォルダー時間フィッター（Music Folder Time Fitter）

日本語 | [English](README.en.md)

指定したルートフォルダー配下の音楽ファイル（FLAC / M4A）をフォルダー単位で再生時間集計し、
「所要時間」または「目標時刻」に収まるフォルダーだけを一覧表示する Windows デスクトップアプリです。
一覧の各行から AIMP（ポータブル版）へフォルダーを渡して再生できます。

仕様・デザインの詳細は [docs/](docs/) 配下を参照してください。

## 技術スタック

| 項目 | 内容 |
|---|---|
| フレームワーク | .NET 10 / WPF (`net10.0-windows`) |
| タグ読み取り | [TagLibSharp](https://github.com/mono/taglib-sharp)（LGPL v2.1） |
| MVVM | CommunityToolkit.Mvvm |
| テスト | xUnit + coverlet（カバレッジ） + ReportGenerator |

## ビルド・実行

```powershell
# ビルド
dotnet build

# 実行
dotnet run --project src/MusicFolderTimeFitter
```

### 配布用 exe の作成（dotnet publish）

publish プロファイル（[src/MusicFolderTimeFitter/Properties/PublishProfiles/](src/MusicFolderTimeFitter/Properties/PublishProfiles/)）で
単一 exe を生成できます。2 種類の構成があります。

| プロファイル | 形態 | サイズ目安 | 実行要件 |
|---|---|---|---|
| `win-x64-self-contained` | 自己完結型（ランタイム同梱） | 約 70〜80MB | なし（Windows x64） |
| `win-x64-framework-dependent` | フレームワーク依存型 | 数 MB | .NET 10 デスクトップランタイム |

```powershell
# 自己完結型（配布のメイン）
dotnet publish src/MusicFolderTimeFitter -p:PublishProfile=win-x64-self-contained

# フレームワーク依存型（軽量版）
dotnet publish src/MusicFolderTimeFitter -p:PublishProfile=win-x64-framework-dependent
```

出力先はそれぞれ `src/MusicFolderTimeFitter/bin/publish/<プロファイル名>/MusicFolderTimeFitter.exe` です。

### リリース手順（GitHub Release）

`v` で始まるタグを push すると、[release ワークフロー](.github/workflows/release.yml)が
テスト → 両構成の publish → GitHub Release 作成を自動実行します。
Release には exe 2 種類に加えて `LICENSE.txt` と
[`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) が添付されます。
バージョンはタグ名から設定されます（例: `v1.2.3` → `1.2.3`）。
タグは `main` の最新コミットから切ります（「ブランチ運用と保護設定」を参照）。

```powershell
git tag v1.0.0
git push origin v1.0.0
```

### 使い方

1. 「参照...」でルートフォルダー（音楽ライブラリ）を選択する。
2. 時間指定モードを選ぶ:
   - **所要時間**: 今から聴ける時間を分単位で入力（例: 90）
   - **目標時刻**: 聴き終えたい時刻を `HH:mm` で入力（例: 18:30）。`1030` や `730` のようにコロンを省略した入力も自動補完される。過去時刻はエラー。
3. 「スキャン開始」でフォルダー単位（直下ファイルのみ、サブフォルダーは独立単位）の合計時間を集計し、
   残り時間以下のフォルダーだけを一覧表示する。
4. 一覧上部の「絞り込み」欄にフリーワードを入力すると、フォルダー名・作曲者・アーティスト・
   アルバムアーティストのいずれかに部分一致する行だけに絞り込める（スペース区切りで AND 検索、
   大文字小文字・全角半角は区別しない。Esc または ✕ ボタンでクリア）。アルバム・年は年号の数字が
   誤ヒットしやすいため検索対象外。
5. 「一部の曲も含める」にチェックを入れると、全体は残り時間に収まらないフォルダーでも、
   収まる作品（交響曲と併録の序曲など）だけの行を `[一部]` 付きで表示する（詳細は下記「併録曲（一部の曲）の扱い」）。
   チェックの状態は保存され、次回起動時に復元される。
6. 行の ▶ ボタンまたはダブルクリックで AIMP に渡して再生する（一部の行は対象のファイルだけを渡す）。
7. AIMP 実行ファイルのパスはタイトルバー右の「設定」から変更できる
   （デフォルト: `D:\AIMP\AIMP.exe`。設定は `%APPDATA%\MusicFolderTimeFitter\settings.json` に永続化）。

ルートフォルダー・時間指定モード・所要時間・目標時刻は終了時に保存され、次回起動時に復元されます
（所要時間モードの場合、目標時刻欄は起動時の現在時刻 + 所要時間で再計算されます）。

### 集計・除外ルール

- タグが読めない／壊れたファイルを含むフォルダーは**フォルダーごと除外**（ステータスバーに除外件数を表示）。
- 対象ファイルが1つもない、または合計時間 0 のフォルダーは一覧対象外。
- タグ表示項目（作曲者・アーティスト・アルバム・アルバムアーティスト・年）の代表値は、
  **値なしを除外した最頻値**（同数タイは最小値、全ファイル値なしは `(不明)`）。

### 併録曲（一部の曲）の扱い

- フォルダー直下の曲（ファイル名順）を、曲名タグの楽章番号（`1. Allegro`、`II. Adagio`、`4-1. Presto`、
  `4: Finale` など）と作曲者で**作品**に区切る。番号が戻る・接頭辞が変わる・番号の有無が切り替わる・
  作曲者が変わるところが区切り。
- 一部の行は、残り時間に収まる作品の組み合わせのうち合計時間が最長のもの（飛び飛びも可）。
  合計が 3 分未満の組み合わせ（拍手の曲だけなど）は表示しない。
- 合計時間・余裕時間・作曲者などの代表値は、再生対象の曲だけで計算する。フリーワード絞り込みでは
  再生対象の曲名も検索対象になる。
- 一部の行の2行目には対象トラックの範囲と作品数・曲数（例: `Tr.5-6, 7-8, 9（3作品・5曲）`）を表示する。
  クリックすると行の下に再生対象の曲の一覧（トラック番号・曲名・再生時間）を開閉できる。
- 誤って分割されるフォルダー（変奏曲の主題に番号がない、オペラ・組曲など）には、`.nosplit` という名前の
  空ファイルを置くと分割しない。番号付きの作品のどれかが番号 1 から始まらない場合も、安全のためフォルダー全体を分割しない。
- 分割結果は確認用ツールでライブラリ全体について一覧にできる:

```powershell
dotnet run --project tools/WorkSplitReport -- "<ルートフォルダー>" reports/work_split_report.md
```

## ブランチ運用と保護設定

| ブランチ | 役割 |
|---|---|
| `develop` | 既定ブランチ。日常の開発と Dependabot PR の統合先 |
| `main` | リリース対象。`develop` からの PR のみで更新する |

機能追加・修正は `develop` に対して PR を出します。リリース時は `develop` → `main` の PR を
作成してマージし、`main` からリリースタグ（`v*`）を切ります。

両ブランチはリポジトリの ruleset（`dev-protection` / `main-protection`）で保護しています。
バイパスできるアクターは設定していません。

- **PR 経由のみ**（直接 push 不可）。単独開発のため必要な承認数は 0
- **[test ワークフロー](.github/workflows/test.yml)の成功が必須**。マージ前にベースブランチへの追従も必須
- **ブランチの削除と force push を禁止**

リリースタグは `tag-protection` ruleset で保護し、`refs/tags/v*` の削除・付け替え・force push を
禁止しています。[release ワークフロー](.github/workflows/release.yml)は `contents: write` を持つため、
タグの付け替えによって公開済み Release の内容が差し替わることを防ぐ目的です。

## テストとカバレッジレポート

テスト結果とカバレッジレポートは GitHub Actions（[test ワークフロー](.github/workflows/test.yml)）が
実行ごとに生成し、各 Run の **Artifacts**（`test-results` / `coverage-report`）として公開しています。
第三者はそこからテスト結果（TRX）・カバレッジ生データ（Cobertura XML）・HTML レポートを検証できます。

### ローカルでの再現手順

```powershell
# 1. テスト実行 + TRX ログ + カバレッジ収集（要 .NET 10 SDK 以降）
dotnet test --logger "trx;LogFileName=test-results.trx" --collect:"XPlat Code Coverage" --results-directory "reports/raw"

# 2. ReportGenerator のインストール（初回のみ）
dotnet tool install --global dotnet-reportgenerator-globaltool

# 3. HTML レポート生成（reports/ は git 管理外）
$cov = Get-ChildItem "reports/raw" -Recurse -Filter "coverage.cobertura.xml" | Select-Object -First 1
reportgenerator "-reports:$($cov.FullName)" "-targetdir:reports/coverage/html" "-reporttypes:Html;TextSummary"
```

### カバレッジ方針

単体テストの対象は**コアロジック**（スキャン・集計・代表値選定・残り時間算出・設定永続化）と、
ViewModel の入力状態の復元・保存ロジックです。View 層（Views / App）、
モーダルダイアログを伴う ViewModel の経路、外部プロセス・実音源依存部
（AimpLauncher / TagLibTagReader）は単体テスト対象外とし、手動の動作確認で検証します。
主要クラスのカバレッジ:

| クラス | ラインカバレッジ |
|---|---|
| RepresentativeValueSelector | 100% |
| AppSettings / MusicFileInfo / ScanProgress | 100% |
| RemainingTimeCalculator | 95.5% |
| MusicFolderScanner | 90.5% |
| JsonSettingsService | 82.8% |
| FolderScanResult | 77.7% |
| MainViewModel | 37.0% |

数値は計測時点のスナップショットです。最新の値は test ワークフローが生成する
`coverage-report` アーティファクトを参照してください。

### 依存関係の更新

NuGet パッケージと GitHub Actions のバージョン更新は Dependabot が毎週 PR にします
（[設定](.github/dependabot.yml)）。宛先は既定ブランチの `develop`。
minor / patch はまとめ、major は 1 件ずつ出します。

ワークフローの Action はコミット SHA で固定していますが、Dependabot は SHA と
末尾のバージョンコメントの両方を書き換えるため、固定方針は崩れません。

## 使用する環境変数

本アプリケーションで使用する環境変数はありません。

| 環境変数名 | 用途 | 既定値 |
|---|---|---|
| （なし） | — | — |

## ライセンス

本リポジトリは [MIT License](LICENSE) で公開しています。

配布する exe に含まれる第三者コンポーネントの著作権表示とライセンス全文は
[THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) にまとめています。
GitHub Release では exe と一緒に `LICENSE.txt` と `THIRD-PARTY-NOTICES.md` を配布しています。

### 依存ライブラリに関する留意点

タグ読み取りに使用している TagLibSharp は **LGPL v2.1** です。
単一 exe 配布は TagLibSharp のアセンブリを exe 内へバンドルする形態のため、
LGPL の条件には次のとおり対応しています。

- **ライセンス文書の同梱**: LGPL v2.1 の全文と著作権表示を収録した `THIRD-PARTY-NOTICES.md` を Release の資産として添付
- **差し替え可能性の確保**: 単一ファイル化しない構成で publish すれば `TagLibSharp.dll` が独立したファイルとして出力され、改変版に置き換えられます（手順は [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) を参照）

LGPL はライブラリを利用する側のライセンスを制約しないため、本体のソースコードは MIT のままです。
