# Sinking Ship Simulator

A realistic 3D ship-sinking game made for tablets (touch controls). Pick a ship and sink it with torpedoes, bombs, mines, icebergs, storms or by splitting it in two, then dive to the wreck on the sea floor. Includes Sandbox, Story missions and Voyage modes with a sea map.

**Current version: 69.1** (now an installable app on every device)

## Play
Play online on Vercel (the repo is linked to a Vercel project, so every push to `main` goes live).

It installs like an app and works offline after the first visit:
- **iPad / iPhone (Safari):** Share button, then "Add to Home Screen".
- **Android, Windows, Mac, Chromebook (Chrome or Edge):** tap "Install app" on the game menu, or the install icon in the address bar.

## Files
- `index.html`: the whole game.
- `manifest.webmanifest`, `sw.js`, `icons/`: what makes it an installable, offline app. Bump `CACHE` in `sw.js` with every game version.
- `vendor/three/`: a copy of three.js 0.170.0 (MIT licence), used when the game runs from Vercel (or GitHub Pages). Anywhere else, `index.html` loads three.js from the jsdelivr CDN, so the single file still works on its own.
