const BOARD_WIDTH = 10;
const BOARD_HEIGHT = 20;

function createBoard() {
  return Array.from({ length: BOARD_HEIGHT }, () => Array(BOARD_WIDTH).fill(null));
}

function renderScreen(board, score = 0, lines = 0, activePiece = null, paused = false, gameOver = false) {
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
    gameOver
      ? `GAME OVER  Final score: ${score}  Lines: ${lines}`
      : `TETRIS  Score: ${score}  Lines: ${lines}${paused ? '  PAUSED' : ''}`,
    border,
    ...visibleBoard.map(row => `|${row.map(cell => cell ? '[]' : '  ').join('')}|`),
    border,
    gameOver
      ? 'R: restart  Q / Ctrl+C: quit'
      : 'Arrows: move/rotate  Space: drop  P: pause  Q/Ctrl+C: quit',
  ].join('\n');
}

module.exports = { BOARD_WIDTH, BOARD_HEIGHT, createBoard, renderScreen };
