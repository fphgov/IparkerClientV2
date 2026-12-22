"""xlsx tisztítása publikus repóhoz: szerző-metaadat, megjegyzések, nyomtatóbeállítások,
abszolút útvonal törlése. A cellatartalom nem változik.
Használat: python docs/spec/xlsx_tisztitas.py <forrás.xlsx> <cél.xlsx>
"""
import posixpath
import re
import sys
import zipfile

REMOVE = re.compile(
    r"^xl/(comments\d*\.xml|threadedComments/.*|persons/.*|drawings/vmlDrawing\d*\.vml|printerSettings/.*)$"
)


def resolve(rels_path, target):
    # xl/worksheets/_rels/sheet1.xml.rels -> base xl/worksheets
    base = posixpath.dirname(posixpath.dirname(rels_path))
    if target.startswith("/"):
        return target[1:]
    return posixpath.normpath(posixpath.join(base, target))


def main(src, dst):
    zin = zipfile.ZipFile(src)
    names = zin.namelist()
    data = {n: zin.read(n) for n in names}
    removed = {n for n in names if REMOVE.match(n)}
    removed_ids = {}  # forrásrész -> eltávolított rId-k

    for n in names:
        if not n.endswith(".rels") or n in removed:
            continue
        txt = data[n].decode("utf-8")
        src_part = posixpath.join(
            posixpath.dirname(posixpath.dirname(n)), posixpath.basename(n)[: -len(".rels")]
        )
        ids = set()

        def drop(m):
            target = re.search(r'Target="([^"]+)"', m.group(0)).group(1)
            if resolve(n, target) in removed:
                ids.add(re.search(r'Id="([^"]+)"', m.group(0)).group(1))
                return ""
            return m.group(0)

        txt = re.sub(r"<Relationship [^>]*/>", drop, txt)
        removed_ids[src_part] = ids
        data[n] = txt.encode("utf-8")

    for part, ids in removed_ids.items():
        if not ids or part not in data:
            continue
        txt = data[part].decode("utf-8")
        for rid in ids:
            txt = re.sub(r'<legacyDrawing r:id="%s"\s*/>' % re.escape(rid), "", txt)
            txt = re.sub(r'\s+r:id="%s"' % re.escape(rid), "", txt)
            assert f'"{rid}"' not in txt, (part, rid)
        data[part] = txt.encode("utf-8")

    ct = data["[Content_Types].xml"].decode("utf-8")
    ct = re.sub(
        r'<Override PartName="/([^"]+)"[^>]*/>',
        lambda m: "" if m.group(1) in removed else m.group(0),
        ct,
    )
    data["[Content_Types].xml"] = ct.encode("utf-8")

    core = data["docProps/core.xml"].decode("utf-8")
    core = re.sub(r"(<dc:creator>)[^<]*(</dc:creator>)", r"\1\2", core)
    core = re.sub(r"(<cp:lastModifiedBy>)[^<]*(</cp:lastModifiedBy>)", r"\1\2", core)
    data["docProps/core.xml"] = core.encode("utf-8")

    wb = data["xl/workbook.xml"].decode("utf-8")
    wb = re.sub(r"<mc:AlternateContent[^>]*>\s*<mc:Choice[^>]*>\s*<x15ac:absPath[^>]*/>\s*</mc:Choice>\s*</mc:AlternateContent>", "", wb)
    wb = re.sub(r"<x15ac:absPath[^>]*/>", "", wb)
    wb = re.sub(r"<fileSharing[^>]*/>", "", wb)
    data["xl/workbook.xml"] = wb.encode("utf-8")

    with zipfile.ZipFile(dst, "w", zipfile.ZIP_DEFLATED) as zout:
        for n in names:
            if n in removed:
                continue
            info = zipfile.ZipInfo(n, date_time=zin.getinfo(n).date_time)
            info.compress_type = zipfile.ZIP_DEFLATED
            zout.writestr(info, data[n])
    print(f"{src} -> {dst}; törölt részek: {sorted(removed)}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
