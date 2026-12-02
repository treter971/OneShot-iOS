#!/usr/bin/env python3
"""Inspecte un dossier de jeu (ta propre copie) et dit si les binaires sont du
.NET IL chargeable sur iOS (interpréteur Mono) ou du code natif (NativeAOT).

Usage : python3 -I inspect_game.py "/chemin/vers/OneShot World Machine Edition"
N'envoie rien nulle part, ne copie rien : lecture seule.
"""
import os, struct, sys, json

MARKERS = [b"MonoGame.Framework", b"FNA", b"Microsoft.Xna.Framework", b"Steamworks",
           b"fmodstudio", b"fmod", b"SDL2", b"System.Private.CoreLib", b"mscorlib"]

def pe_info(path):
    with open(path, "rb") as f:
        data = f.read()
    if data[:2] != b"MZ" or len(data) < 0x40:
        return None
    pe = struct.unpack_from("<I", data, 0x3C)[0]
    if data[pe:pe+4] != b"PE\0\0":
        return None
    machine = struct.unpack_from("<H", data, pe+4)[0]
    opt = pe + 24
    magic = struct.unpack_from("<H", data, opt)[0]
    dd = opt + (96 if magic == 0x10B else 112)  # data directories
    clr_rva, clr_size = struct.unpack_from("<II", data, dd + 14*8)
    found = sorted({m.decode() for m in MARKERS if m in data})
    return {"managed": clr_size > 0, "machine": hex(machine), "size": len(data), "refs": found}

def macho_kind(path):
    with open(path, "rb") as f:
        head = f.read(4)
    return head in (b"\xcf\xfa\xed\xfe", b"\xca\xfe\xba\xbe", b"\xbe\xba\xfe\xca")

def main(root):
    report = {"managed": [], "native": [], "macho": [], "content": {}}
    for d, _, files in os.walk(root):
        for n in files:
            p = os.path.join(d, n); rel = os.path.relpath(p, root)
            ext = os.path.splitext(n)[1].lower()
            report["content"][ext] = report["content"].get(ext, 0) + 1
            if ext in (".dll", ".exe") and os.path.isfile(p):
                info = pe_info(p)
                if info:
                    (report["managed"] if info["managed"] else report["native"]).append({"file": rel, **info})
            elif ext in ("", ".dylib") and os.path.isfile(p) and os.path.getsize(p) > 4 and macho_kind(p):
                report["macho"].append(rel)
    print(json.dumps(report, indent=2, ensure_ascii=False))
    print("\n=== Verdict ===")
    game = [m for m in report["managed"] if any(r in m["refs"] for r in ("MonoGame.Framework", "Microsoft.Xna.Framework", "FNA"))]
    if game:
        print("OK : assemblies .NET IL trouvées qui référencent XNA/MonoGame :")
        for g in game: print("  -", g["file"])
        print("Le launcher peut les charger avec l'interpréteur .NET iOS.")
    elif report["managed"]:
        print("Des DLL .NET existent mais aucune ne référence MonoGame/XNA : envoie ce rapport pour analyse.")
    else:
        print("BLOQUANT : aucun IL .NET. Le jeu semble compilé en natif (NativeAOT) : il ne peut pas être chargé tel quel sur iOS.")
    xnb = report["content"].get(".xnb", 0); banks = report["content"].get(".bank", 0)
    print(f"Contenu : {xnb} fichiers .xnb, {banks} banques FMOD .bank")

if __name__ == "__main__":
    if len(sys.argv) != 2: sys.exit(__doc__)
    main(sys.argv[1])
