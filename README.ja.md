# aedt-launcher

[English](./README.md) | 日本語

aedt-launcher は、ANSYS の解析ファイル（Icepak / AEDT / SIwave）用の Windows ランチャーです。ファイルやフォルダをウィンドウにドラッグ＆ドロップするか、コマンドライン引数で渡すと、ファイルの種類とバージョンを判定し、対応する ANSYS 製品を起動します。

## 主な機能

- ファイルの種類とバージョンを自動判定
- ファイルに対応するバージョンの ANSYS を起動
- Icepak Packfile やその他の対応アーカイブ（ZIP、Tar 系、RAR、ACE、ARC、ARJ、LZW など）を展開
- Icepak のプロジェクトフォルダを `.tzr` Packfile にまとめる
- 任意のファイルやフォルダを ZIP / Tar アーカイブに圧縮
- ライト / ダーク テーマに対応
- GitHub で新しいリリースを確認
- アプリ内でリリースノートを表示

## 動作環境

- Windows
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)
- ANSYS（AEDT、SIwave、Icepak のいずれか 1 つ以上）

## インストール

1. [Releases](https://github.com/ngkazu/aedt-launcher/releases) ページから `aedt-launcher-<バージョン>.zip` をダウンロードします。
2. zip を任意のフォルダに展開します。
3. `aedt-launcher.exe` を起動します。

## 使い方

1. ファイルまたはフォルダをウィンドウにドラッグ＆ドロップします。コマンドライン引数で渡すこともできます。
2. ファイル名、種類、バージョンが表示されます。複数のファイルをドロップした場合は、ファイル名のプルダウンに全ファイルが並びます。選択すると詳細を表示します。
3. バージョンの横のプルダウンで、起動するバージョンを選びます。既定では、ファイルのバージョンがインストールされていればそれが選ばれます。
4. **Launch** をクリックすると、選択したバージョンが起動します。

種類やバージョンを判定できない場合は、どちらも `None` と表示され、ボタンは無効のままです。

### 対応ファイル

| 種類 | 拡張子 |
| --- | --- |
| AEDT | `.aedt`、`.aedtz` |
| SIwave | `.siw`、`.siwz` |
| Icepak Packfile | `.tzr` |
| Icepak フォルダ | `model` を含むフォルダ |
| 3D Component | `.a3dcomp` |
| Layout Component | `.aedbcomp` |
| ECAD Database | `.aedb` フォルダ、または `edb.def` |
| Archive | 上記以外で、ZIP、Tar（単体、または GZip/BZip2/LZip/XZ でラップ）、GZip、RAR、ACE、ARC、ARJ、LZW のいずれかとして認識できるファイル |
| Folder | 上記以外のフォルダ |
| File | 上記以外のファイル |

暗号化された `.aedtz` / `.siwz` は判定できません。

3D Component、Layout Component、ECAD Database ファイルは種類とバージョン（後者 2 つは EDB のバージョン）を表示しますが、起動はできません。Archive、Folder、File は種類のみ表示され、起動はできません。

### アーカイブの展開

Icepak Packfile、またはその他の対応アーカイブの場合は **Unpack** をクリックすると、そのファイルがあるフォルダに内容を展開します。同名のファイルやフォルダが既にある場合は上書きされます。

### Icepak フォルダのパック

Icepak のフォルダの場合は、ボタンの下の **Pack tzr** を開きます。

- **Solution ID**: `main` は `model` と `problem` をパックします。`ALL` は `main` とフォルダ内のすべてのソリューションをパックします。
- 出力先は親フォルダで、ファイル名は `<フォルダ名>_<Solution ID>.tzr` です（例: `Box_main.tzr`）。

### ファイル・フォルダの圧縮

Folder または File の場合は、ボタンの下の **Compression** を開きます。

- **Compression Format**: 作成するアーカイブ形式を選びます（ZIP、Tar Only、Tar + GZip、Tar + BZip2、Tar + LZip。ファイル単体の場合は GZip Only も選べます）。
- 出力先は元のファイル・フォルダと同じ場所で、ファイル名は `<名前><選択した形式の既定拡張子>` です（例: `Box.zip`、`data.txt.gz`）。

### 設定

ステータスバーの歯車アイコンをクリックします。

- **Theme**: System / Light / Dark から選びます。
- **Check for updates**: GitHub の最新リリースを確認します。起動時にも一度確認します。更新がある場合は、ステータスバーにリンクが表示されます。
- **Release Notes...**: リリースノートを表示します。ウィンドウ内のリンクから英語版と日本語版を切り替えられます。
- **About**: バージョン情報を表示します。F1 キーでも開けます。

### 履歴のクリア

ファイル名のプルダウンの末尾にある **Clear History...** をクリックすると、一覧からすべてのファイルを削除します。

## トラブルシューティング

**種類やバージョンが `None` と表示される**
対応していないファイルか、ファイルからバージョンを読み取れない可能性があります。暗号化されたアーカイブは対応していません。

**バージョンのプルダウンや Launch ボタンが無効になっている**
ファイルからバージョンを読み取れないか、インストール済みのバージョンに該当するものがありません。プルダウンにマウスを合わせると理由が表示されます。

**新しくインストールした ANSYS のバージョンが表示されない**
インストールされたバージョンは起動時に読み込みます。ランチャーを再起動してください。

**どのバージョンを選べるか知りたい**
ファイルの種類とバージョンによって選択できる候補が変わります。ルールは [技術的な詳細](https://github.com/ngkazu/aedt-launcher/blob/main/docs/technical-details.ja.md#起動バージョンの選択候補) を参照してください。

## 詳細情報

- [技術的な詳細](https://github.com/ngkazu/aedt-launcher/blob/main/docs/technical-details.ja.md): 判定ルール、インストール済みバージョンの取得、起動バージョンの選択
- [CONTRIBUTING.md](https://github.com/ngkazu/aedt-launcher/blob/main/CONTRIBUTING.md)（英語）: ビルド、テスト、リリース
- [リリースノート](https://github.com/ngkazu/aedt-launcher/blob/main/RELEASE.ja.md): バージョンごとの変更内容

## 依存パッケージ

- [SharpCompress](https://github.com/adamhathcock/sharpcompress) 0.50.12（ZIP、Tar 系、GZip、RAR、ACE、ARC、ARJ、LZW の読み取り・展開と、ZIP、Tar 系、GZip の書き込みに使用）

## ライセンス

本プロジェクトは MIT ライセンスで提供されます。詳細は [LICENSE](./LICENSE) を参照してください。
