# Terminal Tetris

Requires Node.js 18 or newer. No dependencies to install.

```sh
npm start
```

Run in an interactive terminal at least **80 columns × 24 rows**. The entire game uses 24 rows, including borders, score, and controls. The cursor and normal terminal screen are restored on exit.

## Controls

| Key | Action |
| --- | --- |
| Left / Right | Move |
| Up | Rotate clockwise (only if there is room) |
| Down | Soft drop one row |
| Space | Hard drop and lock |
| P | Pause / resume |
| R | Restart after game over |
| Q / Ctrl+C | Quit |

Pieces fall automatically every 700 ms. Complete horizontal lines to clear them: clearing 1, 2, 3, or 4 lines at once earns 100, 300, 500, or 800 points respectively. A blocked spawn ends the game and shows the final score. Movement and dropping are disabled while paused or after game over.

## Tests

```sh
npm test
```

Tests use Node's built-in test runner and cover spawning, collision, rotation, drops, locking, line clears, blocked spawns, and the 24-row display.
