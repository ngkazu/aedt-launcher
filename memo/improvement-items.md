# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## リファクタリング (検討事項)

### FileClass / FileDetector / IcepakPackager の整理 (#94)

- 内容: バージョン解析の重複、`FileClass` の責務混在、環境変数の再走査、`GetSolutionIds` の複数回呼び出しなど。
- 終了フラグ: [ ]

### 細かい整理 (#95)

- 内容: `App.ListenForRequestsAsync` の空 catch、URL の二重定義、`GetTypeName` のまとめ、`FileVersion` の流用、未使用の using。
- 終了フラグ: [ ]

## 判定の見直し (検討事項)

### Icepak Packfile の判定を `.tzr` のみにする (#104)

- 場所: `FileDetector.DetectFile`（`.tzr` / `.tgz` の分岐）
- 内容: 現在は `.tgz` も `CheckSAversion` で判定され、`model` エントリがあれば Icepak Packfile になる。判定対象を `.tzr` のみにする。
- 対応案:
  - 拡張子の分岐を `.tzr` のみにし、`.tgz` は未判定（不明）にする。
  - 既存の `.tgz` 用テストを更新し、有効な `.tgz` が Packfile として判定されないことを確認するテストを追加する。
- 対象外: README / docs / バグ報告テンプレートの `.tgz` 記載（別途更新）。
- 注意: #65 の Unpack 対象に `.tgz` が含まれているため、あわせて見直しが必要。
- 終了フラグ: [ ]

## 機能追加 (検討事項)

### アプリ内でリリースノートを表示する (#105)

- 背景: main ブランチとリリース済みバージョンの間に差があり、今動いているバージョンで何が実装済みかを把握しにくい。リポジトリ直下に `RELEASE.md` / `RELEASE.ja.md`（タグ別・新しい順のリリースノート）は用意済みだが、GitHub 上でしか見られない。
- 対応案:
  - `RELEASE.md` / `RELEASE.ja.md` をビルド時にアプリへ埋め込む（`aedt-launcher.csproj` に `EmbeddedResource` として追加。ファイル自体はリポジトリ直下に置いたまま）。
  - 軽量な Markdown → `FlowDocument` 変換処理を実装する（見出し `#`/`##`/`###`、箇条書き `-`、インラインコード `` ` ``、リンク `[text](url)` のみ対応。外部 Markdown ライブラリは導入しない）。
  - `ReleaseNotesWindow` を新規作成し `RichTextBox` で表示（`AboutWindow` と同様のモーダルウィンドウ）。既定は英語表示、先頭行の `[日本語]` / `[English]` リンクのクリックでウィンドウ内の表示言語を切り替える（ブラウザは開かない）。外部リンク(`http`〜)は既存の `GitHubButton_Click` と同様にブラウザで開く。
  - `AboutWindow` に「Release Notes」ボタンを追加。
  - Markdown 変換処理のユニットテストを `aedt-launcher.Tests` に追加。
- 対象外: 新バージョン起動時の自動表示（設定の永続化の仕組みが無いため別タスク）。
- 補足: 実現した場合、`RELEASE.md` / `RELEASE.ja.md` は「ビルド入力の一部」になるため、リリース手順（`memo/github-workflow.md`）への追記が別途必要。
- 終了フラグ: [ ]

### 既存の Unpack ボタンで zip / 7z / tar.gz を展開できるようにする (#65)

- 場所: `FileClass.Unpack()`、`MainWindow`（Unpack ボタンの表示条件）
- 内容: 現在は SharpCompress を Tar / GZip（`.tzr` / `.tgz`）の読み書きにのみ使用している。他の対応形式も既存の Unpack ボタンから展開できるようにする。
- 対応案:
  - 対象形式は zip / 7z / tar.gz（tgz）。
  - 展開先はアーカイブと同じフォルダ（既存の Unpack と同じ）。
  - 既存ファイルの確認ダイアログやスキップは設けず、クリック数を増やさない。
  - Unpack ボタンの表示条件を対応形式に広げる。
- 対象外: `.aedtz` / `.siwz` の展開（別途検討）。rar は読み取りのみの対応のため対象外。
- 補足: SharpCompress の `ReaderFactory` / `ReaderOptions` で対応できる見込み（未検証）。
- 終了フラグ: [ ]


