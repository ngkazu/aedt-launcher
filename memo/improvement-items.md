# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## リファクタリング (検討事項)

### FileClass / FileDetector / IcepakPackager の整理 (#94)

- 内容: バージョン解析の重複、`FileClass` の責務混在、環境変数の再走査、`GetSolutionIds` の複数回呼び出しなど。
- 終了フラグ: [ ]

### 細かい整理 (#95)

- 内容: `App.ListenForRequestsAsync` の空 catch、URL の二重定義、`GetTypeName` のまとめ、`FileVersion` の流用、未使用の using。
- 終了フラグ: [ ]

## 判定の見直し (検討事項)

### Icepak Packfile の判定を `.tzr` のみにする (#104)

- 場所: `FileDetector.DetectFile`（`.tzr` / `.tgz` の分岐）
- 内容: 現在は `.tgz` も `CheckSAversion` で判定され、`model` エントリがあれば Icepak Packfile になる。判定対象を `.tzr` のみにする。
- 対応案:
  - 拡張子の分岐を `.tzr` のみにし、`.tgz` は未判定（不明）にする。
  - 既存の `.tgz` 用テストを更新し、有効な `.tgz` が Packfile として判定されないことを確認するテストを追加する。
- 対象外: README / docs / バグ報告テンプレートの `.tgz` 記載（別途更新）。
- 注意: #65 の Unpack 対象に `.tgz` が含まれているため、あわせて見直しが必要。
- 終了フラグ: [ ]

## 機能追加 (検討事項)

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


