# GTA6Presence

DiscordにGTA6をプレイ中っぽい表示を出すだけのやつです。

`GTA6.exe` を起動すると「Grand Theft Auto VI」とロゴ、起動してからの経過時間が表示されます。
終了したい時はタスクトレイのアイコンを右クリックしてください。

## 使い方

まだexeは置いてないので、PowerShellでビルドしてください。

```powershell
.\build.ps1
```

`dist/GTA6.exe` ができるので、Discordのデスクトップ版を起動した状態で実行すればOKです。
Application IDは設定済みです。

表示されない場合はDiscordの
`ユーザー設定 > アクティビティのプライバシー`
から、現在のアクティビティを共有する設定がオンになっているか確認してください。

Discordを後から起動しても勝手に再接続します。

ロゴはRockstar Games公式サイトの素材を使っています。
