"""Starts a student's program: python -u run_program.py <program.py>

The bundled Python does not read PYTHONPATH, so the folder this file is in (where the gaterush package lives) is put
on the path here. Text is written as UTF-8 whatever the PC's own code page is, so Kazakh and Russian print correctly.
An error is shown as Python shows it, without the lines of this starter.
"""
import os
import runpy
import sys
import traceback


def main():
    if len(sys.argv) < 2:
        print("run_program.py needs the program to run", file=sys.stderr)
        return 2
    here = os.path.dirname(os.path.abspath(__file__))
    if here not in sys.path:
        sys.path.insert(0, here)
    for stream in (sys.stdout, sys.stderr):
        try:
            stream.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)
        except (AttributeError, ValueError):
            pass
    program = os.path.abspath(sys.argv[1])
    sys.argv = [program] + sys.argv[2:]
    try:
        runpy.run_path(program, run_name="__main__")
    except SystemExit as e:
        return e.code if isinstance(e.code, int) else 0
    except KeyboardInterrupt:
        return 130
    except BaseException:
        # The student's own lines only: what runpy and this file add would only confuse.
        kind, value, tb = sys.exc_info()
        frames = traceback.extract_tb(tb)
        own = [f for f in frames if os.path.abspath(f.filename) == program]
        print("Traceback (most recent call last):", file=sys.stderr)
        for line in traceback.format_list(own or frames):
            print(line, end="", file=sys.stderr)
        for line in traceback.format_exception_only(kind, value):
            print(line, end="", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
