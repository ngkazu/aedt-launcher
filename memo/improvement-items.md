# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## GUI のデザイン改善 (検討事項)

- 場所: `MainWindow.xaml`
- 内容:
  - 「Version」が 2 行あり、ファイルのバージョン（左の入力欄）と起動するバージョン（右のプルダウン）の区別がつきにくい。
  - Type と Version の入力欄は読み取り専用なのに、白背景のため編集できそうに見える。
  - Extract ボタンは Icepak Packfile のときしか使えず、ほとんどの場合は無効のまま常に表示される。
- 対応案:
  - 左の入力欄は「File Version:」、右のプルダウンは「Launch:」などにラベルを分ける。
  - 読み取り専用の入力欄は薄いグレーの背景にする。
- 終了フラグ: [ ]

## Classic Icepak プロジェクトフォルダの D&D 時に、ソリューションIDから tzr を作成する (#48)

- 場所: Icepak プロジェクトフォルダの D&D 処理（現在は Icepak の起動のみ）
- 内容: ソリューションIDを選択して tzr ファイル（実体は tgz）を作成する。
  - 通常の tzr の構成: `model` / `problem` / `job` / `image.ppm`（あれば）/ `materials_from_libraries`（あれば）/ `*.bool`（あれば）/ `*.info`（あれば）
  - ソリューションID（結果ファイル群）があると `<ソリューションID>.model` と `<ソリューションID>.problem` が存在する。
- 対応案: 選択したソリューションIDの `<ID>.model` / `<ID>.problem` を `model` / `problem` に名前を変更して tzr を作成する（元ファイルは変更しない）。
- テストデータ: `aedt-launcher.Tests/TestData/icepak-multi-projects/`、`icepak-pcb/`
- 終了フラグ: [ ]

## 新しいバージョンの確認機能（Update）(検討事項)

- 場所: About 画面（`AboutWindow.xaml.cs`）。現在のバージョンは `aedt-launcher.csproj` の `<Version>` から取得する。
- 内容: GitHub の最新リリースを確認し、現在のバージョンより新しければ通知する。
- 対応案:
  - `GET https://api.github.com/repos/ngkazu/aedt-launcher/releases/latest` の `tag_name` と現在のバージョンを比較する。
  - 新しいバージョンがあればリリースページ（`html_url`）を開く。
  - 未認証 API は 1 時間あたり 60 回の制限があるため、ボタン押下時のみ確認する。
  - リポジトリは公開が前提。通信失敗時は確認できなかった旨を表示し、起動は妨げない。
- 終了フラグ: [ ]

