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
  - `Ctrl+Q` による終了は維持する。
  - `appIcon` は削除する。
  - `AllowDrop` の設定は XAML 側に寄せる。
- 未決事項:
  - `ResizeMode="NoResize"` を維持するか。
  - メニュー（File / Help）を残すか。残す場合は標準位置に置くか。About だけ残すか。
- 検証（実装時）:
  - 起動、ファイルのドラッグ＆ドロップ、Extract / Launch の動作。
  - DPI 100%・150% での表示。
  - `Ctrl+Q` と Alt+F4 による終了。
- 実装状況: 未着手（未決事項の決定後に着手）。
- 終了フラグ: [ ]
