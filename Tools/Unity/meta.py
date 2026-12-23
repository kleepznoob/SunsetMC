"""Writes a .meta file next to every asset that has none, with an id made from its path, so ids never change
between machines. Unity fills in the import settings itself. Run from the repo root: python3 Tools/Unity/meta.py"""
import hashlib, os, sys

made = 0
ids = {}
for folder, dirs, files in os.walk("Assets"):
    dirs[:] = sorted(d for d in dirs if not d.startswith(".") and not d.endswith("~"))
    for name in dirs + sorted(files):
        path = os.path.join(folder, name).replace(os.sep, "/")
        if name.startswith("."):
            continue
        if name.endswith(".meta"):
            if not os.path.exists(path[:-5]):
                print("left over:", path)
            continue
        if not os.path.exists(path + ".meta"):
            with open(path + ".meta", "w", newline="\n") as f:
                f.write("fileFormatVersion: 2\nguid: %s\n" % hashlib.md5(path.encode()).hexdigest())
                if os.path.isdir(path):
                    f.write("folderAsset: yes\n")
            made += 1
        with open(path + ".meta") as f:
            guid = next(l for l in f if l.startswith("guid:")).split()[1]
        if guid in ids:
            sys.exit("same id twice: %s and %s" % (path, ids[guid]))
        ids[guid] = path
print("%d assets, %d new .meta files" % (len(ids), made))
