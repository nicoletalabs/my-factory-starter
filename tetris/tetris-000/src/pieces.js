const { BOARD_WIDTH } = require('./screen');

const SHAPES = {
  I: [[1, 1, 1, 1]],
  J: [[1, 0, 0], [1, 1, 1]],
  L: [[0, 0, 1], [1, 1, 1]],
  O: [[1, 1], [1, 1]],
  S: [[0, 1, 1], [1, 1, 0]],
  T: [[0, 1, 0], [1, 1, 1]],
  Z: [[1, 1, 0], [0, 1, 1]],
};

function createPiece(random = Math.random) {
  const types = Object.keys(SHAPES);
  const type = types[Math.floor(random() * types.length)];
  const shape = SHAPES[type].map(row => [...row]);
  return {
    type,
    shape,
    x: Math.floor((BOARD_WIDTH - shape[0].length) / 2),
    y: 0,
  };
}

function canPlace(board, piece, x = piece.x, y = piece.y) {
  return piece.shape.every((row, dy) => row.every((cell, dx) => {
    if (!cell) return true;
    const targetX = x + dx;
    const targetY = y + dy;
    return targetY >= 0 && targetY < board.length &&
      targetX >= 0 && targetX < board[targetY].length &&
      !board[targetY][targetX];
  }));
}

function movePiece(board, piece, dx) {
  if (!canPlace(board, piece, piece.x + dx, piece.y)) return false;
  piece.x += dx;
  return true;
}

function rotatePiece(board, piece) {
  const shape = piece.shape[0].map((_, x) =>
    piece.shape.map(row => row[x]).reverse());
  if (!canPlace(board, { ...piece, shape })) return false;
  piece.shape = shape;
  return true;
}

function dropPiece(board, piece, random = Math.random) {
  // A blocked spawn must not overwrite settled cells.
  if (!canPlace(board, piece)) return piece;
  if (canPlace(board, piece, piece.x, piece.y + 1)) {
    piece.y += 1;
    return piece;
  }
  piece.shape.forEach((row, dy) => row.forEach((cell, dx) => {
    if (cell) board[piece.y + dy][piece.x + dx] = piece.type;
  }));
  return createPiece(random);
}

function hardDropPiece(board, piece, random = Math.random) {
  if (!canPlace(board, piece)) return piece;
  while (canPlace(board, piece, piece.x, piece.y + 1)) piece.y += 1;
  return dropPiece(board, piece, random);
}

function clearLines(board) {
  const remaining = board.filter(row => !row.every(Boolean));
  const cleared = board.length - remaining.length;
  const emptyRows = Array.from({ length: cleared }, () =>
    Array(board[0].length).fill(null));
  board.splice(0, board.length, ...emptyRows, ...remaining);
  return cleared;
}

module.exports = { SHAPES, createPiece, canPlace, movePiece, rotatePiece, dropPiece, hardDropPiece, clearLines };
