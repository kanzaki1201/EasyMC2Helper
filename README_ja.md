# Easy MC2 Helper

English: [README.md](README.md)

[MagicaCloth 2](https://assetstore.unity.com/packages/tools/physics/magica-cloth-2-242307) 用エディタ拡張:クロス設定・コライダー・参照・PreBuild データを丸ごとひとつのアセットに保存し、Prefab が壊れても再インポートしてもワンクリックで復元できます。

- バインディングマップ:セットアップ全体(コンポーネント、シミュレーションパラメータ、コライダー、参照、Reduction 設定、PreBuild)をアセットに保存し、あとから復元 — Prefab 参照切れ・再インポート後もOK
- PreBuild データの作成・切り替えをコンポーネントごとに管理
- レンダラー / ルートボーン / コライダーをクロスコンポーネントへ一括アサイン
- おまけ:ヒューマノイドボディコライダー自動生成(部位ごとに Sphere/Capsule、半径・長さ調整、指コライダー対応)
- おまけ:コライダー一括編集 — サイズ、対称モード、カプセル方向、左右対称コピー

## 動作環境

- Unity 2021.3 以降
- [MagicaCloth 2](https://assetstore.unity.com/packages/tools/physics/magica-cloth-2-242307) を `Assets/MagicaCloth2` にインポート済みであること(別売り・必須)

> ※MagicaCloth 2 は VRChat アバターでは動作しません(PhysBones のみ対応のため)。本ツールも VRChat アバター用途では使用できません。

## インストール

**Booth (unitypackage):** ダウンロードした `.unitypackage` をプロジェクトにインポートします。 <!-- VERIFY: Booth item URL -->

**Unity Package Manager (git URL):**

```text
https://github.com/kanzaki1201/EasyMC2Helper.git
```

## 使い方

`Tools > Easy MC2 Helper` を開き、キャラクターのルートを割り当ててタブを操作します。

マニュアル: <https://kanzaki1201.github.io/malloc_public/EasyMC2Helper/quickstart>

## ライセンス

MIT — [LICENSE.md](LICENSE.md) 参照。
無料+投げ銭:役に立ったら Booth ページでブーストしていただけると開発の励みになります。

## フィードバック

不具合報告・要望: <https://github.com/kanzaki1201/malloc_public/issues>
