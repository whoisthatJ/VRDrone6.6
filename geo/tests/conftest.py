import os
import sys

GEO = os.path.abspath(os.path.join(os.path.dirname(__file__), '..'))
sys.path.insert(0, GEO)
FIXTURES = os.path.join(GEO, 'tests', 'fixtures')
