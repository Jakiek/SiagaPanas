#!/usr/bin/env python3
"""Pembuat hash password akun demo SiagaPanas (format kontrak domain).

Format: pbkdf2-sha256$100000$<salt base64>$<hash base64>
Algoritma: PBKDF2-HMAC-SHA256, 100.000 iterasi, salt 16 byte, hash 32 byte,
base64 standar dengan padding. Sama dengan SiagaPanas.Core.Keamanan.PasswordHasher.

Salt akun demo DIKUNCI (konstanta heksadesimal di bawah, dibuat sekali dengan os.urandom(16))
supaya keluaran skrip ini selalu sama dan bisa diperiksa terhadap seed.sql. Ini hanya untuk akun
demo yang passwordnya memang dipublikasikan di docs/kontrak-domain.md, bukan password pribadi.

Pemakaian:
  python3 database/alat/buat_hash.py              # cetak potongan SQL untuk seed.sql
  python3 database/alat/buat_hash.py --cek        # periksa bahwa seed.sql memuat hash yang benar
  python3 database/alat/buat_hash.py --acak       # salt acak baru (hasilnya tidak sama dengan seed.sql)
"""
import base64
import hashlib
import os
import re
import sys
from pathlib import Path

ITERASI = 100_000
PANJANG_HASH = 32
PANJANG_SALT = 16

# (username, password, peran, nama, salt heksadesimal 16 byte)
AKUN_DEMO = [
    ("admin",   "SiagaPanas#2026", "admin",   "Administrator Demo", "aec76c7aff87c96a0528bee738cb1dc1"),
    ("petugas", "Petugas#2026",    "petugas", "Petugas Demo",       "4c5c49448fe44e56971e3234b7c774e5"),
]


def buat_hash(password: str, salt: bytes) -> str:
    h = hashlib.pbkdf2_hmac("sha256", password.encode("utf-8"), salt, ITERASI, PANJANG_HASH)
    return "pbkdf2-sha256${}${}${}".format(
        ITERASI, base64.b64encode(salt).decode("ascii"), base64.b64encode(h).decode("ascii"))


def verifikasi(password: str, tersimpan: str) -> bool:
    awalan, iterasi, salt_b64, hash_b64 = tersimpan.split("$")
    if awalan != "pbkdf2-sha256":
        return False
    salt = base64.b64decode(salt_b64)
    harapan = base64.b64decode(hash_b64)
    h = hashlib.pbkdf2_hmac("sha256", password.encode("utf-8"), salt, int(iterasi), len(harapan))
    import hmac
    return hmac.compare_digest(h, harapan)


def main(argv):
    acak = "--acak" in argv
    hasil = []
    for username, password, peran, nama, salt_hex in AKUN_DEMO:
        salt = os.urandom(PANJANG_SALT) if acak else bytes.fromhex(salt_hex)
        hasil.append((username, peran, nama, buat_hash(password, salt)))

    if "--cek" in argv:
        seed = (Path(__file__).resolve().parent.parent / "seed.sql").read_text(encoding="utf-8")
        gagal = 0
        for (username, password, *_), (_, _, _, h) in zip(AKUN_DEMO, hasil):
            ada = h in seed
            cocok = False
            for m in re.finditer(r"pbkdf2-sha256\$\d+\$[A-Za-z0-9+/=]+\$[A-Za-z0-9+/=]+", seed):
                if verifikasi(password, m.group(0)):
                    cocok = True
            print("{:8s} literal identik: {}   password cocok dengan salah satu hash: {}".format(username, ada, cocok))
            if not (ada and cocok):
                gagal += 1
        return 1 if gagal else 0

    print("-- Dihasilkan oleh database/alat/buat_hash.py")
    for username, peran, nama, h in hasil:
        print("('{}', '{}', '{}', '{}')".format(username, h, nama, peran))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
