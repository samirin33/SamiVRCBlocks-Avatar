# ContactTracker

## 概要

**ContactReceiver**（Advanced Parameters の SenderLocalPosition）で任意の **ContactSender** の位置を読み取り、このオブジェクトをその位置へ **VRC Position Constraint** で追従させるコンポーネントです。
ビルド時に `ContactTracker` プレハブの機構（X/Y/Z リグ・Receiver）を付与し、同一アバター上の複数インスタンスは **パラメーターを分けたうえで 1 つの Direct BlendTree** にまとめます。
Constraint の有効/無効とスムージングはアニメーションで操作でき、ビルド時に生成先のパスへ書き換えます。

## 追加方法

- **Add Component** → **SamiVRCBlocks-Avatar** → **SB ContactTracker**
- 追従させたいオブジェクト（アバタールート自身以外）にアタッチします。
- VRChat SDK **3.10.6 以上**（Contact Advanced Parameters）が必要です。

## 使い方

### 基本手順

1. 追従させたいオブジェクトに ContactTracker をアタッチ
2. **Collision Tag プリセット** で検出したい Sender を選ぶ（必要なら追加タグも）
3. 必要なら Receiver の形状・Allow Self / Others / Local Only を調整
4. **パラメーター ID** を必ず指定する（アバター内で重複させない）
5. **Advanced Parameters** / **Material Contacts** を必要に応じて選択（予約名はコピー可）
6. **Constraint 有効** と **スムージング** を設定（アニメーションでも操作可能）

### オプション・設定

| 項目 | 説明 | アニメーション |
|------|------|----------------|
| Collision Tag プリセット | VRChat 組み込みタグ（Head / Hand L など）。Custom なら追加タグのみ | - |
| 追加 Collision Tags | プリセットに足すタグ。Custom 時は必須 | - |
| 形状 / 半径 / 高さ / サイズ | Contact Receiver の形状 | - |
| Allow Self / Others | 自身・他プレイヤーの Sender を検出するか | - |
| Local Only | ローカルのみ Contact を動かす | - |
| パラメーター ID | `SB/ContactTracker/` の後ろ。**必須**。アバター内で一意に | - |
| Advanced Parameters | SenderType / SenderLocalPosition 等。追従には SenderLocalPosition が必須（自動オン） | - |
| Write to Shaders | Material Contacts を有効化 | - |
| Write Collision Tags | Material Contacts にタグ情報も含める | - |
| Shader Parameter Override | シェーダー用名の上書き（空なら Animator 用と同じ） | - |
| Target Renderers | Material Contacts の書き込み先（最大 4） | - |
| Constraint 有効 | オフで Position Constraint を止める | 可 |
| スムージング | 大きいほどゆっくり追従する | 可 |

Inspector の「予約パラメーター」から名前のコピーと、アバター FX Animator への追加（行ごと／まとめて）ができます。「予約シェーダープロパティ」は名前のコピーのみです。

**マニュアル生成**ボタンで、ビルド前に Absolute な Animator（`Assets/Generated/SamiVRCBlocks/ContactTracker/`）と `ContactTracker_Module`（MA Merge Animator）を書き出せます。機構プレハブの展開はビルド時のみです。

エディタでコンポーネントを選択すると、Contact 形状に合わせたギズモを表示します。ワールド空間での大きさは VRChat Contact の上限（半径 3m / 各辺・高さ 6m）でクロップされます。

### アニメーション

| コンポーネントのプロパティ | 書き換え先 |
|----------------------------|------------|
| `constraintActive` | 生成した VRC Position Constraint の `IsActive` |
| `smoothingFactor` | 生成した VRC Position Constraint の `SmoothingFactor` |

## ビルド時の挙動

### Generating フェーズ（Modular Avatar の前）

1. 各 ContactTracker 配下へプレハブ機構を展開（Animator / Merge Animator は付けない）
2. パラメーター接頭辞を `SB/ContactTracker/{ID}` に解決（未設定・重複はスキップ）
3. ContactReceiver / Position Constraint に設定を反映（SenderLocalPosition は常にオン）
4. アバター直下 `ContactTracker_Module` に **1 つ** の MA Merge Animator（FX・Absolute）を置き、全インスタンスの BlendTree を 1 つの Direct BlendTree にまとめる

### Optimizing フェーズ（Modular Avatar の前）

VRCFury 等が後から足したアニメーションも同じ規則で書き換え、コンポーネント自身を削除します。

内部パラメーター（`SB/ContactTracker/...` および `_SenderLocalPositionX/Y/Z` 等）は同期しません。

## 注意事項

- パラメーター ID が未設定、または他の ContactTracker と重複するとスキップされます。
- Collision Tag が空のままビルドするとスキップされます。
- アバタールート自身には付けられません。
- Local Only のときは他プレイヤー環境では追従しません。
- プレハブ（`Packages/com.github.samirin33.samivrcblocks-avatar/Runtime/Components/ContactTracker/Prefab/ContactTracker.prefab`）が見つからないとエラーになります。
- Contact のワールドサイズ上限は半径 3m・寸法 6m です。ギズモも同じ上限でクロップして表示します。

## 関連

- [AxisToParameter](13-axis-to-parameter.md) … Contact の SenderLocalPosition を角度取得に使う
- [RemapPosition](12-remap-position.md) … Position Constraint のビルド時生成とアニメーション書き換え
- [WorldFix](02-world-fix.md) … ワールド基準・スケール固定
