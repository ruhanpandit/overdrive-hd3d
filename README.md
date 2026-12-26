# Overdrive HD

A realistic arcade racing game for Windows, made with Unity 6 and HDRP. Nine tracks, four cars, five AI rivals, a time trial with a ghost, a photo mode, and keyboard or controller.

## Play it

1. Open **Releases** on the right of this page and download `Overdrive-Windows.zip`.
2. Right-click the zip and choose **Extract All**. The game does not run from inside the zip.
3. Open `Overdrive.exe` in the extracted folder.

Windows may warn about an unknown publisher, because the game is not code-signed. **More info**, then **Run anyway** starts it.

It needs 64-bit Windows and a graphics card with DirectX 12. It was only tested on an RTX 4050 laptop with 16 GB of memory. If it runs slowly, lower **Quality** in Settings.

The game has no online features. The Unity engine itself makes outgoing connections when the game starts, which is where its standard hardware statistics are sent.

## Known problems

- Short stutters of about 50 to 65 ms during races.
- Mirrors do not reflect the scene.
- The rest is listed in [PROGRESS.md](PROGRESS.md).

## Work on it

Install Git LFS before cloning, then open the folder with Unity 6000.7.1f1. The textures and models come from Poly Haven and ambientCG (CC0): see [ASSET_LICENSES.md](ASSET_LICENSES.md).
