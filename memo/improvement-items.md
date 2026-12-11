# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## GUI のデザイン改善 (検討事項)

- 場所: `MainWindow.xaml`
- 内容:
  - 「Version」が 2 行あり、ファイルのバージョン（左の入力欄）と起動するバージョン（右のプルダウン）の区別がつきにくい。
  - Type と Version の入力欄は読み取り専用なのに、白背景のため編集できそうに見える。
  - タイトルバーのロゴ（`Images/title.png`）が見えず、メニューと「-」「X」の間が空白に見える。
  - Extract ボタンは Icepak Packfile のときしか使えず、ほとんどの場合は無効のまま常に表示される。
  - 各要素を座標（Margin）で固定しているため、DPI 倍率が変わるとずれやすい。
- 対応案:
  - 左の入力欄は「File Version:」、右のプルダウンは「Launch:」などにラベルを分ける。
  - 読み取り専用の入力欄は薄いグレーの背景にする。
  - ロゴの表示を確認し、必要なら差し替えるか、空白の扱いを決める。
- 終了フラグ: [ ]

## Classic Icepak プロジェクトフォルダの D&D 時に、ソリューションIDから tzr を作成する (#48)

- 場所: Icepak プロジェクトフォルダの D&D 処理（現在は Icepak の起動のみ）
- 内容: ソリューションIDを選択して tzr ファイル（実体は tgz）を作成する。
  - 通常の tzr の構成: `model` / `problem` / `job` / `image.ppm`（あれば）/ `materials_from_libraries`（あれば）/ `*.bool`（あれば）/ `*.info`（あれば）
  - ソリューションID（結果ファイル群）があると `<ソリューションID>.model` と `<ソリューションID>.problem` が存在する。
- 対応案: 選択したソリューションIDの `<ID>.model` / `<ID>.problem` を `model` / `problem` に名前を変更して tzr を作成する（元ファイルは変更しない）。
- テストデータ: `aedt-launcher.Tests/TestData/icepak-multi-projects/`、`icepak-pcb/`
- 終了フラグ: [ ]

## メインウィンドウの自作クロームをやめ、標準タイトルバー＋Grid レイアウトに変更 (#50)

- 場所: `MainWindow.xaml`、`MainWindow.xaml.cs`
- Issue: https://github.com/ngkazu/aedt-launcher/issues/50
- 現状の問題:
  - `WindowStyle="None"` で標準タイトルバーを捨て、タイトル画像（`Images/title.png`）、「X」「-」ボタン、`DragMove()` による移動を自前実装している。Alt+F4、タスクバーのサムネイル、DPI・テーマ追従などの標準動作と食い違う。
  - `File` / `Help` メニューがタイトルバー領域に埋め込まれている。`Quit` は「X」ボタンおよび `Ctrl+Q` と重複している。
  - `Height="153" Width="543"`、`ResizeMode="NoResize"`、各要素の `Margin` による絶対配置のため、フォントサイズや DPI 変更でずれやすく、要素追加も困難。
  - `appIcon`（`Images/032.ico`）が `Window.Icon` と同じアイコンを表示している。
  - `AllowDrop` は `Window_Loaded` で設定しているが、ドロップ処理は XAML で登録している。
- 方針（案A）:
  - 標準タイトルバー（`WindowStyle` 既定値）に戻す。
  - タイトル画像、「X」「-」ボタン、`titleBar` と `DragMove` 関連コードを削除する。
  - `Grid` の行・列でレイアウトし、固定の `Margin`・`Height`・`Width` を減らす。`SizeToContent` の利用を検討する。
  - 終了は標準の方法（「X」ボタンと Alt+F4）に任せ、`Ctrl+Q` は廃止する。
  - `appIcon` は削除する。
  - `AllowDrop` の設定は XAML 側に寄せる。
- 仕様（決定事項）:
  - メニュー（File / Help）は削除する。終了は「X」ボタン（標準タイトルバー）と Alt+F4 で行う（Ctrl+Q は使わない）。
  - About は下部ステータスバー右端の歯車アイコンのメニューから開く（F1 でも開ける）。
  - ウィンドウの最小化は有効にし、最大化は無効にする（`ResizeMode="CanMinimize"`）。
  - ウィンドウサイズは固定とし、基準は現状の `Width="543" Height="153"` とする。
- 未決事項:
  - 標準タイトルバーの分だけ高さが変わるため、基準サイズからの調整が必要なら後で検討する。
  - 決定: About の配置はステータスバーの歯車メニューに統一する（右クリックのシステムメニューや「?」ボタンは採用しない）。
- 検証（実装時）:
  - 起動、ファイルのドラッグ＆ドロップ、Extract / Launch の動作。
  - DPI 100%・150% での表示。
  - `Alt+F4` による終了。
  - 最小化ボタンが動作し、最大化ボタンが無効であること。
  - About アイコンから About ウィンドウが開くこと。
- 実装状況: 実装済み（コミット `4ff49ce`）。その後、ステータスバー化・歯車メニュー・Type 欄の幅調整を追加（未コミット）。
- 補足: 標準タイトルバー・Grid レイアウトは `4ff49ce` で反映済み。ステータスバーと歯車メニューは `MainWindow.xaml` の DockPanel 内に配置。
- 終了フラグ: [ ]

## ライト / ダークモード対応の検討

- 場所: `App.xaml`（テーマ設定）、`MainWindow.xaml`、`AboutWindow.xaml`（色の指定）
- 現状:
  - 色を直接指定している要素（白背景の入力欄など）があり、テーマを切り替えると一部だけ見た目が合わなくなる可能性がある。
  - テーマの設定は行っていない。
- 標準機能で可能か:
  - .NET 10 の WPF には `ThemeMode` がある（`PresentationFramework.dll` の参照アセンブリで確認）。
  - 設定値は `System`（Windows の設定に従う）、`Light`、`Dark`、`None`。
  - 標準コントロールの配色はテーマに合わせて変わるが、固定色を指定した要素は変わらない。
- 方針案:
  - `App.xaml` の `Application` に `ThemeMode="System"` を設定する（実装済み）。
  - 固定色の要素は、テーマに応じて変わるブラシ（`DynamicResource` の `SystemColors` など）に置き換える（About ウィンドウは実装済み）。
  - アプリ内でライト / ダークを切り替える（実装済み）。`Application.Current.ThemeMode` をコードで変更する。
- 決定事項:
  - 切り替え方法は、ステータスバー右端の歯車メニュー（System / Light / Dark）とする。
  - ダークモードでも青のアクセント（About の GitHub ボタンと矢印）は維持する。
- 未決事項:
  - メインウィンドウの固定色の見直しをどこまで行うか（現状はメインウィンドウの入力欄などの確認が残っている）。
- 検証（実装時）:
  - ライト・ダーク両方で、文字・入力欄・ボタンの見た目とコントラストを確認する。
  - Windows の設定を切り替えたときに、アプリが追従することを確認する。
- 実装状況: 一部実装済み（未コミット）。About の配色とアプリ内テーマ切り替えは実装済み。メインウィンドウの配色確認は未実施。
- 終了フラグ: [ ]
