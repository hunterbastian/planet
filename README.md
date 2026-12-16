# untitled

A small island to wander: cross the meadows, find the turquoise pond, or follow the coast. There are no objectives or timers in this first version.

## Play locally

Use Node.js 22.18+ and a browser with WebGL 2 support.

```sh
npm ci
npm run dev -- --host 0.0.0.0
```

Open the URL that Vite prints. On a phone, use the network URL from the same Wi-Fi network, or open a hosted build.

- **Desktop:** WASD or arrow keys, or click a spot on land. Scroll to zoom.
- **Touch:** Tap a spot on land to walk there. Pinch to zoom.
- **View button:** Switch between the island overview and a closer view of the explorer.

`npm run typecheck` and `npm test` check the code. `npm run build` writes a static site to `dist/`, ready to serve from any static host.
