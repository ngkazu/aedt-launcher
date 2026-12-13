# GUI 刷新構想

対象: `aedt-launcher/` (WPF / .NET 10)
関連: [improvement-items.md](./improvement-items.md) の #48 / #52 / #53 / Extract 表示条件

ステータス: 構想段階（未実装・承認待ち）

## 全体レイアウト（1カラム）

```
┌──────────────────────────────────────────────┐
│ 🔍 Search full path…                     ▼    │  ← 検索付き履歴
└──────────────────────────────────────────────┘
  [ AEDT 2025.2 ]         [ 2025.2 ▼ ]  ▶ Launch
    ↑ 種類＋ファイルのバージョン       ↑ 起動するバージョン

  ▼ Create tzr                          ← Classic Icepak の時だけ
     Solution ID [ main ▼ ]   Output: pcb_folder_main.tzr
                                        [ Create ]
```

- 3ペインや2ペインにはしない。1カラムで縦に並べる。
- 空のときは大きめの案内を出し、ファイルが入ると小さくする。案内はあくまで表示のみ。

## ウィンドウサイズ

- 現在の設定を基準にする：`Width="543"`、`SizeToContent="Height"`、`ResizeMode="CanMinimize"`（[MainWindow.xaml](/C:/Users/ngkaz/projects/aedt-launcher/aedt-launcher/MainWindow.xaml)）。
- 幅は 543 のまま固定。内側の余白（左右 10px）を除いて約 523px。
  - バッジ（約 130px）＋ 起動バージョンのプルダウン（約 100px）＋ Launch（約 75px）＋ 間隔で収まる想定。
- 高さは `SizeToContent="Height"` で内容に合わせて自動調整。目安は次のとおり（概算。実装後に確認する）。
  - 通常時：約 160〜180px（タイトルバー・ステータスバーを含む）
  - ファイル未選択のドロップ案内が大きいとき：約 260px
  - tzr 作成の Expander を開いたとき：約 +90px（Solution ID・出力名・作成ボタン）
- リサイズは不可のまま（`CanMinimize`）。Expander の開閉で高さが変わるが、幅は変えない。
- 文字ラベルを減らすので、幅を広げる必要はない。

## D&D

- ドロップ先は**ウィンドウ全体**のまま（`Window_Drop` / `Window_PreviewDragOver` を維持）。
- 上の案内領域は視覚的なヒントで、ドロップ先を分けない。

## 検索付き履歴（ファイル選択）

- 検索欄の初期表示は、選択中のファイルのフルパス。
- 現在の `ComboBox`（`IsEditable="False"`）を `IsEditable="True"` にする。
- 複数ファイルをDDした場合は**先頭のファイル**を選ぶ（現在の `SelectedIndex = 0` のまま）。
- 検索対象は**フルパス**。候補表示もフルパス。
- クリックしたら文字を**全選択**する。打ち始めた文字で置き換えて検索できるようにする。
- 入力中にEnterを押したら、絞り込み結果の**先頭の候補**を選んで情報を表示する（Launch はしない）。
  - 候補がなければ、選択は変えず、入力欄の文字を現在の選択のフルパスに戻す。
- 履歴は**この起動中のみ**（メモリ上、再起動後には残さない）。最大50件、最近順。
- 絞り込みは `ItemsSource` を差し替えず、`CollectionViewSource` のフィルタで行う。
  - 理由：`ItemsSource` を差し替えると `SelectedItem` が外れ、`SelectedFile` が null になり Launch が無効になるため。
- 履歴はDDのたびに**追加**する。ドロップされたファイルを先頭に積み、同じパスは先頭へ移動する。

## 表示（ラベル削減）

- `File Name:` `Type:` `Version:` の文字ラベルはなくす。
  - ファイル名 → 検索欄のプレースホルダー
  - 種類とファイルのバージョン → 色付きバッジ。読み取り専用。
  - 起動するバージョン → Launch の隣のプルダウン
- バッジの表記は次の3種類のみ。
  - `Classic Icepak <バージョン>`：`model` を含むフォルダ（`FileKind.Icepak`）、および `.tzr` / `.tgz`（`FileKind.IcepakPackfile`）
  - `AEDT <バージョン>`：`.aedt`、および `.aedtz`（`FileKind.AedtArchive`）
  - `SIwave <バージョン>`：`.siw`、および `.siwz`（`FileKind.SIwaveArchive`）
- 種類の表示名は `FileClass.GetTypeName` の戻り値ではなく、上の3種類に寄せる（`.tzr` / `.aedtz` / `.siwz` を内部の種類名のまま出さない）。
- バージョンの取得元：
  - フォルダ（Classic）：`model` の1行目（`CheckSAdirectory`）。
  - `.tzr` / `.tgz`：TAR として開き、中の `model`（なければ `*.model`）の1行目（`CheckSAversion`）。
  - 読めない場合は `None` のため、バージョン不明と同じ表示にする。
- バージョン不明のとき：バッジはグレーで `AEDT ・ Version unknown`（種類名は上の3種類のどれか）。
- 起動用のプルダウンは従来どおり（Icepak の候補は 2024.2 以前のみ）。
- アイコンは Segoe MDL2 Assets（既存の設定ボタンと同じ方式）。ツールチップを必ず付ける。
- Launch だけは文字を残す。
- 状態（判定不能など）はアイコンの色や小さな注記で示す。
- 追加ライブラリは使わない。ライト／ダーク両方で配色を確認する。

### 既存コードの確認

- `textBox_Type` / `textBox_Version` は `ShowFile` で書き込むだけで、読み取りはしていない（[MainWindow.xaml.cs](/C:/Users/ngkaz/projects/aedt-launcher/aedt-launcher/MainWindow.xaml.cs)）。
- 表示用の要素を `TextBlock` やバッジに差し替えても、動作は変わらない。
- Launch / Extract の判定は `SelectedFile` と `comboBox_Version.SelectedItem` を使っている。

## ソリューションID → tzr 作成（#48）

- 配置：選択中の項目の下の Expander。
- 表示条件：**Classic Icepak = `model` ファイルを含むフォルダ**（`FileKind.Icepak`）を選択したとき。`model` の1行目にバージョンが書かれている（`CheckSAdirectory`）。
  - `.tzr` / `.tgz`（`FileKind.IcepakPackfile`）や、ほかの種類のファイルでは表示しない。
- Solution ID のプルダウン：`main` / `ALL` / 各ソリューションID。
- 出力名：`<フォルダ名>_<ソリューションID>.tzr`（プルダウン変更時に表示）。
- 作成の仕様（#48 に準拠）：
  - 元の `<ID>.model` / `<ID>.problem` は変更しない。
  - `model` / `problem` に名前を変えて tzr（実体は tgz）を作成する。
  - 出力先はドロップしたフォルダと同じ場所。
- ソリューションIDの値：ファイル名のベース名全体（例：`icepak-multi-projects-00`）。`<ID>.model` / `<ID>.problem` の `<ID>` がこれに当たる。
  - 出力名は `icepak-multi-projects_icepak-multi-projects-00.tzr` のように、フォルダ名とIDを続けた形になる。
- 候補が多い場合の代替案：ダイアログで選ぶ（現時点では採用しない）。

## Extract

- Icepak Packfile（`.tzr` / `.tgz`）を選んだときだけ有効な領域として表示する。
- それ以外では表示しない（#48 の「表示条件の見直し」に対応）。

## UI の文言

- 画面に出す文字列はすべて**英語**にする（既存の UI が `File Name:` / `Launch` / `Theme` などの英語であることに合わせる）。
- 本メモ（構想）は日本語のまま。
- 主な文言：
  - 検索欄のプレースホルダー：`Search full path…`
  - 案内（ファイル未選択時）：`Drop files or folders here`
  - バージョン不明：`Version unknown`
  - tzr 作成：`Create tzr` / `Solution ID` / `Output:` / `Create`
- ツールチップも英語にする。

## 既存項目との対応

| 項目 | 対応 |
|---|---|
| #52 読み取り専用欄の見た目 | 読み取り欄をやめ、バッジ表示にする |
| #53 Version の区別 | 「ファイルの値」はバッジ、「起動する値」はプルダウンに分ける |
| #48 tzr 作成 | 選択項目の下の Expander |
| Extract 表示条件 | Packfile 選択時のみ表示 |

## 未決事項

（なし）
