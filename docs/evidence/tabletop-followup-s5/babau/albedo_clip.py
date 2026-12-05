"""Clipping of an 8-bit RGB/RGBA PNG albedo under uniform gains (pure Python).

usage: python -I -B albedo_clip.py <albedo.png> [gain ...]
"""
import struct
import sys
import zlib


def decode(path):
    data = open(path, 'rb').read()
    assert data[:8] == b'\x89PNG\r\n\x1a\n'
    pos, idat, width = 8, b'', 0
    while pos < len(data):
        length, kind = struct.unpack('>I4s', data[pos:pos + 8])
        body = data[pos + 8:pos + 8 + length]
        if kind == b'IHDR':
            width, height, depth, color = struct.unpack('>IIBB', body[:10])
            assert depth == 8 and color in (2, 6) and body[12] == 0
            bpp = 3 if color == 2 else 4
        elif kind == b'IDAT':
            idat += body
        pos += 12 + length
    raw = zlib.decompress(idat)
    stride = width * bpp
    out = bytearray(height * stride)
    prev = bytearray(stride)
    for y in range(height):
        f = raw[y * (stride + 1)]
        line = bytearray(raw[y * (stride + 1) + 1:(y + 1) * (stride + 1)])
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0
            b = prev[x]
            c = prev[x - bpp] if x >= bpp else 0
            if f == 1: line[x] = (line[x] + a) & 255
            elif f == 2: line[x] = (line[x] + b) & 255
            elif f == 3: line[x] = (line[x] + (a + b) // 2) & 255
            elif f == 4:
                p = a + b - c
                pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        out[y * stride:(y + 1) * stride] = line
        prev = line
    return width, height, bpp, out


def main():
    w, h, bpp, px = decode(sys.argv[1])
    # The runtime gain is a C# float: round each gain to float32 as it does.
    gains = [struct.unpack('<f', struct.pack('<f', float(g)))[0] for g in sys.argv[2:]] or [1.3, 1.6, 2.0]
    n = w * h
    mx = sorted(max(px[i * bpp], px[i * bpp + 1], px[i * bpp + 2]) for i in range(n))
    luma = sum(.2126 * px[i * bpp] + .7152 * px[i * bpp + 1] + .0722 * px[i * bpp + 2] for i in range(n)) / n / 255
    print('size %dx%d meanLuma %.3f maxChannel p50 %d p99 %d p99.9 %d max %d' % (w, h, luma, mx[n // 2], mx[int(.99 * n)], mx[int(.999 * n)], mx[-1]))
    for g in gains:
        clip = sum(1 for m in mx if m * g >= 255.5)
        print('gain %.2f clipped pixels %.4f%%' % (g, 100.0 * clip / n))


if __name__ == '__main__':
    main()
