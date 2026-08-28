# GTA6 Discord Presence

`GTA6.exe` を起動している間、Discordに次の内容を表示します。

- プレイ中: **Grand Theft Auto VI**
- Developer Portalに登録したApp Icon
- EXE起動時からの経過時間

## 初回設定

1. [Discord Developer Portal](https://discord.com/developers/applications) で **New Application** を押します。
2. 名前を正確に `Grand Theft Auto VI` にします。
3. **General Information > App Icon** に `assets/poster_logo.png` をアップロードします。
4. 同じ画面の **Application ID** をコピーします。
5. このビルドにはApplication ID `1542902680295448686` が組み込み済みなので、`dist/GTA6.exe` を起動します。
6. Discordの **ユーザー設定 > アクティビティのプライバシー** で、現在のアクティビティを共有する設定をオンにします。

初回から `GTA6.exe` の起動だけで接続します。アプリはタスクトレイに常駐します。終了・設定変更・再接続はトレイアイコンの右クリックから行えます。

`Rich Presence画像キー` は通常は空欄で構いません。空欄ならDeveloper PortalのApp Iconが使われます。

## ビルド

PowerShellで次を実行します。

```powershell
.\build.ps1
```

出力: `dist/GTA6.exe`

## トラブルシューティング

- Discordのブラウザ版ではなく、Windowsデスクトップ版を起動してください。
- Discordを後から起動した場合も最大30秒で自動再接続します。
- 表示されない場合、Discordのアクティビティ共有設定とApplication IDを確認してください。
- 接続ログ: `%LOCALAPPDATA%\GTA6Presence\presence.log`

ロゴ素材はRockstar Games公式サイトの公開素材です。第三者への配布時は権利表記・利用条件を確認してください。



1542902680295448686  これを設定