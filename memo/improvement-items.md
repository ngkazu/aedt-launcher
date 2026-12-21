# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## FileDetector.cs の見直し (検討事項)

- 場所: `aedt-launcher/FileDetector.cs`

### 権限エラーが例外として伝播する可能性 (#89)

- 場所: `Detect` の `catch` 句（`IsParseException`）
- 内容: `File.OpenText` などで権限がないファイルを開くと `UnauthorizedAccessException` が発生し、`FileClass.CheckFile` まで伝播する可能性がある（コードからの推測で、未検証）。
- 対応案: 捕捉対象に加えるかを決めてから、再現するかを確認する。
- 終了フラグ: [ ]

## 不具合

### 検索入力が消える (#90)

- 場所: `MainWindow.xaml.cs` の `comboBox_Filename_TextChanged`
- 内容: 入力文字が選択中ファイルのフルパスに含まれないと、絞り込みで選択項目が一覧から消え、編集可能 ComboBox が入力文字を消す（コード調査のみで、実機での再現は未確認）。
- 対応案: `Refresh()` を `synchronizingSelection` で囲み、テキストとキャレット位置を保存・復元する。履歴内に該当がなければ一覧は空にする（通常の検索の挙動）。
- 終了フラグ: [ ]

## リファクタリング (検討事項)

進め方:

1. まず #90 の修正と #91（検索・履歴の状態管理の整理）を同時に行う。絞り込み用の `Refresh` を1メソッドに集約する。
   - 着手前に、実機で「選択中パスに含まれる文字／含まれない文字」の挙動差を確認する。
2. 次に #92（MainWindow の分割）。#91 で整理した履歴/検索ロジックを別クラスに切り出す。
3. #93（Expander の矢印とテーマメニューの XAML 化）は独立して対応できる。
4. #94（FileClass / FileDetector / IcepakPackager の整理）は優先度が低い。#65 / #77 の対応時に合わせて行う。
5. #95（細かい整理）は、他の変更のついでに対応する。

注意: リファクタリングを先にやると差分が大きくなり、バグ修正が追いにくくなるため、バグ修正と同時の範囲は #91 に限る。

### 検索・履歴の状態管理の整理 (#91)

- 内容: `filtering` / `searchText` / `synchronizingSelection` / `selectedFile` と ComboBox の状態が絡み、`Refresh()` が複数箇所に散在している。
- 終了フラグ: [ ]

### MainWindow の分割 (#92)

- 内容: `MainWindow.xaml.cs` が約520行。履歴/検索を別クラスに切り出し、`ShowFile` を分割する。
- 終了フラグ: [ ]

### XAML 化 (Expander の矢印、テーマメニュー) (#93)

- 内容: `UpdateExpanderChevron` / `FindNamedVisualChild` を ControlTemplate のトリガーに、テーマメニューの文字列検索を `x:Name` 参照に置き換える。
- 終了フラグ: [ ]

### FileClass / FileDetector / IcepakPackager の整理 (#94)

- 内容: バージョン解析の重複、`FileClass` の責務混在、環境変数の再走査、`GetSolutionIds` の複数回呼び出しなど。
- 終了フラグ: [ ]

### 細かい整理 (#95)

- 内容: `App.ListenForRequestsAsync` の空 catch、URL の二重定義、`GetTypeName` のまとめ、`FileVersion` の流用、未使用の using。
- 終了フラグ: [ ]

## 機能追加 (検討事項)

### Layout Component ファイル (.aedbcomp) の対応 (#77)

- 場所: `aedt-launcher/FileDetector.cs`、`FileClass`
- 内容: ファイルは ZIP 形式（バイナリ）。中に `<name>.aedb/edb.def` を含む。
- 調査結果: `edb.def` の先頭に `$begin 'Hdr'` ブロックがあり、`Version='14.2'`、`Encrypted=false` を含む。ファイル内の他の `Version`（`'1.0'`、`2`）は内部用と思われる。`14.2` が AEDT のどのリリースに対応するかは未確認。
- 対応案: ZIP を開き、`edb.def` の `Hdr` からバージョンを読む。`Encrypted=true` の場合の扱いは要検討。テキスト先頭を読む `a3dcomp` とは方式が異なる。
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


