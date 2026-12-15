# Security Advisory 対応手順（GitHub 操作・一般版）

コード修正の中身ではなく、「いつ・どこで・何をクリックするか」の手順をまとめたもの。
個別の脆弱性の内容は書かない（個別の内容は別の `_*.md` に置く）。

## 全体の流れ

```
[0] 修正前の準備 → [1] 修正を作る → [2] リリース → [3] Advisory 更新 → [4] Publish → [5] 後片付け
```

## 0. 修正前にやること

- [ ] Advisory を開いて内容を確認する
  - GitHub のリポジトリ > **Security** タブ > **Advisories** > Draft を選択
- [ ] 公開してよいもの / いけないものを意識する
  - 公開OK: 悪用の余地がほとんどない通常バグ（通常の Issue にする）
  - 公開NG（Publish まで）: Advisory の詳細、PoC、具体的な攻撃例
- [ ] 修正中に書かない場所を確認する（コミットメッセージ、PR 説明、Issue、コード内コメント、テスト名）
  - 書いてよい例: 「入力の検証を強化する」「引数を適切にクォートする」など中立的な表現
  - 避ける例: 脆弱性の種類や攻撃手順を直接書いた表現、PoC の文字列

## 1. 修正を作る（どちらかを選ぶ）

### A. 公開リポジトリで普通に修正する（簡単・推奨）

小規模で、悪用にユーザー操作が必要な場合などは、これで十分。

1. ブランチを作って修正・テスト追加（ローカルで `dotnet test`）
2. コミットメッセージは中立的な表現にする
3. main にマージしたら、**すぐに** [2] のリリースに進む
   - 修正の差分を見れば脆弱性が推測できるため、マージからリリースまでを空けない

### B. Temporary private fork で修正する（差分も非公開にしたい場合）

1. Draft Advisory の画面で **Start a temporary private fork** をクリック
2. 作成されたフォークをクローンし、ブランチを作って修正・push
   - この非公開フォークでは **GitHub Actions が動かない**（CI は動かない。ローカルでテストする）
3. Advisory 画面の **Compare & pull request** → PR を作成
4. 問題なければ、Advisory 画面から PR をマージする（公開リポジトリの default branch に入る）
5. すぐ [2] に進む

## 2. リリース

- [ ] 修正が main に入っていることを確認
- [ ] バージョンを決める（現行最新の次。通常はパッチ番号を上げる）
- [ ] `v*` タグを push する（`release.yml` が `v*` タグで動いてビルド・リリースを作る）
- [ ] Releases に zip が付いていることを確認
- [ ] 実際に配布物を起動し、通常の動作に問題がないことを確認
- [ ] 修正対象の問題が再現しなくなっていることを確認

## 3. Advisory を更新する

Draft の画面で **Edit advisory**（または Edit）から変更する。

- [ ] **Patched versions** に修正バージョンを入れる
- [ ] **Affected versions** の範囲を確認する（いつから影響するか分かれば `>= x, <= y` に絞る）
- [ ] **Severity / CVSS** を確認する（CVSS 計算機で調整可能）
- [ ] Description 内の未記入箇所（修正バージョンなど）を埋める
- [ ] 必要なら Credits を追加する
- [ ] 必要なら **Request CVE** をクリックする（任意。CVE が不要なら押さない）
  - 発行まで数日かかることがある。CVE 待ちで Publish を遅らせる必要はない

## 4. Publish

- [ ] Draft 画面の **Publish advisory** をクリックする
  - 確認ダイアログが出る。**公開後は非公開に戻せない**ので、本文を最終確認する
- [ ] 公開後、Security > Advisories に表示されることを確認する
- [ ] 必要なら、公開 Issue や README の注意書きからリンクする

## 5. 後片付け

- [ ] 関連する公開 Issue は、コミットまたは PR に `Fixes #<番号>` を入れて閉じる（プロジェクトの規約）
- [ ] 一時フォークを使った場合、Publish 後に自動で閉じられる（残っていれば削除）
- [ ] `memo/_*.md` は Git 管理外なので、不要になったら手元で整理する
- [ ] （任意）リリースノートに「Security fix」と Advisory へのリンクを書く

## よくある疑問

- **対応しないとペナルティはある？** なし。Draft は非公開のまま残る。
- **Publish を忘れたら？** 何も起きない。ただし利用者は脆弱性を知らされないので、修正リリース後は早めに Publish する。
- **Draft を消したくなったら？** Draft 画面の **Close / Delete**（公開前なら破棄できる）。
- **CLI で状態を見たい**:
  - `gh api repos/ngkazu/aedt-launcher/security-advisories/<GHSA-ID> --jq '{state,severity,vulnerabilities}'`
  - 一覧: `gh api repos/ngkazu/aedt-launcher/security-advisories --jq '.[] | {ghsa_id,state,summary}'`
