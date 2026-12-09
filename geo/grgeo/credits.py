"""`grgeo credits`: the credit lines the simulator must show, from what was really downloaded (the lock file)."""
import os

from . import config, lock

PATH = os.path.join(config.ROOT, 'Assets', '_Project', 'Resources', 'Geo', 'credits.txt')


def text(lock_path=None):
    lines = [s['credit'] for s in lock.read(lock_path)['sources'] if s.get('files')]
    return '\n'.join(lines) + ('\n' if lines else '')


def run(lock_path=None, out_path=None):
    out_path = out_path or PATH
    os.makedirs(os.path.dirname(out_path), exist_ok=True)
    with open(out_path, 'w', encoding='utf-8', newline='\n') as f:
        f.write(text(lock_path))
    print(out_path)
    return 0
