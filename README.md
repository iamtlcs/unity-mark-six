# Mark Six · 六合彩

A Unity simulation of Hong Kong’s Mark Six draw. Watch 49 balls mix in the drum, then follow six winning numbers and one extra ball. All tickets and prizes are simulated.

[![Mark Six draw preview](Preview/MarkSix.webp)](Preview/MarkSix.mp4)

[**Play Mark Six · 開始遊戲**](https://iamtlcs.github.io/unity-mark-six/) · [Watch with sound · 35 seconds](Preview/MarkSix.mp4) · [Player guide](GUIDE.md) · [Build and deploy](DEPLOYMENT.md)

## 開始遊戲 · How to play

按 **開始攪珠** 即可觀看。想模擬投注，可先按 **投注** 自選號碼，或按 **電腦票** 隨機選號。單式選 6 個號碼，複式選 7 個或以上。遊戲只供模擬，並非真實投注。

Select **English** at the top right, then **Start draw**. To play along, open **Tickets** first. Choose 6 numbers for a single, 7 or more for a multiple, or use **Quick pick**.

**Space** starts or pauses the draw. **C** changes cameras, **M** toggles sound, and **F2** opens machine settings.

## Run locally

From the project folder, start the included web player with Python 3 and [open it in your browser](http://127.0.0.1:8765/).

```sh
python3 -m http.server 8765 --bind 127.0.0.1 --directory Build/Web
```

In **Unity 6000.7.0f1**, open `Assets/Scenes/MarkSix.unity` and press **Play**.

## Credits

Ticket terminology follows the [HKJC Mark Six guide](https://is.hkjc.com/AOSBS/help/ch/MK6_Guide.html). The optional local soundtrack uses [“Inkpot” by Shocking Blue](https://www.youtube.com/watch?v=lAwiWIBOz24), written by Rob van Leeuwen. The recording is excluded from the repository.
