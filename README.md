# Mark Six

[**Play in browser · local server**](http://127.0.0.1:8765/) · [Web setup](#web-player)

[![Mark Six draw showing the first two balls and the extra ball](Preview/MarkSix.webp)](Preview/MarkSix.mp4)

[**Watch the full draw preview with sound**](Preview/MarkSix.mp4) · 35 seconds · MP4

## 繁體中文（香港）

預設以繁體中文顯示。按右上角的 **English** 或 **繁中** 可隨時切換語言，已選號碼及本期彩票會保留。

按 **投注** 選擇號碼，或按 **電腦票** 隨機選號。單式選 6 個號碼，複式選 7 個或以上。選好倍數後，核對注數及投注額，再按 **確認模擬投注**。攪珠前可在 **我的彩票** 刪除彩票。按 **開始攪珠** 後即截止售票。攪珠完畢後，可在 **獎金分配** 查看頭獎至七獎的中獎注數及每注派彩。

本遊戲只供模擬，並非真實投注。用語參考香港賽馬會的[六合彩投注方式](https://special.hkjc.com/e-win/zh-HK/betting-info/marksix/types-of-entry/)及[中獎資格](https://special.hkjc.com/e-win/zh-HK/betting-info/marksix/prize-qualification/)。

## Getting started

The interface defaults to Hong Kong Traditional Chinese. Select **English** at the top right to switch languages. The browser and desktop player remember their preferences separately.

Open **Build/MarkSix.exe** in Windows, or add this folder in Unity Hub using **Unity 6000.7.0f1**. Open **Assets/Scenes/MarkSix.unity**, press Play and click **Start draw**. Keep the player together with the rest of the Build folder.

## Web player

Use a browser with WebGL 2 enabled. On Windows, install Web Build Support for Unity 6000.7.0f1. With the Editor closed, run `BuildWeb.cmd` to generate `Build/Web` and `Build/MarkSix-Web.zip`. Alternatively, switch the active build profile to Web and choose **Mark Six → Build Web player** in Unity. Switch back to Windows before building the desktop player.

Serve the generated folder over HTTP. For example, from the project root with Python 3 installed, run

```sh
python3 -m http.server 8765 --bind 127.0.0.1 --directory Build/Web
```

[Open the local player](http://127.0.0.1:8765/). Use **Fullscreen** to expand the game. Landscape orientation gives the controls more room. Click **Local music** and choose a track from your device before starting a draw. The browser plays the file locally without uploading it. Music follows pause, mute and the volume slider in Debug. The web package includes the machine sounds and excludes the local song recording.

### Vercel

Import the GitHub repository with the **Other** preset, root directory `./` and production branch `main`. Leave build, install and output overrides off. No custom environment variables are required. [vercel.json](vercel.json) runs `npm ci` and `npm run build` to package the committed `Build/Web` player in `dist`. Leave the output override off so Vercel serves `dist` rather than the standalone player. The fixed filenames require cache revalidation after each deployment.

After changing the game, run `BuildWeb.cmd` and commit the updated `Build/Web` files alongside the source. Vercel deploys the committed player without running Unity. The Windows executable, release ZIP and local music stay outside the published directory.

Enable [Web Analytics](https://vercel.com/docs/analytics/quickstart) and [Speed Insights](https://vercel.com/docs/speed-insights/quickstart) in the Vercel project dashboard. After deploying, open the production URL and check both dashboards. The integration uses default page and performance metrics. It records no custom events for tickets, draws or music.

[BotID Basic](https://vercel.com/docs/botid/get-started) checks `POST /api/launch` before the Vercel player receives its launch settings. A bot verdict returns 403 and a verification failure returns 503. The launch check requires a Vercel deployment for live verification. Static Unity files remain public. The standalone player and GitHub Pages do not use these services.

### GitHub Pages

After the workflow is on the default branch, set **Settings → Pages → Source** to **GitHub Actions**. Attach `Build/MarkSix-Web.zip` to a draft release before publishing it. The release workflow deploys only the Web player. Check the deployment URL in Actions. For this repository the expected path is `https://iamtlcs.github.io/unity-mark-six/`. This approach uses the locally built player and requires no Unity credentials on GitHub.

## Controls

| Input | Action |
| --- | --- |
| Space or Enter | Start, pause, resume or open a fresh round |
| R | Reset the machine and clear this round’s tickets |
| C or the camera name | Cycle through shots |
| 1–6 | Director, studio, chamber, overhead, rail, orbit |
| 7 | Inspect the loading tubes. Press 1 to return to the Director. |
| Right drag and wheel | Orbit and zoom |
| 1× button | Cycle through normal, double and quadruple speed |
| H | Hide or show the overlay |
| M | Mute or unmute |
| F2 | Toggle machine controls |
| Esc | Close the panel or quit the Windows player |

The left rail fills from the center outwards. The right rail holds the extra ball. The bottom strip lists numbers in draw order.

## Simulated tickets

Open [Tickets](Preview/Buy.jpg) before starting. Choose six numbers for a single or seven to 49 for a multiple. Quick pick replaces your selection with the same number of random picks, with a minimum of six. A multiple covers every six-number subset. For example, eight numbers make 28 lines at HK$10 each or HK$5 each with the half-unit option. Copies repeat the entire selection. Add more slips for different selections.

Review or delete purchases in [My slips](Preview/Tickets.jpg). Starting locks sales, including simulated public sales. The [prize panel](Preview/Pool.jpg) reports winning units, dividends, total winnings and net return. A half unit pays half the dividend. Reset and New round discard the current book. All amounts are fictional and stored in memory only.

The [HKJC entry guide](https://is.hkjc.com/aosbs/help/en/mk6_guide.html) provides the seven match categories, 54% fund, fixed awards, snowball deduction, top three splits and first division minimum. This simulation starts with 2.4–12 million public lines and adds sales every 0.75 seconds. Public wins are sampled jointly as independent uniform full-unit lines after the draw. A random HK$0–30 million bonus goes to first division. The model rounds top dividends down to dollars and omits cross-division adjustments and carryovers. Minimum and fixed payouts can require simulated subsidies. Machine seeds reproduce the balls only.

The [debug panel](Preview/Tune.jpg) changes pressure, intake suction, clearing jet strength and rail drag live. Initial mixing applies at the next start. Pickup delay applies when the next ball settles. Tuning persists across rounds until restored or the app exits.

## How it works

The [five clear tubes](Preview/Rack.jpg) always load in numerical order from bottom to top. From left to right they hold 1–10, 11–20, 21–30, 31–40 and 41–49. The last tube has an empty space at the top. The Director shows the rack for two seconds at normal speed before the common gate opens. Mixing starts after release.

The custom 120 Hz solver tracks position, velocity, orientation and spin. The intake opens after mixing. Airflow acts on balls near its mouth until one enters the bore. When two or more balls crowd the empty holder for 0.38 seconds, a 0.15-second side jet lifts one side of the cluster. The vacuum also cycles off during longer stalls. The sensor closes the intake and starts the motor. Only the piston follows a timed stroke. The ball rides its moving surface, crosses the bridge under an air jet and encounters a diverter at the crown.

The race uses circular inner and outer boundaries, side walls, a divider and sphere contacts. Delivered balls remain in the simulation. A ball must slow down against the divider or another ball before its number appears. The rail camera uses nominal landing locations for framing. The solver never targets those locations or rotates numbers upright.

The acrylic surfaces use simplified collision boundaries and the air forces approximate the blower. This is an entertainment simulation. It has not been validated for fair lottery draws.

Select **Mark Six** in the scene to set air pressure, initial mixing time or camera. A seed of zero starts a fresh draw. Use a fixed nonzero seed to reproduce a run on the same build. The Director uses the front and overhead shots for mixing and a close-up for each landing. The overhead shot hides the outer shell, rack and race with the ExternalHardware layer.

## Source and builds

- **ArtSource/Studio.blend** contains the editable Blender assemblies. **ArtSource/Studio.py** generates the file in Blender 5.2 and exports the grouped mesh stream to **Assets/Resources/Studio.bytes**. Running it again overwrites both files. Keep manual modeling edits in a separate copy. To export from an edited copy, run only the final export block starting at the group-by-assembly comment with the project ArtSource folder assigned to `root`. Keep the collection prefixes and material names.
- **ArtSource/MakeMedia.py** synthesizes the sounds and generates the signage and number atlas with Python, Pillow, NumPy, SciPy and Windows fonts. The Unity project already includes these generated assets.
- **Assets/Studio.shader** applies stage lighting, reflections, acrylic, numbered ball surfaces and contact shading. The project uses Unity's built-in rendering pipeline and Direct3D 11 on Windows.
- **Mark Six → Rebuild studio from Blender export** recreates the scene and materials. Save custom scene edits separately before rebuilding. **Mark Six → Validate and render previews** checks pickup location, queue movement, settling and clearance from the imported stand geometry. It also runs 12 seeded draws to verify the loading order, release of all 49 balls, containment, unique results and rail positions, then saves the camera stills in Preview.
- **Build.cmd** builds the current saved scene and runs a headless player test. Close the project in Unity before running it. The editor also has a **Mark Six → Build Windows player** menu command.
- To regenerate the movie, run Unity with `-batchmode -quit -force-d3d11 -projectPath "%CD%" -executeMethod DrawPreview.Render` in the project directory, then run **ArtSource/Preview.py** with NumPy, SciPy and imageio-ffmpeg installed.

The machine layout and direction were informed by the supplied photo and [draw storyboard](https://www.youtube.com/watch?v=mvdWnSzWA4g). [Ball color groups](https://marksixinfo.com/en/stats) follow the Mark Six numbering scheme. All geometry, lettering layouts, synthesized sounds and runtime motion were created for this project.

## Draw music

**“Inkpot” by Shocking Blue**, written by Rob van Leeuwen. The local background track is a 23.04-second instrumental loop edited from [jojochen2008’s Mark Six music clip](https://www.youtube.com/watch?v=APJHp1ZmIj8). [Red Bullet’s official song page](https://www.youtube.com/watch?v=lAwiWIBOz24) credits the songwriter. The loop is an excerpt from a third-party upload. Its master recording and broadcast provenance are unverified.

Press Start draw for music. Click the on-screen credit to visit the clip. F2 adjusts music volume and M mutes all audio. Pause suspends playback. The track fades out when the draw finishes.

Unity reads a local WAV from `Music/Inkpot.wav` in the project root or beside the Windows executable. The recording is excluded from Git, player builds and the offline preview. Without it, machine sounds still work. Use an appropriately licensed recording for distribution.


### Hong Kong font

The UI uses subsets of [Noto Sans HK](https://github.com/google/fonts/tree/main/ofl/notosanshk) under the [SIL Open Font License](Assets/StreamingAssets/NotoSansHK-OFL.txt). After adding Chinese text, regenerate both font files with Python and fonttools by running `python ArtSource/HongKongFont.py "path/to/NotoSansHK[wght].ttf"`.
