# Build and deploy Mark Six

[README](README.md) · [Player and development guide](GUIDE.md)

[Play Mark Six](https://iamtlcs.github.io/unity-mark-six/) · [Check deployments](https://github.com/iamtlcs/unity-mark-six/actions/workflows/pages.yml)

Every push to `main` publishes the committed `Build/Web` directory to GitHub Pages. Build Unity locally after changing the game, then commit the generated player and source together. Documentation-only changes can reuse the existing player.
The [Git deployment opt-out](vercel.json) prevents the existing Vercel integration from deploying new pushes. GitHub Pages is the only deployment target.

## 1. Build the Web player

Run commands from the repository root. For a Unity build, use Windows with **Unity 6000.7.0f1** and **Web Build Support** installed. Both build scripts expect Unity under `C:\Program Files\Unity\Hub\Editor\6000.7.0f1`. Save the scene and close the project in the Editor before running either script.

In PowerShell, run

```powershell
.\BuildWeb.cmd
if ($LASTEXITCODE -ne 0) { throw "Web build failed. Check WebBuild.log" }
tar.exe -tf Build/MarkSix-Web.zip
```

[BuildWeb.cmd](BuildWeb.cmd) invokes [StudioBuild.Web](Assets/Editor/StudioBuild.cs). Look for `MARK SIX WEB BUILT` in `WebBuild.log`. The ZIP should contain `index.html`, `Build/Web.wasm`, the loader, framework, data file and `StreamingAssets/` at the expected paths. The Unity menu **Mark Six → Build Web player** generates the player only. The script also creates the ZIP.

## 2. Test before publishing

Serve the standalone player with Python 3. On Windows, run

```powershell
py -3 -m http.server 8765 --bind 127.0.0.1 --directory Build/Web
```

Open [localhost](http://127.0.0.1:8765/) in a WebGL 2 browser. Select a ticket, switch between 繁中 and English, and confirm the selection survives. Start the draw and check that sales close, six numbers and the extra ball appear, and the prize panel opens. Stop the server with Ctrl+C.

## 3. Publish to GitHub Pages

Stage your source changes and the complete Web player. Check the staged files before committing.

```sh
git add -A -- Build/Web
git diff --cached --stat
```

Commit and push your branch, then merge into `main`. The [Pages workflow](.github/workflows/pages.yml) checks for missing or empty game files and publishes only `Build/Web`. The ZIP is optional for offline sharing. No release, Node.js installation or Unity credentials are needed on GitHub.

Open **Actions → Deploy Mark Six Web**, check the deployed commit, and repeat the draw test on the [live site](https://iamtlcs.github.io/unity-mark-six/). To redeploy the current player, choose **Run workflow** on `main`. For a new repository, set **Settings → Pages → Source** to **GitHub Actions** first.

## 4. Build for Windows

Switch the Unity build profile back to Windows if needed, then close the Editor. Run `.\Build.cmd` in PowerShell. Confirm `MARK SIX BUILT` in `Build.log` and `PLAYER CHECK PASS` in `Player.log`. Launch `Build/MarkSix.exe` and keep the accompanying data folder, runtime files and libraries together. Exclude the Web directory and release ZIP from a Windows-only package.

## Troubleshooting

- **Old game** — Check that the deployed commit includes the rebuilt `Build/Web` files. Reload the page with the browser cache disabled.
- **Missing files** — Run `BuildWeb.cmd` again, stage the entire Web player and check the failed workflow step for the filename.
- **Rollback** — Revert the faulty changes together with their generated player files. Test the restored version and merge it into `main` to redeploy.
