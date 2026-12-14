# 機能別ドキュメント

SamiVRCBlocks-Avatar の各コンポーネントの使い方です。パッケージ全体の導入は [../README.md](../README.md) を先に読んでください。

コンポーネントは **Add Component** → **SamiVRCBlocks-Avatar** → **`SB …`** から追加します。

## ドキュメントがある機能

| # | 機能 | ひとこと | 詳細 |
|---|------|----------|------|
| 01 | ResizableSyncParameters | 同期パラメータの範囲と分解能を抑えて Bit 数を減らす | [01](features/01-resizable-sync-parameters.md) |
| 02 | WorldFix | 指定オブジェクトをワールド空間に固定する | [02](features/02-world-fix.md) |
| 03 | GameObjectResetter | ビルド時に有効状態・位置・回転・スケールをリセットする | [03](features/03-game-object-resetter.md) |
| 04 | ParameterSmoothing | Animator パラメータをスムージングする | [04](features/04-parameter-smoothing.md) |
| 05 | ExtendedParameters | パラメータ追加用プレハブをアバター直下へ配置する | [05](features/05-extended-parameters.md) |
| 06 | AudioClipReplacer | Play Audio / AudioSource の音源をビルド時に差し替える | [06](features/06-audio-clip-replacer.md) |
| 07 | PreventDuplicateObjects | 同じ id の重複オブジェクトをビルド時に警告・削除する | [07](features/07-prevent-duplicate-objects.md) |
| 08 | InverseBoneProxy | 通常の Bone Proxy とは付与先が逆のプロキシ | [08](features/08-inverse-bone-proxy.md) |
| 09 | FixHandVector | 手の先端・甲方向に合わせてオブジェクトの回転を補正する | [09](features/09-fix-hand-vector.md) |
| 10 | TuningObject | チューニング用ギズモ表示とオフセット適用 | [10](features/10-tuning-object.md) |
| 11 | LinkedTransform | 複数 Transform / Humanoid ボーンを重み付きでブレンド（主にエディタ用） | [11](features/11-linked-transform.md) |
| 12 | RemapPosition | ソース位置に倍率をかけた位置へターゲットを動かす | [12](features/12-remap-position.md) |
| 13 | AxisToParameter | 軸まわりの回転角を Float パラメータとして取る | [13](features/13-axis-to-parameter.md) |
| 14 | SnappedParameter | Float を n 分割スナップし、スムージング値も出力する | [14](features/14-snapped-parameter.md) |
| 15 | ContactTracker | ContactSender 位置へ追従（複数は同一 DBT に統合） | [15](features/15-contact-tracker.md) |

## コンポーネントはあるが個別ドキュメント未整備

Inspector の説明とコード上の summary を正とします。新規ドキュメントは [FEATURE_TEMPLATE.md](FEATURE_TEMPLATE.md) をコピーして追加してください。

| 機能 | ひとこと |
|------|----------|
| ControllableHumanoid | ボーンの親子間に Transform を割り込ませる |
| FixDummyParameter | 1 フレーム即時遷移用ダミー Bool の遷移条件をアバター側に揃える |
| ObserveParameterValueChange | パラメータが閾値間隔をまたいだとき `_ValueChanged` トリガーを立てる |
| PackageVersionChecker | 指定パッケージの要求バージョンと実バージョンを照合する（ビルド時に削除） |
| ReplaceGrabHand | AvatarDescriptor の掴み用コライダーを別 Transform へ付け替える |
| DominantHandOption | 利き手に合わせて Bone Proxy / FixHandVector / Transform を切り替える |
| CustomizeColor | 選んだ色をマテリアル・パーティクルへ反映してビルド時に焼き込む |
