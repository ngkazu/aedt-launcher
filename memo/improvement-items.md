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

## FileDetector.cs の見直し (検討事項)

- 場所: `aedt-launcher/FileDetector.cs`

### ルート直下の `model` でフォルダが誤判定される

- 場所: `CheckSAversion` の `folder` の算出（`entryKey.Split('/')[0]`）
- 内容: tzr/tgz のエントリがフォルダなし（`model` が直下）の場合、フォルダが `<tzrのフォルダ>\model` になる。`Unpack()` は tzr の親フォルダに展開するため、`FilePath` がファイルを指してしまう。
- 対応案: `/` を含まないエントリでは `Path.GetDirectoryName(path)` を使う。テストは直下に `model` を持つパッケージを追加する。
- 終了フラグ: [ ]

### バージョンに空文字が入る

- 場所: `ParseIcepakVersion`、`ParseAEDTversion`、`ParseSIversion`
- 内容: `ParseIcepakVersion` は連続スペースで空要素を返し、`?? "None"` が効かない。`ParseAEDTversion` と `ParseSIversion` は数字が無くても `""` を返す。
- 対応案: `Split(' ')` に `StringSplitOptions.RemoveEmptyEntries` を指定する。空の結果は `null` を返す。テストは連続スペースと空バージョンのケースを `FileClassTests.cs` に追加する。
- 終了フラグ: [ ]

### 権限エラーが例外として伝播する可能性

- 場所: `Detect` の `catch` 句（`IsParseException`）
- 内容: `File.OpenText` などで権限がないファイルを開くと `UnauthorizedAccessException` が発生し、`FileClass.CheckFile` まで伝播する可能性がある（コードからの推測で、未検証）。
- 対応案: 捕捉対象に加えるかを決めてから、再現するかを確認する。
- 終了フラグ: [ ]

## ファイル分割の見直し (検討事項)

- 場所: `aedt-launcher/`、`aedt-launcher.Tests/`

### FileClass.cs に別の型が同居している

- 場所: `FileClass.cs`（`FileKind` 列挙体、`DetectedFile` レコード、`FileClass` クラス）
- 内容: 検出の中核となる `FileKind` と `DetectedFile` が、`FileClass` と同じファイルにある。`FileDetector.cs` はこの 2 つを使って検出結果を返す。
- 対応案: `DetectedFile.cs` に移す。名前空間は変わらないため、呼び出し側の修正は不要。
- 終了フラグ: [ ]

### ReleaseVersion が InstalledApps.cs にある

- 場所: `InstalledApps.cs`（`ReleaseVersion` 構造体）
- 内容: `ReleaseVersion` は `FileClass` やテストでも使う汎用的なバージョン型で、`InstalledApps` の一部ではない。
- 対応案: `ReleaseVersion.cs` に分ける。`AppKind` と `InstalledApp` は `InstalledApps.cs` に残す。
- 終了フラグ: [ ]

### テストファイルが分割されていない

- 場所: `aedt-launcher.Tests/FileClassTests.cs`
- 内容: `FileClass` だけでなく `FileDetector`、`IcepakPackager`、`InstalledApps`、`ReleaseVersion` のテストもこのファイルに入っている。
- 対応案: `FileDetectorTests.cs`、`IcepakPackagerTests.cs`、`InstalledAppsTests.cs` などに分ける。本体の分割に合わせて行う。
- 終了フラグ: [ ]

