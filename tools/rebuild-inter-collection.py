"""Group the existing Inter faces into a TTC for WinUI. No glyph tables are rewritten.
Format: https://learn.microsoft.com/en-us/typography/opentype/spec/otff#font-collections
Source TTFs and their licensing remain in Assets/Fonts/Inter.
"""
from pathlib import Path
import struct
folder=Path(__file__).resolve().parents[1]/'Assets/Fonts/Inter'
files=sorted(folder.glob('*.ttf'))
if not files:raise ValueError('No source fonts')
out=bytearray(struct.pack('>4sII',b'ttcf',0x10000,len(files))+bytes(4*len(files)))
for index,path in enumerate(files):
 while len(out)%4:out.append(0)
 base=len(out);struct.pack_into('>I',out,12+4*index,base);font=bytearray(path.read_bytes())
 if font[:4]!=b'\x00\x01\x00\x00':raise ValueError('Expected TrueType sfnt')
 for i in range(struct.unpack_from('>H',font,4)[0]):
  pos=12+16*i;tag,checksum,offset,length=struct.unpack_from('>4sIII',font,pos)
  if tag==b'head':struct.pack_into('>I',font,offset+8,0)
  struct.pack_into('>I',font,pos+8,base+offset)
 out.extend(font)
(folder/'Inter.ttc').write_bytes(out)
print('Created collection of',len(files),'unchanged glyph faces')
