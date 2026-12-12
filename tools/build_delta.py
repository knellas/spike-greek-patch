"""Build a deterministic, compressed same-size binary delta. Python 3, stdlib only."""
import argparse
import gzip
import hashlib
import json
import struct
from pathlib import Path

def sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest().upper()

def main():
    p = argparse.ArgumentParser()
    p.add_argument('original', type=Path)
    p.add_argument('translated', type=Path)
    p.add_argument('output', type=Path)
    a = p.parse_args()
    original_hash = sha(a.original)
    translated_hash = sha(a.translated)
    assert original_hash == '8B9B25B9450238DBC8ADB595657C240FA601085DED9A250C648BFE8F64C26DC5', 'Unexpected original DLL'
    assert translated_hash == '2CF9FD1CEF36AB41BE5CC1EDADCB189D6D7E7A40D678707C7CB22389A9888458', 'Unexpected Greek DLL'
    size = a.original.stat().st_size
    assert size == a.translated.stat().st_size
    a.output.parent.mkdir(parents=True, exist_ok=True)
    count = total = offset = 0
    with a.original.open('rb') as old, a.translated.open('rb') as new, a.output.open('wb') as raw:
        with gzip.GzipFile(filename='', fileobj=raw, mode='wb', mtime=0) as out:
            out.write(b'SPKGR001' + struct.pack('<q', size))
            while True:
                left, right = old.read(1024 * 1024), new.read(1024 * 1024)
                if not left:
                    break
                if left != right:
                    # Include only differing byte runs; no entire application resources.
                    start = None
                    for i in range(len(left)):
                        if left[i] != right[i]:
                            if start is None:
                                start = i
                        elif start is not None:
                            data = right[start:i]
                            out.write(struct.pack('<qi', offset + start, len(data)) + data)
                            count += 1
                            total += len(data)
                            start = None
                    if start is not None:
                        data = right[start:]
                        out.write(struct.pack('<qi', offset + start, len(data)) + data)
                        count += 1
                        total += len(data)
                offset += len(left)
            out.write(struct.pack('<qi', -1, 0))
    report = dict(version='3.6.1.22676', original_sha256=original_hash,
                  greek_sha256=translated_hash, dll_size=size,
                  delta_sha256=sha(a.output), delta_size=a.output.stat().st_size,
                  changed_bytes=total, records=count)
    a.output.with_suffix('.json').write_text(json.dumps(report, indent=2)+'\n', encoding='utf-8')
    print(json.dumps(report, indent=2))

if __name__ == '__main__':
    main()
