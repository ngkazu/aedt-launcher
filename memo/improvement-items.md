# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## GUI のデザイン改善 (検討事項)

- 場所: `MainWindow.xaml`

### Version の表示を分ける (#53)

- 内容: 「Version」が 2 行あり、ファイルのバージョン（左の入力欄）と起動するバージョン（右のプルダウン）の区別がつきにくい。
- 対応案: 左の入力欄は「File Version:」、右のプルダウンは「Launch:」などにラベルを分ける。
- 終了フラグ: [ ]

### 読み取り専用の入力欄の見た目 (#52)

- 内容: Type と Version の入力欄は読み取り専用なのに、白背景のため編集できそうに見える。
- 対応案: 読み取り専用の入力欄は薄いグレーの背景にする。
- 終了フラグ: [ ]

## Classic Icepak プロジェクトフォルダの D&D 時に、ソリューションIDから tzr を作成する (#48)

- 場所: Icepak プロジェクトフォルダの D&D 処理（現在は Icepak の起動のみ）
- 内容: ソリューションIDを選択して tzr ファイル（実体は tgz）を作成する。
  - 通常の tzr の構成: `model` / `problem` / `job` / `image.ppm`（あれば）/ `materials_from_libraries`（あれば）/ `*.bool`（あれば）/ `*.info`（あれば）
  - ソリューションID（結果ファイル群）があると `<ソリューションID>.model` と `<ソリューションID>.problem` が存在する。
- 対応案: 選択したソリューションIDの `<ID>.model` / `<ID>.problem` を `model` / `problem` に名前を変更して tzr を作成する（元ファイルは変更しない）。
  - 出力先: ドロップしたフォルダと同じフォルダ内に作成する。
  - ファイル名: `<フォルダ名>_<ソリューションID>.tzr`
  - GUI: File Name の一覧で Classic Icepak フォルダを選んだときだけ、Solution ID のプルダウンと「Create tzr」ボタンを表示する（案 1）。複数ドロップでも対象ごとに操作する。
    - プルダウンの項目（ソリューションIDがある場合）: `main` / `ALL` / ソリューションID 1 / ソリューションID 2 / ...
    - `main`: ソリューションID 無しの `model` / `problem` / `job` などから tzr を作成する。ファイル名は `<フォルダ名>_main.tzr`。
    - `ALL`: `main` と、各ソリューションID ごとの tzr をまとめて作成する。
    - ソリューションIDを選択: 選択したソリューションIDの tzr を作成する。
- Extract ボタンの常時表示（GUI 変更を伴うため本項目で検討）:
  - 内容: Extract ボタンは Icepak Packfile のときしか使えず、ほとんどの場合は無効のまま常に表示される。
  - 対応案: 上記 GUI 変更の中で、Extract ボタンの表示条件を見直す。
- テストデータ: `aedt-launcher.Tests/TestData/icepak-multi-projects/`、`icepak-pcb/`
- 終了フラグ: [ ]

