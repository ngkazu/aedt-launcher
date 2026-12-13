# aedt-launcher

[English](./README.md) | 日本語

ANSYS の解析ファイル（Icepak / AEDT / SIwave）をドラッグ＆ドロップまたはコマンドライン引数で受け取り、ファイルに対応するバージョンの ANSYS 製品を判定して起動する WPF ランチャーです。

## 目的・意図

複数バージョンの ANSYS がインストールされている環境では、ファイルごとに正しいバージョンを選んで開く必要があります。本ツールは次の手間を省くことを目的としています。

- ファイルの種類とバージョンを自動判定する
- 判定したバージョンに対応する実行ファイルで起動する
- Icepak Packfile（`.tzr` / `.tgz`）を画面から展開する
- Icepak のフォルダを画面から `.tzr` Packfile にまとめる

## 対応ファイル

| 種類 | 判定条件 | バージョンの取得元 |
| --- | --- | --- |
| AEDT | 拡張子 `.aedt` | 本文中の `begin 'Desktop'` の次行 |
| AEDT Archive File | 拡張子 `.aedtz`（ZIP） | AEDT と同じ。アーカイブ内の `$PROJECTDIR/*.aedt` エントリを判定。暗号化されたものは判定不能 |
| SIwave Archive File | 拡張子 `.siwz`（ZIP） | SIwave と同じ。アーカイブ内の最初の `.siw` を判定。暗号化されたものは判定不能 |
| SIwave | 拡張子 `.siw` | `DB_VERSION` を含む行 |
| ICEPAK Packfile | 拡張子 `.tzr` / `.tgz` | アーカイブ内の `model` エントリ |
| ICEPAK | `model` を含むフォルダ | フォルダ直下の `model` ファイル |

## 使い方

1. アプリケーションのウィンドウに、ファイルまたはフォルダをドラッグ＆ドロップします。コマンドライン引数で渡すこともできます。
2. ファイル名、種類、バージョンが表示されます。複数のファイルをドロップした場合は、ファイル名のプルダウンに全ファイルが（フルパスで）並び、選択したファイルの情報が表示されます。
3. バージョンの横のプルダウンで起動するバージョンを選びます。既定では、ファイルのバージョンがインストールされていればそれが選ばれます。
4. **Launch** で選択したバージョンを起動します。
5. Icepak Packfile の場合は **Unpack** ボタンで、アーカイブをそのファイルがあるフォルダに展開します。
6. Icepak のフォルダの場合は **Pack tzr** を開き、パックボタンで Packfile を作成します（後述）。

種類が判定できない場合は、種類とバージョンに `None` と表示され、ボタンは無効のままです。

ファイル名のプルダウンの末尾には **Clear History...** があり、一覧からすべてのファイルを削除します。

### Pack tzr

Icepak のフォルダ（`model` を含むフォルダ）を開くと、ボタンの下に **Pack tzr** の展開欄が表示されます。

- **Solution ID**: `main` は `model` と `problem` をパックします。フォルダ内の `<id>.model` / `<id>.problem` のペアは、それぞれ別のソリューションになります。`ALL` は `main` とすべてのソリューションをパックします。
- 出力先は親フォルダで、ファイル名は `<フォルダ名>_<Solution ID>.tzr` です（例: `Box_main.tzr`）。出力先のパスは Pack tzr 欄に表示されます。
- 各 Packfile には `model` と `problem`（必須）に加え、存在する場合は `job`、`image.ppm`、`materials_from_libraries`、`*.bool`、`*.info` を含めます。

### 設定

ステータスバーの歯車アイコンをクリックします。

- **Theme**: System / Light / Dark から選びます。
- **Check for updates**: GitHub の最新リリースを確認します。起動時にも一度確認します。更新がある場合は、ステータスバーにリンクが表示されます。
- **About**: バージョン情報を表示します（F1 でも開けます）。

## 実行ファイルの設定

起動時に、環境変数からインストール済みの ANSYS バージョンを取得します。起動後にインストールしたものは、再起動するまで認識されません。

| 種類 | 環境変数 | 実行ファイル |
|------|----------|--------------|
| AEDT | `ANSYSEM_ROOT<xxx>` | `<値>\ansysedt.exe` |
| SIwave | `ANSYSEM_ROOT<xxx>` | `<値>\siwave.exe` |
| Icepak | `AWP_ROOT<xxx>` | `<値>\Icepak\bin\icepak<yy.r>win64.bat` |

- `<xxx>` は年の下 2 桁とリリース番号です（2024.1 → `241`、2025.2 → `252`）。
- `<yy.r>` は Icepak のバッチファイル名のバージョンです（2024.2 → `24.2`）。プルダウンでは `2024.2` と表示します。
- プルダウンには、インストール済みのバージョンだけを表示します。

ファイルの種類ごとの選択候補は次のとおりです。

- 2024.1 より前の AEDT ファイル: インストール済みの 2024.x 以前のみ（2024.1 より前の AEDT ファイルは 2025.1 以降で開けません）
- 2025.1 以降の AEDT ファイル: インストール済みの 2025.1 以降のみ
- 2024.1〜2024.2 の AEDT ファイル: インストール済みの全バージョン
- Icepak: インストール済みの 2024.2 以前のみ（Icepak は 2024.2 でリリース終了）
- SIwave: インストール済みの全バージョン

既定値は、ファイルのバージョンがインストールされていればそれです。インストールされていない場合は、ファイルが 2024.2 以前なら 2024.2 以前でインストール済みの最も高いバージョン、それ以外はインストール済みの最も高いバージョンを選びます。

ファイルからバージョンを読めない場合は、プルダウンと **Launch** が無効になります。候補がない場合は、プルダウンが無効になり、ツールチップに理由を表示します。

## ビルド

- .NET 10（`net10.0-windows`）
- Visual Studio または `dotnet build` でビルドできます。

```powershell
dotnet build .\aedt-launcher\aedt-launcher.csproj -c Release
```

### 単一ファイルとしての発行

依存 DLL をまとめた単一の実行ファイルとして配布するには、`dotnet publish` を使います。

```powershell
dotnet publish .\aedt-launcher\aedt-launcher.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Platform=x64 -o .\publish
```

出力フォルダには `aedt-launcher.exe` が作られます。環境変数はシステムから取得するため、設定ファイルを編集する必要はありません。

実行先には .NET 10 Desktop Runtime が必要です。ランタイムを同梱する場合は `--self-contained true` を指定します（出力サイズは大きくなります）。

## 依存パッケージ

- [SharpCompress](https://github.com/adamhathcock/sharpcompress) 0.50.12（Tar / GZip の読み取りと展開に使用）

## ライセンス

本プロジェクトは MIT ライセンスで提供されます。詳細は [LICENSE](./LICENSE) を参照してください。
