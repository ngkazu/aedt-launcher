# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## GUI のデザイン改善 (検討事項)

- 場所: `MainWindow.xaml`

### Version の表示を分ける (#53)

- 内容: 「Version」が 2 行あり、ファイルのバージョン（左の入力欄）と起動するバージョン（右のプルダウン）の区別がつきにくい。
- 対応案: 左の入力欄は「File Version:」、右のプルダウンは「Launch:」などにラベルを分ける。
- 終了フラグ: [ ]

## FileDetector.cs の見直し (検討事項)

- 場所: `aedt-launcher/FileDetector.cs`

### ルート直下の `model` でフォルダが誤判定される (#72)

- 場所: `CheckSAversion` の `folder` の算出（`entryKey.Split('/')[0]`）
- 内容: tzr/tgz のエントリがフォルダなし（`model` が直下）の場合、フォルダが `<tzrのフォルダ>\model` になる。`Unpack()` は tzr の親フォルダに展開するため、`FilePath` がファイルを指してしまう。
- 対応案: `/` を含まないエントリでは `Path.GetDirectoryName(path)` を使う。テストは直下に `model` を持つパッケージを追加する。
- 終了フラグ: [ ]

### バージョンに空文字が入る (#73)

- 場所: `ParseIcepakVersion`、`ParseAEDTversion`、`ParseSIversion`
- 内容: `ParseIcepakVersion` は連続スペースで空要素を返し、`?? "None"` が効かない。`ParseAEDTversion` と `ParseSIversion` は数字が無くても `""` を返す。
- 対応案: `Split(' ')` に `StringSplitOptions.RemoveEmptyEntries` を指定する。空の結果は `null` を返す。テストは連続スペースと空バージョンのケースを `FileClassTests.cs` に追加する。
- 終了フラグ: [ ]

### 権限エラーが例外として伝播する可能性

- 場所: `Detect` の `catch` 句（`IsParseException`）
- 内容: `File.OpenText` などで権限がないファイルを開くと `UnauthorizedAccessException` が発生し、`FileClass.CheckFile` まで伝播する可能性がある（コードからの推測で、未検証）。
- 対応案: 捕捉対象に加えるかを決めてから、再現するかを確認する。
- 終了フラグ: [ ]

## 機能追加 (検討事項)

### アプリの複数起動を禁止する (#78)

- 場所: アプリの起動処理
- 内容: 現在は複数のインスタンスを同時に起動できる。
- 対応案: 単一インスタンス制御（Mutex など）を行い、2 つ目以降は起動せず終了する。既存ウィンドウの前面表示とファイル引数の受け渡しは要検討。
- 終了フラグ: [ ]

### 3D Component ファイル (.a3dcomp) の対応 (#76)

- 場所: `aedt-launcher/FileDetector.cs`、`FileClass`
- 内容: .a3dcomp は基本的にテキストのため、先頭数行からバージョンを確認できる。暗号化されているファイルもある。
- 対応案: 先頭から数行を読み取りバージョンを取得・表示する。暗号化ファイルの扱い（バージョン不明として表示など）は要検討。
- 終了フラグ: [ ]

### Layout Component ファイル (.aedbcomp) の対応 (#77)

- 場所: `aedt-launcher/FileDetector.cs`、`FileClass`
- 内容: ファイルは ZIP 形式（バイナリ）。中に `<name>.aedb/edb.def` を含む。
- 調査結果: `edb.def` の先頭に `$begin 'Hdr'` ブロックがあり、`Version='14.2'`、`Encrypted=false` を含む。ファイル内の他の `Version`（`'1.0'`、`2`）は内部用と思われる。`14.2` が AEDT のどのリリースに対応するかは未確認。
- 対応案: ZIP を開き、`edb.def` の `Hdr` からバージョンを読む。`Encrypted=true` の場合の扱いは要検討。テキスト先頭を読む `a3dcomp` とは方式が異なる。
- 終了フラグ: [ ]

## バグ (要確認)

### Classic Icepak の起動でプロジェクト読み込み時にエラーが発生する (#83)

- トリガー: Classic Icepak の起動ボタンをクリック
- 事象: プロジェクトを読み込んで起動する際にエラーが発生する。
- 原因（推測、要確認）: Icepak 起動時の引数の間違い。
- 対応案: エラーメッセージと Icepak に渡しているコマンドライン引数を確認し、手動で同じプロジェクトを起動した場合と比較する。
- 終了フラグ: [ ]

