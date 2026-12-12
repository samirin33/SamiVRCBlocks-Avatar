# SamiVRCBlocks-Avatar

VRChat Avatar 3.0 向けに、アバターをビルドするときに動くコンポーネントをまとめたパッケージです。同期パラメータのビット削減、ワールド固定、位置リマップなど、ギミック作者がよく必要にする処理を Add Component から足せます。

## 必要環境

| 項目 | 条件 |
|------|------|
| Unity | 2022.3（VRChat 対応版） |
| VRChat Avatars | 3.7.0 以上 |
| NDMF | 1.14.7 以上 |
| Modular Avatar | 1.17.0 以上 |

有料のキーは不要です。処理はビルド時に行われ、元アセットはそのまま残ります。

## インストール

VPM リポジトリ: [https://samirin33.github.io/Samirin33VPM/](https://samirin33.github.io/Samirin33VPM/)

### VPM（推奨）

1. [VRChat Creator Companion](https://vcc.docs.vrchat.com/vpm/installation)（または ALCOM）を開く
2. **Settings** → **Packages** → **Add Repository**
3. `https://samirin33.github.io/Samirin33VPM/vpm.json` を追加する
4. プロジェクトのパッケージ一覧から **SamiVRCBlocks-Avatar** を入れる

### 手動（UPM / Git）

1. `Window` → `Package Manager` → `+` → `Add package from git URL`
2. `https://github.com/samirin33/SamiVRCBlocks-Avatar.git` を入力する

## 使い始め

1. アバター配下の任意の GameObject を選ぶ
2. **Add Component** → **SamiVRCBlocks-Avatar** → 使いたい **`SB …`** を追加する
3. Inspector の案内に沿って設定し、アバターをビルド（アップロード準備）する

うまく動いたかは、ビルド後の Avatar プレビューや Play モードで確認できます。各機能の手順は [機能別ドキュメント](docs/README.md) にあります。

## できること（抜粋）

| やりたいこと | コンポーネント |
|--------------|----------------|
| 同期 Bit を抑える | ResizableSyncParameters / SnappedParameter |
| オブジェクトをワールドに固定する | WorldFix |
| 位置を倍率付きで追従させる | RemapPosition |
| パラメータをなめらかにする / 変化を検知する | ParameterSmoothing / ObserveParameterValueChange |
| 手の向きや掴みコライダーを整える | FixHandVector / ReplaceGrabHand |

一覧と詳細は [docs/README.md](docs/README.md) を参照してください。

エディタ作業（Animator の時短、クリップ一括置換など）は姉妹パッケージ [SamiVRCBlocks-AvatarEditor](https://github.com/samirin33/SamiVRCBlocks-AvatarEditor) です。

## ライセンス

MIT License

<details>
<summary>ツールと AI アシスタント向けの資料</summary>

SamiVRCBlocks-Avatar は、VRChat アバター作者向けの NDMF / Modular Avatar ベースのビルド時コンポーネント集です。Unity エディタ上でコンポーネントを付け、アバタービルド時に Animator・Constraint・メニュー等を生成または書き換えます。ランタイム用 Udon スクリプトは含みません。

存在する理由: アバターギミックで繰り返す「同期ビット節約・ワールド固定・リマップ・パラメータ加工」を、再発明せず Add Component で足せるようにするためです。対象は Avatar 3.0 + NDMF + Modular Avatar 環境の作者です。

- 表示名: SamiVRCBlocks-Avatar
- パッケージ ID: `com.github.samirin33.samivrcblocks-avatar`
- 版: `package.json` の `version`（リポジトリ同梱時点）
- Unity: 2022.3 / 言語: C#（Editor + Runtime の EditorOnly コンポーネント）
- 依存: `com.vrchat.avatars` >= 3.7.0、`nadena.dev.ndmf` >= 1.14.7、`nadena.dev.modular-avatar` >= 1.17.0
- ライセンス: MIT / 著者: samirin33
- 状態: 公開・継続開発

最小の使い方: アバター配下に `SB ResizableSyncParameters` を追加し、同期したい Int/Float とビット数を登録してからアバターをビルドする。

リンク:
- 機能一覧: `docs/README.md`
- 機能テンプレ: `docs/FEATURE_TEMPLATE.md`
- リポジトリ: https://github.com/samirin33/SamiVRCBlocks-Avatar
- VPM: https://samirin33.github.io/Samirin33VPM/
- 姉妹: https://github.com/samirin33/SamiVRCBlocks-AvatarEditor

</details>
