"""Run with fonttools installed. Pass the Noto Sans HK variable TTF as argument."""
import sys
from pathlib import Path
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont

assets = Path(__file__).resolve().parents[1] / 'Assets'
chars = set(range(32, 127))
for path in (assets/'Scripts').glob('*.cs'):
    chars.update(ord(c) for c in path.read_text(encoding='utf8') if ord(c)>127)
font = TTFont(sys.argv[1])
missing = chars - font.getBestCmap().keys()
if missing:
    raise ValueError('Missing characters: '+''.join(map(chr, missing)))
sub = subset.Subsetter()
sub.populate(unicodes=chars)
sub.subset(font)
instantiateVariableFont(font, {'wght': 600}, inplace=True)
font.save(assets/'Resources'/'MarkSixHK.ttf')

# Keep the loading screen readable even on devices without a CJK font.
header = (assets/'WebGLTemplates'/'MarkSix'/'index.html').read_text(encoding='utf8')
font = TTFont(sys.argv[1])
sub = subset.Subsetter()
sub.populate(text=''.join(c for c in header if ord(c)>=0x3000))
sub.subset(font)
instantiateVariableFont(font, {'wght': 600}, inplace=True)
font.save(assets/'StreamingAssets'/'HeaderHK.ttf')
