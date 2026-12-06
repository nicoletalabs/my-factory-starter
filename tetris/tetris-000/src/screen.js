const BOARD_WIDTH = 10;
const BOARD_HEIGHT = 20;

function createBoard() {
  return Array.from({ length: BOARD_HEIGHT }, () => Array(BOARD_WIDTH).fill(null));
}

function renderScreen(board, score = 0, lines = 0, activePiece = null) {
  // Overlay the falling piece without changing the settled board.
  const visibleBoard = board.map(row => [...row]);
  if (activePiece) {
    const { shape, x, y } = activePiece;
    shape.forEach((row, dy) => row.forEach((cell, dx) => {
      if (cell && y + dy >= 0 && y + dy < board.length &&
          x + dx >= 0 && x + dx < board[y + dy].length) {
        visibleBoard[y + dy][x + dx] = activePiece.type;
      }
    }));
  }
  const border = `+${'-'.repeat(BOARD_WIDTH * 2)}+`;
  return [
    `TETRIS  Score: ${score}  Lines: ${lines}`,
    border,
    ...visibleBoard.map(row => `|${row.map(cell => cell ? '[]' : '  ').join('')}|`),
    border,
    'Left/Right: move  Up: rotate  Down: drop  Ctrl+C: quit',
  ].join('\n');
}

module.exports = { BOARD_WIDTH, BOARD_HEIGHT, createBoard, renderScreen };
