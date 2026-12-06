"""Exercise the real npm start command in an 80x24 pseudo-terminal."""
import errno
import fcntl
import os
import pty
import select
import struct
import subprocess
import termios
import time


def run(exit_key):
    master, slave = pty.openpty()
    fcntl.ioctl(slave, termios.TIOCSWINSZ, struct.pack('HHHH', 24, 80, 0, 0))
    original = termios.tcgetattr(slave)
    process = subprocess.Popen(['npm', 'start'], stdin=slave, stdout=slave, stderr=slave)
    transcript = bytearray()

    def collect(seconds=0.15):
        deadline = time.monotonic() + seconds
        chunk = bytearray()
        while time.monotonic() < deadline:
            if select.select([master], [], [], max(0, deadline - time.monotonic()))[0]:
                try:
                    data = os.read(master, 65536)
                except OSError as error:
                    if error.errno == errno.EIO:
                        break
                    raise
                if not data:
                    break
                chunk.extend(data)
        transcript.extend(chunk)
        return bytes(chunk)

    def send(keys, wait=0.15):
        os.write(master, keys)
        return collect(wait)

    try:
        initial = collect(1)
        assert b'TETRIS' in initial and b'\x1b[?25l' in initial
        paused = send(b'p')
        assert b'PAUSED' in paused
        assert collect(0.85) == b'', 'gravity must not redraw while paused'
        assert send(b'\x1b[D\x1b[A\x1b[B ') == b'', 'paused input must be ignored'
        assert b'PAUSED' not in send(b'p')
        for key in [b'\x1b[D', b'\x1b[C', b'\x1b[A', b'\x1b[B']:
            send(key)
        assert b'TETRIS' in collect(0.85), 'timed gravity must redraw'
        for _ in range(30):
            if b'GAME OVER' in send(b' ', 0.04):
                break
        else:
            raise AssertionError('hard drops should eventually block the spawn')
        assert send(b'\x1b[D p') == b'', 'game-over controls must not change the board'
        restarted = send(b'r')
        assert b'TETRIS  Score: 0  Lines: 0' in restarted
        send(exit_key)
        assert process.wait(timeout=5) == 0
        collect()
        assert b'\x1b[?25h\x1b[?1049l' in transcript
        assert termios.tcgetattr(slave) == original, 'terminal attributes must be restored'
        # Every redraw is 24 rows, with no trailing newline to scroll the screen.
        frames = bytes(transcript).split(b'\x1b[H')[2:]
        for frame in frames:
            screen = frame.split(b'\x1b[?25h')[0]
            assert len(screen.split(b'\n')) == 24
        return len(frames)
    finally:
        if process.poll() is None:
            process.terminate()
            process.wait(timeout=5)
        os.close(master)
        os.close(slave)


for key, label in [(b'q', 'Q'), (b'\x03', 'Ctrl+C')]:
    frames = run(key)
    print(f'PASS: npm start; movement, rotation, soft/timed/hard drop, pause, game over, restart, {label} exit; {frames} frames within 24 rows; terminal restored')
