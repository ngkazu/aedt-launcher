# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## FileDetector.cs の見直し (検討事項)

- 場所: `aedt-launcher/FileDetector.cs`

### 権限エラーが例外として伝播する可能性 (#89)

- 場所: `Detect` の `catch` 句（`IsParseException`）
- 内容: `File.OpenText` などで権限がないファイルを開くと `UnauthorizedAccessException` が発生し、`FileClass.CheckFile` まで伝播する可能性がある（コードからの推測で、未検証）。
- 対応案: 捕捉対象に加えるかを決めてから、再現するかを確認する。
- 終了フラグ: [ ]

## リファクタリング (検討事項)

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
- 実装方法（`.aedbcomp` / `.aedb` フォルダの D&D 両対応）:
  - `.aedb` フォルダ: 直下の `edb.def` を直接開く。`.aedbcomp`: ZIP 内の `*.aedb/edb.def` エントリを開く。どちらも以降は同じ処理。
  - `edb.def` はバイナリ混在だが、先頭は `<数バイトのバイナリ>$begin 'Hdr' ... $end 'Hdr'` のテキスト。先頭 4KB 程度を読めば足りる。全体は読まない（約 4MB 以上ある）。
  - 4KB を Latin1 等で 1 バイト 1 文字にデコードし、正規表現 `\$begin 'Hdr'[\s\S]*?Version='([^']+)'[\s\S]*?\$end 'Hdr'` で `Hdr` ブロック内の `Version` を取得する（`Hdr` 外の `Version` を拾わないこと）。`Encrypted=(true|false)` も同様に取得できる。
  - `Version` は EDB フォーマット固有の番号（実測: `.aedb` で `12.1`、`.aedbcomp` で `14.2`）。AEDT / SIwave のバージョンとは別体系と思われ、公式の対応表も見つからなかった。まずは `EDB 12.1` のように表示し、対応表は複数バージョンのサンプルで実測してから検討する。
  - `FileKind` に `Aedb` / `AedbComp` を追加し、`DetectedFile.FileVersion` に EDB バージョンを入れる想定。`Encrypted=true` や `Hdr` が無い場合はエラー扱いにするか要検討。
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


