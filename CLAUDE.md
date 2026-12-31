# A light snack

## Deploying

`Tools/Deploy/deploy.sh` puts the last commit online for Mac, for everybody, at https://download.522.games/A-Light-Snack-mac.zip.
Run it when August asks for a deploy, or agrees to one you suggest. Commit first: it leaves out edits that are not committed.
It takes a few minutes, so run it in the background. It is done when it prints "Online". To go back:
`Tools/Deploy/deploy.sh <older commit>`.

`Tools/Deploy/deploy_windows.sh` does the same for Windows (https://download.522.games/A-Light-Snack-windows.zip), also on the
Mac. `Tools/Deploy/deploy_web.sh` puts the version for browsers at https://alightsnack.522.games, where the play button on
522.games goes. The three are deployed separately. The Mac cannot try the Windows version: have it tried on August's Windows PC after.
Never build on GitHub Actions: it costs too much.

The page of the game on 522.games is in the repo `Augustalex/fttg`. The version from the game jam on itch.io stays as it is.

## Play time

`Assets/Scripts/Core/PlayTime.cs` counts how long the game is played, as `a-light-snack`; in a browser, the script in
`Assets/WebGLTemplates/LightSnack/index.html` does it. The setting is "share play time" on the settings page of the menu.
The rules, and where the shared files come from, are in `play/README.md` in the repo `Augustalex/fttg`.
