# Mark Six

Open **Build/MarkSix.exe** in Windows, or add this folder in Unity Hub using **Unity 6000.7.0f1**. Open **Assets/Scenes/MarkSix.unity**, press Play and click **Start draw**. Keep the player together with the rest of the Build folder.

[Watch the 22-second preview](Preview/MarkSix.mp4). The [first ball at 0:15](Preview/FirstBall.jpg) shows where the rail passes in front of the silver stand. The preview cuts from that selection to the extra ball and uses an offline mix of the project sounds. A full live draw lasts about 71 seconds at normal speed.

## Controls

| Input | Action |
| --- | --- |
| Space or Enter | Start, pause, resume or draw again |
| R | Reload the rack |
| C or the camera name | Cycle through shots |
| 1–6 | Director, studio, chamber, overhead, rail, orbit |
| 7 | Inspect the loading tubes. Press 1 to return to the Director. |
| Right drag and wheel | Orbit and zoom |
| 1× button | Cycle through normal, double and quadruple speed |
| H | Hide or show the overlay |
| M | Mute or unmute |
| Esc | Quit the player |

The left rail fills from the center outwards. The right rail holds the extra ball. The bottom strip lists numbers in draw order.

## How it works

The [five clear tubes](Preview/Rack.jpg) always load in numerical order from bottom to top. From left to right they hold 1–10, 11–20, 21–30, 31–40 and 41–49. The last tube has an empty space at the top. The Director shows the rack for two seconds at normal speed before the common gate opens. Mixing starts after release.

The chamber runs at 120 Hz. Pulses of air lift the balls, and friction transfers spin during collisions with each other, the drum and the center column. The lift guides the nearest available ball to the top and aligns its number for display. On the curved rail, gravity and drag determine speed. The ball rotates with the distance it rolls and rebounds on contact with the divider or the previous ball. This is a visual simulation for entertainment. The airflow and mechanics are approximations.

Select **Mark Six** in the scene to set air pressure, initial mixing time or camera. A seed of zero starts a fresh draw. Use a fixed nonzero seed to reproduce a run on the same build. The Director uses the front and overhead shots for mixing and a close-up for each landing. The overhead shot hides the outer shell, rack and race with the ExternalHardware layer.

## Source and builds

- **ArtSource/Studio.blend** contains the editable Blender assemblies. **ArtSource/Studio.py** generates the file in Blender 5.2 and exports the grouped mesh stream to **Assets/Resources/Studio.bytes**. Running it again overwrites both files. Keep manual modeling edits in a separate copy. To export from an edited copy, run only the final export block starting at the group-by-assembly comment with the project ArtSource folder assigned to `root`. Keep the collection prefixes and material names.
- **ArtSource/MakeMedia.py** synthesizes the sounds and generates the signage and number atlas with Python, Pillow, NumPy, SciPy and Windows fonts. The Unity project already includes these generated assets.
- **Assets/Studio.shader** applies stage lighting, reflections, acrylic, numbered ball surfaces and contact shading. The project uses Unity's built-in rendering pipeline and Direct3D 11 on Windows.
- **Mark Six → Rebuild studio from Blender export** recreates the scene and materials. Save custom scene edits separately before rebuilding. **Mark Six → Validate and render previews** checks rail slip, orientation jumps, rebounds, settling and clearance from the imported stand geometry. It also runs 12 seeded draws to verify the loading order, release of all 49 balls, containment, unique results and rail positions, then saves the camera stills in Preview.
- **Build.cmd** builds the current saved scene and runs a headless player test. Close the project in Unity before running it. The editor also has a **Mark Six → Build Windows player** menu command.
- To regenerate the movie, run Unity with `-batchmode -quit -force-d3d11 -projectPath "%CD%" -executeMethod DrawPreview.Render` in the project directory, then run **ArtSource/Preview.py** with NumPy, SciPy and imageio-ffmpeg installed.

The machine layout and direction were informed by the supplied photo and [draw storyboard](https://www.youtube.com/watch?v=mvdWnSzWA4g). [Ball color groups](https://marksixinfo.com/en/stats) follow the Mark Six numbering scheme. All geometry, lettering layouts, synthesized sounds and runtime motion were created for this project.
