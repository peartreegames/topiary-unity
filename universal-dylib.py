"""Joins an Intel and an Apple Silicon dylib into one that runs on both, as lipo does on a Mac.

python universal-dylib.py x86_64.dylib arm64.dylib out.dylib
"""
import pathlib, struct, sys

ALIGN = 14  # 16 KB, the page size on Apple Silicon

slices = [pathlib.Path(path).read_bytes() for path in sys.argv[1:3]]
header = struct.pack('>II', 0xCAFEBABE, len(slices))
body = b''
start = 1 << ALIGN
for data in slices:
    magic, cpu, subtype = struct.unpack_from('<III', data)
    assert magic == 0xFEEDFACF, 'not a 64-bit Mach-O file'
    header += struct.pack('>IIIII', cpu, subtype, start + len(body), len(data), ALIGN)
    body += data.ljust(-(-len(data) >> ALIGN << ALIGN), b'\0')
pathlib.Path(sys.argv[3]).write_bytes(header.ljust(start, b'\0') + body)
