const test = require('node:test');
const assert = require('node:assert/strict');
const { spawnSync } = require('node:child_process');
const { BOARD_WIDTH, BOARD_HEIGHT, createBoard, renderScreen } = require('../src/screen');
const { SHAPES, createPiece, canPlace, movePiece, rotatePiece, dropPiece, hardDropPiece, clearLines } = require('../src/pieces');

const square = () => createPiece(() => 3 / 7);

test('board has 20 independent rows of 10 empty cells', () => {
  const board = createBoard();
  assert.equal(board.length, BOARD_HEIGHT);
  assert.ok(board.every(row => row.length === BOARD_WIDTH && row.every(cell => cell === null)));
  board[0][0] = 'I';
  assert.equal(board[1][0], null);
});

test('all seven tetrominoes spawn centered, fit, and have independent shapes', () => {
  const board = createBoard();
  Object.keys(SHAPES).forEach((type, index) => {
    const piece = createPiece(() => index / 7);
    assert.equal(piece.type, type);
    assert.equal(piece.shape.flat().filter(Boolean).length, 4);
    assert.equal(piece.x, Math.floor((10 - piece.shape[0].length) / 2));
    assert.equal(piece.y, 0);
    assert.ok(canPlace(board, piece));
    piece.shape[0][0] = 99;
    assert.notEqual(SHAPES[type][0][0], 99);
  });
});

test('movement rejects walls and settled cells without changing the piece', () => {
  const board = createBoard();
  const piece = square();
  assert.equal(movePiece(board, piece, -4), true);
  assert.equal(piece.x, 0);
  assert.equal(movePiece(board, piece, -1), false);
  assert.equal(piece.x, 0);
  board[0][2] = 'T';
  assert.equal(movePiece(board, piece, 1), false);
  assert.equal(movePiece(board, piece, 8), true);
  assert.equal(movePiece(board, piece, 1), false);
  assert.equal(canPlace(board, piece, piece.x, -1), false);
  assert.equal(canPlace(board, piece, piece.x, 19), false);
});

test('rotation is clockwise and four rotations restore the shape', () => {
  const board = createBoard();
  const piece = createPiece(() => 5 / 7);
  const original = structuredClone(piece);
  assert.equal(rotatePiece(board, piece), true);
  assert.deepEqual(piece.shape, [[1, 0], [1, 1], [1, 0]]);
  for (let i = 0; i < 3; i++) assert.equal(rotatePiece(board, piece), true);
  assert.deepEqual(piece, original);
});

test('rotation rejects walls, floor, and settled blocks without mutation', () => {
  const board = createBoard();
  const piece = createPiece(() => 0);
  rotatePiece(board, piece);
  piece.x = 9;
  const vertical = structuredClone(piece.shape);
  assert.equal(rotatePiece(board, piece), false);
  assert.deepEqual(piece.shape, vertical);
  piece.x = 3;
  board[0][4] = 'O';
  assert.equal(rotatePiece(board, piece), false);
  assert.deepEqual(piece.shape, vertical);
  board[0][4] = null;
  rotatePiece(board, piece);
  piece.y = 19;
  const horizontal = structuredClone(piece.shape);
  assert.equal(rotatePiece(board, piece), false);
  assert.deepEqual(piece.shape, horizontal);
});

test('soft drop moves one row, then locks on the floor and spawns a new piece', () => {
  const board = createBoard();
  const piece = square();
  assert.equal(dropPiece(board, piece), piece);
  assert.equal(piece.y, 1);
  assert.ok(board.flat().every(cell => cell === null));
  piece.y = 18;
  const next = dropPiece(board, piece, () => 0);
  assert.notEqual(next, piece);
  assert.equal(next.type, 'I');
  assert.equal(next.y, 0);
  assert.equal(board.flat().filter(Boolean).length, 4);
  assert.equal(board[19][4], 'O');
});

test('hard drop lands on settled blocks without passing through them', () => {
  const board = createBoard();
  board[15][4] = 'T';
  const piece = square();
  const next = hardDropPiece(board, piece, () => 0);
  assert.equal(piece.y, 13);
  assert.notEqual(next, piece);
  assert.equal(board[14][4], 'O');
  assert.equal(board[15][4], 'T');
});

test('blocked spawns cannot move down or overwrite settled blocks', () => {
  const board = createBoard();
  const piece = square();
  board[0][4] = 'T';
  const before = structuredClone(board);
  assert.equal(canPlace(board, piece), false);
  assert.equal(dropPiece(board, piece), piece);
  assert.equal(hardDropPiece(board, piece), piece);
  assert.deepEqual(board, before);
});

for (const count of [0, 1, 2, 3, 4]) {
  test(`clearing ${count} full lines preserves dimensions and shifts remaining blocks`, () => {
    const board = createBoard();
    board[10][2] = 'T';
    for (let y = 20 - count; y < 20; y++) board[y].fill('I');
    assert.equal(clearLines(board), count);
    assert.equal(board.length, 20);
    assert.ok(board.every(row => row.length === 10));
    assert.equal(board[10 + count][2], 'T');
    assert.equal(board.flat().filter(Boolean).length, 1);
    if (count > 1) {
      board[0][0] = 'O';
      assert.equal(board[1][0], null);
    }
  });
}

test('nonadjacent completed rows clear while partial rows remain', () => {
  const board = createBoard();
  board[17].fill('I');
  board[19].fill('I');
  board[18][0] = 'T';
  assert.equal(clearLines(board), 2);
  assert.equal(board[19][0], 'T');
});

test('playing, paused, and game-over displays occupy exactly 24 rows', () => {
  const board = createBoard();
  const before = structuredClone(board);
  for (const [paused, gameOver] of [[false, false], [true, false], [false, true]]) {
    const output = renderScreen(board, 1234, 12, gameOver ? null : square(), paused, gameOver);
    const rows = output.split('\n');
    assert.equal(rows.length, 24);
    assert.ok(rows.every(row => row.length <= 80));
    assert.equal(rows[1], '+--------------------+');
    assert.equal(rows[22], rows[1]);
    assert.ok(rows.slice(2, 22).every(row => /^\|.{20}\|$/.test(row)));
    assert.match(rows[0], /1234.*12/);
    if (paused) assert.match(rows[0], /PAUSED/);
    if (gameOver) {
      assert.match(rows[0], /GAME OVER.*Final score/);
      assert.match(rows[23], /restart.*quit/);
    } else {
      assert.ok(output.includes('[]'));
      assert.match(rows[23], /Arrows.*Space.*P:.*quit/);
    }
  }
  assert.deepEqual(board, before);
});

test('entry point prints a screen and exits cleanly with non-interactive input', () => {
  const result = spawnSync(process.execPath, ['src/index.js'], {
    cwd: require('node:path').join(__dirname, '..'), encoding: 'utf8', timeout: 5000,
  });
  assert.equal(result.error, undefined);
  assert.equal(result.status, 0);
  assert.equal(result.stderr, '');
  assert.equal(result.stdout.split('\n').length, 24);
  assert.match(result.stdout, /TETRIS/);
});
