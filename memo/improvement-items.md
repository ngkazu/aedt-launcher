# aedt-launcher 改善項目

対象: `aedt-launcher/` (WPF / .NET 10, `net10.0-windows`)

## 複数ファイル指定時に最後の1件しか表示されない (#3)

- 場所: `MainWindow.xaml.cs` の `checkFile(string[])`
- 内容: ループ内で毎回テキストボックスを上書きしているため、最後のファイルの結果だけが残る。
- 影響: 複数ファイルをドロップ/引数指定したときに、先頭のファイルの情報が見えない。
- 終了フラグ: [ ]
- 対応方針（検討済み）:
  - File Name の TextBox を読み取り専用の ComboBox（`IsEditable="False"`）に変更し、表示はフルパスにする。
  - ドロップされた全ファイルの検出結果を保持し、選択に応じて Type、Version、Launch/Extract の対象を切り替える。既定は先頭のファイル。
  - ファイルごとの検出結果と展開状態（`IsExtracted`）を保持できるように `FileClass` を整理する。
  - フルパスは ComboBox の幅に収まらないため、表示幅を超える場合はツールチップで全体を表示する。
  - 作業は `main` から `fix/3-multiple-files` で行い、PR で `Fixes #3` とする。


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


