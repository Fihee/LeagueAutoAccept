# League Auto Accept

A Windows app that accepts your League of Legends queue and handles champ select for you.

![Home screen](screenshot.png)

## Credits

**The original League Auto Accept was made by Artem ([sweetriverfish](https://github.com/sweetriverfish)): [sweetriverfish/LeagueAutoAccept](https://github.com/sweetriverfish/LeagueAutoAccept).**

This is a modified version. The auto accept and champ select logic that everything here runs on comes from that project. If you like this app, please star the original.

What this version adds: a new graphical interface, picks per role with backups, a rune maker, skin selection, League's own select sounds, and images that load from disk.

## Features

- Accepts the queue automatically
- Picks and bans per role, with a backup for each
- Sets your runes, summoner spells and skin
- Arena options, including bravery and crowd favourites
- Sends chat messages when champ select starts
- Adjustable delays for picking, banning and locking in
- A first-start tour and a How to page
- English and Taglish

Skins you don't own are skipped. Open League before choosing a skin to see only the ones you have.

## Build

You need Windows and the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0).

```powershell
dotnet publish "Leauge Auto Accept/Leauge Auto Accept.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

Run `publish/Leauge Auto Accept.exe`. Champion images and sounds are downloaded from [CommunityDragon](https://www.communitydragon.org/) the first time they are needed and kept in an `Assets` folder next to the app.

## Before you use it

- The app talks to the League client through its local API (LCU). The original author notes that this is not allowed on the Korean server and is a grey area elsewhere. Use it at your own risk.
- League Auto Accept isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games and all associated properties are trademarks or registered trademarks of Riot Games, Inc.

## License

MIT, copyright (c) 2021 Artem. See [LICENSE](LICENSE).
