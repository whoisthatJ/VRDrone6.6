"""grgeo: open map data -> one geodatabase per location.

    python -m grgeo fetch|build|report|check|release <id|all> [--locations FILE] [--out DIR]
    python -m grgeo credits
Run from the geo/ folder with the project's environment (geo/.venv). Exit codes: 0 done, 1 a check failed, 2 usage.
"""
import argparse
import os
import sys

from . import config

COMMANDS = ('fetch', 'build', 'report', 'check', 'credits', 'release')


def main(argv=None):
    ap = argparse.ArgumentParser(prog='grgeo', description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument('command')
    ap.add_argument('target', nargs='?', default='all')
    ap.add_argument('--locations', default=None, help='a locations file (default geo/locations.yaml)')
    ap.add_argument('--out', default=None, help='where geodatabases are written (default Assets/_Project/Data/Geo)')
    a = ap.parse_args(argv)
    if a.command not in COMMANDS:
        print('grgeo: unknown command %r. Commands: %s' % (a.command, ', '.join(COMMANDS)), file=sys.stderr)
        return 2
    out_root = a.out or os.path.join(config.ROOT, 'Assets', '_Project', 'Data', 'Geo')
    if a.command == 'credits':
        from . import credits
        return credits.run()
    locs = config.load(a.locations)
    if a.target != 'all' and a.target not in locs:
        print('grgeo: no location %r. Known: %s' % (a.target, ', '.join(sorted(locs))), file=sys.stderr)
        return 2
    chosen = [locs[k] for k in sorted(locs)] if a.target == 'all' else [locs[a.target]]
    code = 0
    for loc in chosen:
        out_dir = os.path.join(out_root, loc.id)
        if a.command == 'fetch':
            from . import fetch
            fetch.fetch(loc)
        elif a.command == 'build':
            from . import build
            h = build.build(loc, out_dir)
            print('%s built: %s' % (loc.id, h))
        elif a.command == 'report':
            from . import report
            print(report.write(loc, out_dir))
        elif a.command == 'check':
            from . import check
            problems = check.check(loc, out_dir)
            for p in problems:
                print('%s: %s' % (loc.id, p))
            code = code or (1 if problems else 0)
        elif a.command == 'release':
            from . import release
            print(release.write(loc, out_dir))
    return code


if __name__ == '__main__':
    sys.exit(main())
