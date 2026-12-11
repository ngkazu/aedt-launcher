# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## アプリアイコンがさみしい (#10)

- 内容: アプリアイコンの見た目が寂しい印象になっている。
- 原因: `aedt-launcher.csproj` で `ApplicationIcon` を指定していないため、デフォルトアイコンが使われている。
- 作り方:
  1. 256×256px 以上の透過PNGを作成する（Inkscape / GIMP / Figma などで作成）。
  2. `magick input.png -define icon:auto-resize=256,48,32,24,16 app.ico` で複数サイズの ICO に変換し、`Images\` に置く。
  3. csproj に `<ApplicationIcon>Images\app.ico</ApplicationIcon>` を追加する。
- 補足: 具体的なデザイン方針は未定。
- 対応: 既存の `Images\aedt_launcher.ico` を `ApplicationIcon` とウィンドウアイコン（MainWindow / AboutWindow）に設定。
- 終了フラグ: [x]

## 展開先の上書き確認がなく、展開後のフィードバックもない (#18)

- 場所: `FileClass.cs` の `ExtractSAversion`、`MainWindow.xaml.cs` の `button_Extract_Click`
- 内容:
  - 展開先は元ファイルと同じフォルダで、既存のファイル・フォルダがあっても確認せず上書きする。
  - 展開が成功したか、どこに展開されたかが画面に表示されない。
  - Extract ボタンは押すたびに展開を実行する。
- 対応案: 展開先が既に存在する場合は確認する。展開完了後にパスを表示し、展開済みならボタンを無効にする。
- 終了フラグ: [ ]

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
