# Build and deploy Mark Six

[README](README.md) · [Player and development guide](GUIDE.md)

**Unity builds the game locally. Vercel packages the Web player committed to Git.** If you change the game and push only the Unity source, visitors will still see the previous player.

| What changed | What to run | What to publish |
| --- | --- | --- |
| Unity scene, scripts, assets or Web template | `BuildWeb.cmd`, then the npm checks below | Commit the source and updated `Build/Web` together |
| Vercel integration in `web/`, `api/` or `vercel.json` | npm checks only | Commit the integration changes and any dependency updates |
| Windows player | `Build.cmd` | Distribute the executable with its companion files |
| GitHub Pages release | `BuildWeb.cmd` | Attach `Build/MarkSix-Web.zip` to a draft release before publishing |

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

For Vercel, use Node.js 24 and npm. Run each command only after the previous one succeeds.

```sh
npm ci
npm test
npm run build
```

The tests exercise the launch endpoint with simulated BotID verdicts. [The build script](web/build.mjs) copies the player into `dist/` and replaces the standalone startup code with the [Vercel entry point](web/vercel.js). Serving `dist/` alone cannot test the [launch function](api/launch.js). Use a Vercel preview deployment for that check.

## 3. Deploy to Vercel

**One-time setup.** Import the GitHub repository using the **Other** preset, root directory `./` and production branch `main`. Leave installation, build and output overrides off. [vercel.json](vercel.json) sets `npm ci`, `npm run build` and `dist`. No custom environment variables are required. Enable [Web Analytics](https://vercel.com/docs/analytics/quickstart) and [Speed Insights](https://vercel.com/docs/speed-insights/quickstart) in the project dashboard.

**Each update.** Review `git status --short`. Stage the intended source changes and, after a Unity rebuild, run

```sh
git add -A -- Build/Web
git diff --cached --stat
```

Keep `dist/`, `node_modules/`, the Windows player, release ZIP and local music out of Git. Commit the reviewed changes and push your branch. With Vercel Git integration enabled, check the preview before merging into `main` for production.

**Verify production.** Match the deployment commit to GitHub. Open the deployment URL and repeat the draw test. In browser network tools, confirm `POST /api/launch` returns 200 and `/Build/Web.wasm` loads as `application/wasm`. Check both monitoring dashboards after visits. The integration uses default metrics and sends no custom ticket, draw or music events.

## 4. Optional release targets

### GitHub Pages

Set **Settings → Pages → Source** to **GitHub Actions**. Create a draft release for the tested commit, attach `Build/MarkSix-Web.zip` with that exact filename, then publish. The [Pages workflow](.github/workflows/pages.yml) runs on release publication and skips releases without that asset. Check **Actions → Deploy Mark Six Web** for the deployed URL. Pages uses the standalone player without Vercel services.

### Windows

Switch the Unity build profile back to Windows if needed, then close the Editor. Run `.\Build.cmd` in PowerShell. Confirm `MARK SIX BUILT` in `Build.log` and `PLAYER CHECK PASS` in `Player.log`. Launch `Build/MarkSix.exe` and keep the accompanying data folder, runtime files and libraries together. Exclude the Web directory and release ZIP from a Windows-only package.

## Troubleshooting

| Symptom | Check |
| --- | --- |
| Old game after deployment | Verify the deployed commit includes the rebuilt `Build/Web` files. Check the production branch and reload the page. |
| Unity bootstrap missing during npm build | Compare the startup script in `Build/Web/index.html` with the marker in `web/build.mjs`. Update the Web template and packager together. |
| Launch returns 403 or 503 | A 403 indicates a bot verdict. A 503 indicates verification failed. Check Vercel function logs and [BotID setup](https://vercel.com/docs/botid/get-started). Basic protection covers the launch request only. Static files remain public. |
| Release needs to be rolled back | Revert the faulty change together with its generated player files, rerun the checks and merge the revert into `main`. For Pages, publish a new release with the last known-good ZIP. |
