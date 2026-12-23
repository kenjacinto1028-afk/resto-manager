# Opening the game in Unity (step by step)

You only do steps 1-3 once.

## 1. Install Unity Hub and Unity 6
1. Go to https://unity.com/download and download **Unity Hub** (the launcher). Install it and sign in (a free Unity account is fine; choose the **Personal** licence when asked).
2. In Unity Hub, click **Installs** (left side) → **Install Editor**.
3. Pick the newest version that starts with **6** and is marked **LTS** (LTS = the stable one). Click **Install**.
4. When it asks for "modules", you can leave everything unticked. (Tick "Microsoft Visual Studio Community" if you'd like a code editor; it's optional.) It downloads a few GB, so give it a while.

## 2. Get the project onto your computer
Easiest way, with GitHub Desktop:
1. Install **GitHub Desktop** from https://desktop.github.com and sign in with your GitHub account.
2. **File → Clone repository** → pick `resto-manager` → choose a folder (for example `Documents/Games`) → **Clone**.
3. To try a branch that isn't merged yet (like `phase0-foundation`), use the **Current branch** button at the top and pick it.

## 3. Open it in Unity
1. In Unity Hub click **Projects** → **Add** (or the arrow next to it) → **Add project from disk**.
2. Choose the `resto-manager` folder you just cloned. Click **Open**.
3. If Hub asks which Unity version to use, choose the Unity 6 you installed.
4. The first open takes several minutes (Unity builds its "Library" cache). That's normal.
5. If it asks about the "Input System" or to restart, click **Yes**.

## 4. Play
1. At the bottom, in the **Project** panel, you'll see `Assets`. You don't need to open any scene.
2. Press the **Play ▶** button at the top middle.
3. The game builds the street, the stand, the people and the windows by itself.
4. Controls: keys **1-5** = speed, **Space** = pause, **X** = hide the roof, **mouse wheel** = zoom, **arrow keys / WASD** = move the camera, **Q / E** = turn it, **R / F** = tilt it, **Home** = normal view, **Esc** = close a window, **Backspace** = back to the previous window. The buttons along the bottom open the windows.
6. If the new windows don't show up (or look broken), press **F12** to switch to the old plain panel, and send the first red Console line.
5. Press **Play** again to stop.

## Getting updates later
In GitHub Desktop click **Fetch origin** → **Pull**. Then go back to Unity; it reloads by itself.

## If something goes wrong
- Red errors in the **Console** tab (bottom): copy the first red line and send it to Claude.
- Where saves live: Unity menu **Help → Show Logs** opens a folder near it; saves are in the game's "persistent data" folder under `saves/`.
- Testing later chapters: instead of editing a save file, use the shortcut. Quicker: New game > Sandbox > Tester (Chapter 5, $20,000, everything unlocked; your Story saves are not touched).
