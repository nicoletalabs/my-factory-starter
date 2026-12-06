const readline = require('node:readline');
const { createBoard, renderScreen } = require('./screen');
const { createPiece, movePiece, rotatePiece, dropPiece, hardDropPiece, clearLines } = require('./pieces');

const { stdin, stdout } = process;
const board = createBoard();
let activePiece = createPiece();
let score = 0;
let lines = 0;
let paused = false;
let gravityTimer;
let restored = false;
const wasRaw = stdin.isRaw;

function restoreTerminal() {
  if (restored) return;
  restored = true;
  clearInterval(gravityTimer);
  if (stdin.isTTY) stdin.setRawMode(Boolean(wasRaw));
  if (stdout.isTTY) stdout.write('\x1b[?25h\x1b[?1049l');
}

function draw() {
  if (stdout.isTTY) stdout.write('\x1b[H');
  // No trailing newline: a 24-row screen must not scroll a 24-row terminal.
  stdout.write(renderScreen(board, score, lines, activePiece, paused));
}

function drop(hard = false) {
  if (paused) return;
  const previousPiece = activePiece;
  activePiece = hard ? hardDropPiece(board, activePiece) : dropPiece(board, activePiece);
  if (activePiece !== previousPiece) {
    const cleared = clearLines(board);
    lines += cleared;
    // Standard single/double/triple/Tetris scoring at a fixed level.
    score += [0, 100, 300, 500, 800][cleared];
  }
  draw();
}

function quit() {
  restoreTerminal();
  stdin.pause();
  process.exit(0);
}

process.on('exit', restoreTerminal);
process.on('SIGINT', quit);
process.on('SIGTERM', quit);

if (stdin.isTTY) {
  readline.emitKeypressEvents(stdin);
  stdin.setRawMode(true);
  stdin.resume();
  stdin.on('keypress', (_text, key) => {
    if (key && key.ctrl && key.name === 'c') quit();
    if (key && key.name === 'p') {
      paused = !paused;
      draw();
      return;
    }
    if (paused) return;
    if (key && key.name === 'space') drop(true);
    if (key && (key.name === 'left' || key.name === 'right')) {
      const dx = key.name === 'left' ? -1 : 1;
      if (movePiece(board, activePiece, dx)) draw();
    }
    if (key && key.name === 'up') {
      if (rotatePiece(board, activePiece)) draw();
    }
    if (key && key.name === 'down') drop();
  });
  gravityTimer = setInterval(drop, 700);
}

if (stdout.isTTY) {
  stdout.write('\x1b[?1049h\x1b[?25l\x1b[2J\x1b[H');
}
draw();
