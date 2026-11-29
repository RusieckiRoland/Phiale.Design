"""Regenerate the WPF sequence index from the pinned font and Unicode emoji-test.txt."""
import hashlib
import struct
import sys
from pathlib import Path

font_path, unicode_path, output_path = map(Path, sys.argv[1:])
font = font_path.read_bytes()
if hashlib.sha256(font).hexdigest() != '1a04f7bd9bd74434797e61b48b6e00f07740dd98458d9d6f8927a039bc17688c':
    raise ValueError('Expected Twemoji Mozilla 0.7.0+2026.09.09')

def u16(offset):
    return struct.unpack_from('>H', font, offset)[0]

tables = {tag: offset for tag, _, offset, _ in struct.iter_unpack('>4sIII', font[12:12+16*u16(4)])}
post = tables[b'post']
count = u16(post+32)
indices = struct.unpack_from(f'>{count}H', font, post+34)
cursor = post+34+2*count
names = []
for index in range(258, max(indices)+1):
    size = font[cursor]
    names.append(font[cursor+1:cursor+1+size].decode('ascii'))
    cursor += 1+size
colr = tables[b'COLR']
base = colr + struct.unpack_from('>I', font, colr+4)[0]
sequences = {}
for i in range(u16(colr+2)):
    glyph = u16(base+6*i)
    index = indices[glyph]
    if index >= 258:
        sequences[names[index-258]] = glyph
if hashlib.sha256(unicode_path.read_bytes()).hexdigest() != '1d8a944f88d7952f7ef7c5167fef3c67995bcae24543949710231b03a201acda':
    raise ValueError('Unexpected Unicode data checksum')
data = unicode_path.read_text(encoding='utf-8')
if '# Version: 17.0' not in data:
    raise ValueError('Expected Unicode Emoji 17.0')
rows = []
for line in data.splitlines():
    record = line.partition('#')[0].strip()
    if not record: continue
    codepoints, status = map(str.strip, record.split(';'))
    if status != 'fully-qualified': continue
    parts = [format(int(cp,16), 'x') for cp in codepoints.split()]
    # This font names color base glyphs by codepoint sequence. Some share the
    # base glyph of the equivalent spelling without the presentation selector.
    glyph = sequences.get('u'+'_'.join(parts)) or sequences.get('u'+'_'.join(p for p in parts if p != 'fe0f'))
    if glyph:
        rows.append(''.join(chr(int(cp,16)) for cp in parts)+'\t'+str(glyph))
output_path.parent.mkdir(parents=True,exist_ok=True)
output_path.write_bytes(('\n'.join(rows)+'\n').encode('utf-8'))
print(f'{len(rows)} fully-qualified color sequences')
