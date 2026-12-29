# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## リファクタリング (検討事項)

### 作業手順

ブランチ作成、承認、PR、マージなどの共通手順は [github-workflow.md](github-workflow.md) に従う。

1. **着手順**
   - #111 → #112 → #94 → #95 の順に進める（移動のみの整理を先にし、ロジック変更は後にする）。
2. **単位**
   - 1 Issue = 1 ブランチ = 1 PR とする。ブランチ名は `refactor/<番号>-<内容>`。
   - 前の PR をマージしてから、最新の `main` で次のブランチを切る。
3. **着手前**
   - 変更内容を提示して承認を得る。
   - `dotnet test .\aedt-launcher.Tests\aedt-launcher.Tests.csproj` を実行し、変更前の結果を確認する。
4. **変更**
   - 挙動は変えない。挙動の変更が必要になった場合は、先に相談する。
   - ファイルの移動・分割とロジック変更は、同じコミットに混ぜない。
   - ファイルの移動は `git mv` を使う。
5. **検証**
   - Debug と Release をビルドし、警告が増えていないことを確認する。
   - テストを実行し、変更前と同じく成功することを確認する。
   - exe を起動し、変更範囲の画面操作を確認する。#111 / #112 では、ファイルのドロップ、Launch、履歴検索、圧縮、更新チェック、テーマ切替、Release Notes、About（アイコン表示を含む）を確認する。
6. **完了後**
   - PR に `Fixes #<番号>` を書く。
   - マージ後、`終了フラグ` の更新を確認する。

### FileClass / FileDetector / IcepakPackager の整理 (#94)

- 内容: バージョン解析の重複、`FileClass` の責務混在、環境変数の再走査、`GetSolutionIds` の複数回呼び出しなど。
- 追加案: `FileClass` の改名（例: `FileEntry`）と、`LaunchApplication` / 起動パス検証の別クラスへの分離。改名は影響範囲が広いため別コミットにする。
- 結果: 起動パス検証と起動処理は `Services/AppLauncher.cs` に分離した。改名は見送り。
- 終了フラグ: [x]

### 細かい整理 (#95)

- 内容: `App.ListenForRequestsAsync` の空 catch、URL の重複定義（`AboutWindow` / `UpdateChecker` / `ReleaseNotes.cs`）、`GetTypeName` のまとめ、`FileVersion` の流用、未使用の using。
- 結果: URL は `Services/ProjectLinks.cs` に集約し、エラー文は `ErrorMessage` に分けた。using の整理は `MainWindow*.cs` のみ。
- 終了フラグ: [x]

### MainWindow.xaml.cs を partial class で分割 (#111)

- 内容: 検索・履歴、圧縮パネル、更新チェック、設定メニューを `MainWindow.*.cs` に分ける。#92 の続き。
- 補足: メンバーの移動のみで、挙動と XAML は変えない。#94 / #95 のロジック変更とは分ける。
- 終了フラグ: [x]

### ソースファイルのフォルダ分け (#112)

- 内容: `Models/` `Detection/` `Packaging/` `Services/` `Views/` に分ける。名前空間は `aedt_launcher` のまま。
- 補足: #111 の後に、移動のみで実施する。XAML の画像パスを `/Images/...` に変え、`CONTRIBUTING.md` のファイル一覧も更新する。
- 終了フラグ: [x]

