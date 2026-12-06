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

module.exports = { SHAPES, createPiece, canPlace, movePiece, rotatePiece };
