# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## 複数ファイル指定時に最後の1件しか表示されない (#3)

- 場所: `MainWindow.xaml.cs` の `checkFile(string[])`
- 内容: ループ内で毎回テキストボックスを上書きしているため、最後のファイルの結果だけが残る。
- 影響: 複数ファイルをドロップ/引数指定したときに、先頭のファイルの情報が見えない。
- 終了フラグ: [ ]

## Launch の失敗・未設定が無表示 (#6)

- 場所: `FileClass.cs` の `launchApplication`
- 内容: `catch {}` が空で、`App.config` に設定キーがない場合や起動失敗時に何も通知されない。
- 補足: README には「キーがない場合は何も起動せずエラーも表示しない」と記載されている。表示方針を変更する場合は README も併せて更新が必要。
- 終了フラグ: [ ]

## 環境変数から AEDT の実行パスを取得 (#9)

- 内容: 現在は `App.config` の `appSettings` のみから実行パスを取得している。環境変数からも取得できるようにする。
- ルール（確定事項）:
  - 環境変数の参照先:
    - AEDT / SIwave: `ANSYSEM_ROOT<xxx>` の値 + `\ansysedt.exe` / `\siwave.exe`
    - Icepak: `AWP_ROOT<xxx>` の値 + `\Icepak\bin\icepak<ver>win64.bat`
      - 例: `AWP_ROOT242` = `C:\Program Files\ANSYS Inc\v242` → `...\v242\Icepak\bin\icepak24.2win64.bat`（存在を確認済み）
      - `<ver>` の書式（`24.2`）は確定（ICEPAK 系は現在のルールどおり）
      - このPCでは `AWP_ROOT251` / `261` / `271` 配下に `Icepak\bin` が無い（Icepak 未インストールの可能性）
  - `xxx` の変換: 年の下2桁 + リリース番号（例: 2024.1 → `241`、2025.2 → `252`）
  - 環境変数は起動時に取得する。起動後にインストールした分は無視する
  - 環境変数が無い（未インストール）場合の方針（決定）: 案2（インストール済みのバージョンから選んで起動）
    - UI: バージョン表示テキストボックスの脇に、起動先バージョンのプルダウンを常に表示する
    - 候補（決定）:
      - AEDT 2024.1 より前のファイル → インストール済みの 2024.x 以前のみ
      - AEDT 2025.1 以降のファイル → インストール済みの 2025.1 以降のみ（2024.2 以前は表示しない）
      - AEDT 2024.1〜2024.x のファイル → インストール済み全て
      - Icepak → インストール済みの 2024.2 以前のみ
      - SIwave → インストール済み全て
    - 表示: 2024.2 のように表示する（Icepak は内部値 `24.2` を `2024.2` と表示）
    - ファイルのバージョンが読めない場合（暗号化など）: プルダウンはグレーアウト
    - Icepak パッケージ（展開後）: 展開後のファイルのバージョンに対して、同じプルダウンを使う
    - 既定値: ファイルのバージョンがインストール済みならそれを選択
    - 2024.1 以降の AEDT ファイルは、2025.x 以降も候補にでき、ユーザーが選んだバージョンで開く
    - 候補が無い場合: 起動ボタンを無効化し、「対応するバージョンがインストールされていません」を表示
  - 旧案（不採用）: 起動ボタン無効化（案1）
  - App.config は完全廃止する（2018.x / 2019.1 のエントリも対象外）
  - AEDT の制限: 2024.1 より前のファイルは 2025.1 以降の AEDT で開けない
  - Icepak / SIwave には上記の制限は当てはまらない
  - Icepak は 2024.2 でリリース終了（対応は 2024.2 まで）。2025.x 以降の `AWP_ROOT` は対象外
  - #6（失敗時の無表示）は今回は対象外。現在の仕様のまま
- 調査結果（このPC）:
  - システム環境変数 `ANSYSEM_ROOT<数値>` が存在する（数値はバージョンに対応）。
    - `ANSYSEM_ROOT242` = `C:\Program Files\AnsysEM\v242\Win64`
    - `ANSYSEM_ROOT251` = `C:\Program Files\ANSYS Inc\v251\AnsysEM`
    - `ANSYSEM_ROOT252` = `C:\Program Files\ANSYS Inc\v252\AnsysEM`
    - `ANSYSEM_ROOT261` = `C:\Program Files\ANSYS Inc\v261\AnsysEM`
    - `ANSYSEM_ROOT271` = `C:\Program Files\ANSYS Inc\v271\AnsysEM`
  - C# からの取得: `Environment.GetEnvironmentVariables()` で列挙可能（システム・ユーザー両方を含む）。名前は正規表現 `^ANSYSEM_ROOT\d+$` で絞り込める。
  - 注意: アプリ起動後にシステム側で変更された変数はプロセスに反映されない。反映させる場合はレジストリ `HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Environment` を直接読む必要がある。
  - 確認済み: 各フォルダに `ansysedt.exe` が存在する（5 件すべて）。
- 補足: README の「Executable Configuration」を環境変数ベースに書き換える（承認が必要）。
- 終了フラグ: [ ]

## アプリアイコンがさみしい (#10)

- 内容: アプリアイコンの見た目が寂しい印象になっている。
- 原因: `aedt-launcher.csproj` で `ApplicationIcon` を指定していないため、デフォルトアイコンが使われている。
- 作り方:
  1. 256×256px 以上の透過PNGを作成する（Inkscape / GIMP / Figma などで作成）。
  2. `magick input.png -define icon:auto-resize=256,48,32,24,16 app.ico` で複数サイズの ICO に変換し、`Images\` に置く。
  3. csproj に `<ApplicationIcon>Images\app.ico</ApplicationIcon>` を追加する。
- 補足: 具体的なデザイン方針は未定。
- 終了フラグ: [ ]

## 展開先の上書き確認がなく、展開後のフィードバックもない (#18)

- 場所: `FileClass.cs` の `ExtractSAversion`、`MainWindow.xaml.cs` の `button_Extract_Click`
- 内容:
  - 展開先は元ファイルと同じフォルダで、既存のファイル・フォルダがあっても確認せず上書きする。
  - 展開が成功したか、どこに展開されたかが画面に表示されない。
  - Extract ボタンは押すたびに展開を実行する。
- 対応案: 展開先が既に存在する場合は確認する。展開完了後にパスを表示し、展開済みならボタンを無効にする。
- 終了フラグ: [ ]

## App.config のバージョンキーとインストール先の対応を確認していない (#19)

- 場所: [App.config](d:/+Projects/repos/aedt-launcher/aedt-launcher/App.config)
- 内容:
  - `AEDT:2019.1` が `AnsysEM19.3` フォルダを指している。`AEDT:2018.x` のキーは `AnsysEM19.x` フォルダを指しており、キーの年とフォルダ名の対応が揃っていない。
  - インストール先パスがハードコードされているため、環境によっては起動できない。
- 対応案: ファイル内のバージョン表記（`begin 'Desktop'` の値など）と各キーの対応を、実際の AEDT / Icepak のバージョンで確認する。
- 対象外: App.config を廃止する（#9）ため、この項目は対象外とする。
- 終了フラグ: [ ]

## 方針・未決事項のまとめ（#6・#9・#19）

### 未決・確認事項

- [x] 決定: `ANSYSEM_ROOT<数値>` を使う（実行ファイルは `値 + \ansysedt.exe`、`ansysedt.exe` の存在は確認済み）
- [x] 決定: `App.config` と環境変数の優先順位 → 不要（App.config は完全廃止）
- [x] 決定: #6 は今回対象外（現在の仕様のまま）
- [x] 対象外: #19 は App.config 廃止に伴い対象外

### 実装前に必要な作業

- README の「Executable Configuration」の更新案を提示し、承認を得る。
