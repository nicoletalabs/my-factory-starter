const BOARD_WIDTH = 10;
const BOARD_HEIGHT = 20;

function createBoard() {
  return Array.from({ length: BOARD_HEIGHT }, () => Array(BOARD_WIDTH).fill(null));
}

function renderScreen(board, score = 0, lines = 0) {
  const border = `+${'-'.repeat(BOARD_WIDTH * 2)}+`;
  return [
    `TETRIS  Score: ${score}  Lines: ${lines}`,
    border,
    ...board.map(row => `|${row.map(cell => cell ? '[]' : '  ').join('')}|`),
    border,
    'Ctrl+C: quit',
  ].join('\n');
}

module.exports = { BOARD_WIDTH, BOARD_HEIGHT, createBoard, renderScreen };
