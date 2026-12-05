---
name: myship
description: リリース前の定型ワークフロー。全テスト実行(カバレッジ確認) → リリースビルド → feature ブランチでコミット → プッシュ → develop 向け PR 作成を順に行う。「リリースして」「出荷」「テストしてコミット・プッシュ」などで使う。
---

リリース前チェックとコミット・プッシュを一気通貫で行う手順書。
**順序厳守**: テストかビルドが失敗したら、その時点で中断して失敗内容を報告し、コミット・プッシュには進まない。
パスはすべてリポジトリルート基準。

## 1. テスト実行 + カバレッジ確認

```powershell
dotnet test --logger "trx;LogFileName=test-results.trx" --collect:"XPlat Code Coverage" --results-directory "reports/raw"
```

- **テストが 1 件でも失敗したら即中断**。失敗したテスト名と出力を報告して終了。
- 全パスしたらカバレッジサマリーを生成して確認する（`reports/` は git 管理外。コミットしない）:

```powershell
# reportgenerator 未インストール時のみ（初回）
if (-not (Get-Command reportgenerator -ErrorAction SilentlyContinue)) { dotnet tool install --global dotnet-reportgenerator-globaltool }

$cov = Get-ChildItem "reports/raw" -Recurse -Filter "coverage.cobertura.xml" | Select-Object -First 1
reportgenerator "-reports:$($cov.FullName)" "-targetdir:reports/coverage/html" "-reporttypes:TextSummary"
```

- `reports/coverage/html/Summary.txt` を読んでカバレッジサマリーを把握しておく（コミットメッセージや報告に使う）。
- 公開向けのテスト結果・カバレッジレポートは GitHub Actions（test ワークフロー）がプッシュ後に
  Artifacts（`test-results` / `coverage-report`）として自動生成する。ローカル成果物のコミットは不要。

## 2. リリースビルド

```powershell
dotnet build -c Release
```

- 失敗したら中断（コミットしない）。エラー内容を報告して終了。
- 出力: `src\MusicFolderTimeFitter\bin\Release\net10.0-windows\MusicFolderTimeFitter.exe`

## 3. ブランチ準備

**develop / main へ直接 push しない。** 必ず feature ブランチを切って PR で develop に入れる。

1. `git fetch origin` で develop が origin/develop と同じ最新状態か確認する（遅れていれば `git pull --ff-only`。未コミットの変更が衝突しそうなら中断して報告）。
2. 現在のブランチが develop / main なら feature ブランチを作る（未コミットの変更はそのまま持ち越される）:

```powershell
git switch -c feature/<変更内容を表す短い英語のケバブケース>
```

- すでに feature ブランチ上なら、そのまま使う。

## 4. コミット

1. `git status` と `git diff` で変更内容を確認する。
2. 全変更をステージし、既存の規約に従ってコミットする:
   - 件名: 日本語で変更の要約（`git log --oneline` の既存スタイルに合わせる）
   - 本文: 箇条書きで変更点
   - 末尾: `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`

```powershell
$msg = @'
件名

- 変更点

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
'@
$msg | git commit -F -
```

## 5. プッシュ + PR

```powershell
git push -u origin <feature ブランチ>
gh pr create --base develop --head <feature ブランチ> --title "<件名>" --body $body
```

- リモートは origin（github.com/tkinugaw-prv/MusicFolderTimeFitter）、PR のベースは develop。
- PR 本文: 概要（箇条書き）と確認結果（テスト件数・カバレッジ・Release ビルド結果）。末尾に
  `🤖 Generated with [Claude Code](https://claude.com/claude-code)`。
- すでにそのブランチの PR があれば、プッシュするだけで新規作成はしない。
- PR の test ワークフロー（`pull_request` トリガー）が成功したことを確認する（`gh run list --branch <ブランチ>` → `gh run watch <id> --exit-status`）。
- 完了したらテスト件数・カバレッジ・コミットハッシュ・ブランチ・PR URL・CI 結果を報告する。
- **マージはしない**（ユーザーが行う）。

## Gotchas

- **`reports/` は git 管理外**（.gitignore 済み）— TRX にはローカルのユーザー名・マシン名が入るため絶対にコミットしない。
- **`dotnet test` は Debug 構成で走る** — Release ビルド（手順 2）とは別物。両方必要。
- **PowerShell で `git commit -F - @'...'@` と書くとヒアストリングがパス指定扱いになり失敗する** — 変数に入れてパイプで渡す（手順 4 の形）。
