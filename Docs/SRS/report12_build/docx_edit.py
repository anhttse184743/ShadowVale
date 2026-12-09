"""Sửa trực tiếp file docx gốc của nhóm (xuất từ Google Docs) mà vẫn giữ bìa, mục lục và định dạng.

Mọi đoạn, bảng mới đều nhân bản từ một đoạn/bảng có sẵn trong chính file đó, nên phông và lề giống bản gốc.
Chuỗi [[...]] thành chữ tô vàng (chỗ nhóm phải điền hoặc chốt). Chuỗi **...** in đậm.
"""
import copy
import re

from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm

W = "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}"
TOKEN = re.compile(r"(\[\[.+?\]\]|\*\*.+?\*\*)")


def _txt(el):
    return "".join(t.text or "" for t in el.iter(W + "t"))


# Thứ tự phần tử con theo schema OOXML; Word từ chối mở (hộp thoại "unreadable content") nếu sai thứ tự.
RPR_ORDER = ("rStyle rFonts b bCs i iCs caps smallCaps strike dstrike outline shadow emboss imprint noProof "
             "snapToGrid vanish webHidden color spacing w kern position sz szCs highlight u effect bdr shd fitText "
             "vertAlign rtl cs em lang eastAsianLayout specVanish oMath").split()
PPR_ORDER = ("pStyle keepNext keepLines pageBreakBefore framePr widowControl numPr suppressLineNumbers pBdr shd tabs "
             "suppressAutoHyphens kinsoku wordWrap overflowPunct topLinePunct autoSpaceDE autoSpaceDN bidi "
             "adjustRightInd snapToGrid spacing ind contextualSpacing mirrorIndents suppressOverlap jc textDirection "
             "textAlignment textboxTightWrap outlineLvl divId cnfStyle rPr sectPr pPrChange").split()
TCPR_ORDER = ("cnfStyle tcW gridSpan hMerge vMerge tcBorders shd noWrap tcMar textDirection tcFitText vAlign "
              "hideMark").split()


def _sort_children(el, order):
    rank = {W + n: i for i, n in enumerate(order)}
    kids = list(el)
    keyed = sorted(enumerate(kids), key=lambda t: (rank.get(t[1].tag, len(order)), t[0]))
    if [k for _, k in keyed] != kids:
        for k in kids:
            el.remove(k)
        for _, k in keyed:
            el.append(k)


def normalize(root):
    """Sắp lại rPr, pPr, tcPr của cả tài liệu theo đúng thứ tự schema."""
    for el in root.iter(W + "rPr"):
        _sort_children(el, RPR_ORDER)
    for el in root.iter(W + "pPr"):
        _sort_children(el, PPR_ORDER)
    for el in root.iter(W + "tcPr"):
        _sort_children(el, TCPR_ORDER)


class Editor:
    def __init__(self, doc):
        self.doc = doc
        self.body = doc.element.body

    def save(self, path):
        normalize(self.body)
        self.doc.save(path)

    # ---------- tìm ----------
    def p(self, start, style=None, nth=0):
        """Đoạn đầu tiên (thứ nth) có nội dung bắt đầu bằng start."""
        hits = []
        # chỉ đoạn nằm thẳng trong thân văn bản: bỏ qua mục lục (sdt) và ô bảng
        for el in self.body.findall(W + "p"):
            if _txt(el).strip().startswith(start):
                if style:
                    ps = el.find(W + "pPr/" + W + "pStyle")
                    sid = ps.get(W + "val") if ps is not None else ""
                    if style.replace(" ", "").lower() not in sid.replace(" ", "").lower():
                        continue
                hits.append(el)
        if len(hits) <= nth:
            raise KeyError(f"không thấy đoạn: {start!r}")
        return hits[nth]

    def tbl(self, index):
        return self.doc.tables[index]._tbl

    # ---------- chữ ----------
    @staticmethod
    def _rpr_of(p_el):
        r = p_el.find(W + "r")
        rpr = r.find(W + "rPr") if r is not None else None
        rpr = copy.deepcopy(rpr) if rpr is not None else OxmlElement("w:rPr")
        for tag in ("b", "bCs", "highlight", "i", "iCs"):
            for e in rpr.findall(W + tag):
                rpr.remove(e)
        return rpr

    @staticmethod
    def _flag(rpr, tag, val=None):
        e = OxmlElement("w:" + tag)
        if val is not None:
            e.set(qn("w:val"), val)
        # thứ tự trong rPr không chặt với Word, chèn đầu cho chắc
        rpr.insert(0, e)

    def fill(self, p_el, text, bold=False, italic=False, size=None, rpr=None):
        """Thay toàn bộ chữ của đoạn p_el, giữ pPr."""
        base = rpr if rpr is not None else self._rpr_of(p_el)
        for child in list(p_el):
            if child.tag != W + "pPr":
                p_el.remove(child)
        for part in TOKEN.split(text):
            if not part:
                continue
            hl = part.startswith("[[")
            b = bold or part.startswith("**")
            if hl:
                part = "[" + part[2:-2] + "]"
            elif part.startswith("**"):
                part = part[2:-2]
            r = OxmlElement("w:r")
            rp = copy.deepcopy(base)
            if size:
                for tag in ("sz", "szCs"):
                    for e in rp.findall(W + tag):
                        rp.remove(e)
                    e = OxmlElement("w:" + tag)
                    e.set(qn("w:val"), str(int(size * 2)))
                    rp.append(e)
            if b:
                self._flag(rp, "bCs"); self._flag(rp, "b")
            if italic:
                self._flag(rp, "iCs"); self._flag(rp, "i")
            if hl:
                e = OxmlElement("w:highlight")
                e.set(qn("w:val"), "yellow")
                rp.append(e)
            r.append(rp)
            t = OxmlElement("w:t")
            t.set("{http://www.w3.org/XML/1998/namespace}space", "preserve")
            t.text = part
            r.append(t)
            p_el.append(r)
        return p_el

    def clone(self, ref_p, text, **kw):
        new = copy.deepcopy(ref_p)
        for tag in ("bookmarkStart", "bookmarkEnd"):
            for e in new.iter(W + tag):
                e.getparent().remove(e)
        return self.fill(new, text, **kw)

    @staticmethod
    def after(anchor, *els):
        for el in els:
            anchor.addnext(el)
            anchor = el
        return anchor

    @staticmethod
    def before(anchor, el):
        anchor.addprevious(el)
        return el

    @staticmethod
    def remove(el):
        el.getparent().remove(el)

    @staticmethod
    def keep_next(p_el, on=True):
        ppr = p_el.find(W + "pPr")
        if ppr is None:
            ppr = OxmlElement("w:pPr"); p_el.insert(0, ppr)
        for e in ppr.findall(W + "keepNext"):
            ppr.remove(e)
        e = OxmlElement("w:keepNext"); e.set(qn("w:val"), "1" if on else "0")
        ppr.insert(0, e)

    @staticmethod
    def align(p_el, val):
        ppr = p_el.find(W + "pPr")
        for e in ppr.findall(W + "jc"):
            ppr.remove(e)
        e = OxmlElement("w:jc"); e.set(qn("w:val"), val)
        ppr.append(e)

    @staticmethod
    def spacing(p_el, before=None, after=None):
        ppr = p_el.find(W + "pPr")
        sp = ppr.find(W + "spacing")
        if sp is None:
            sp = OxmlElement("w:spacing"); ppr.append(sp)
        if before is not None:
            sp.set(qn("w:before"), str(int(before * 20)))
        if after is not None:
            sp.set(qn("w:after"), str(int(after * 20)))

    @staticmethod
    def no_indent(p_el):
        ppr = p_el.find(W + "pPr")
        for e in ppr.findall(W + "ind"):
            ppr.remove(e)

    def caption(self, ref_p, text, keep_next=False):
        c = self.clone(ref_p, text, italic=True, size=10)
        self.no_indent(c)
        self.spacing(c, before=8, after=4)
        self.align(c, "center")
        self.keep_next(c, keep_next)
        return c

    # ---------- bảng ----------
    def table(self, tmpl_tbl, headers, rows, widths_cm, body_size=10):
        """Bảng mới nhân bản từ tmpl_tbl (hàng 0 = tiêu đề, hàng 1 = mẫu thân bảng)."""
        tbl = copy.deepcopy(tmpl_tbl)
        trs = tbl.findall(W + "tr")
        hdr_tr, body_tr = trs[0], trs[1]
        for tr in trs:
            tbl.remove(tr)
        twips = [int(Cm(w).twips) for w in widths_cm]
        grid = tbl.find(W + "tblGrid")
        for g in list(grid):
            grid.remove(g)
        for tw in twips:
            g = OxmlElement("w:gridCol"); g.set(qn("w:w"), str(tw)); grid.append(g)
        tblw = tbl.find(W + "tblPr/" + W + "tblW")
        if tblw is not None:
            tblw.set(qn("w:w"), str(sum(twips))); tblw.set(qn("w:type"), "dxa")
        ind = tbl.find(W + "tblPr/" + W + "tblInd")
        if ind is not None:
            ind.set(qn("w:w"), "0")

        def make_row(tmpl_tr, values, bold, size, header):
            tr = copy.deepcopy(tmpl_tr)
            tcs = tr.findall(W + "tc")
            tc_t = tcs[0]
            for tc in tcs:
                tr.remove(tc)
            trpr = tr.find(W + "trPr")
            if trpr is None:
                trpr = OxmlElement("w:trPr"); tr.insert(0, trpr)
            for tag in ("cantSplit", "tblHeader"):
                for e in trpr.findall(W + tag):
                    trpr.remove(e)
            e = OxmlElement("w:cantSplit"); e.set(qn("w:val"), "1"); trpr.append(e)
            if header:
                e = OxmlElement("w:tblHeader"); e.set(qn("w:val"), "1"); trpr.append(e)
            for v, tw in zip(values, twips):
                tc = copy.deepcopy(tc_t)
                tcpr = tc.find(W + "tcPr")
                if tcpr is None:
                    tcpr = OxmlElement("w:tcPr"); tc.insert(0, tcpr)
                for e in tcpr.findall(W + "tcW") + tcpr.findall(W + "gridSpan") + tcpr.findall(W + "vMerge"):
                    tcpr.remove(e)
                e = OxmlElement("w:tcW"); e.set(qn("w:w"), str(tw)); e.set(qn("w:type"), "dxa")
                tcpr.insert(0, e)
                ps = tc.findall(W + "p")
                ptmpl = ps[0]
                for p in ps:
                    tc.remove(p)
                items = v if isinstance(v, list) else [v]
                for item in items:
                    p = copy.deepcopy(ptmpl)
                    ppr = p.find(W + "pPr")
                    if ppr is not None:
                        for j in ppr.findall(W + "jc") + ppr.findall(W + "ind"):
                            ppr.remove(j)
                        if header:
                            self.keep_next(p, True)
                    self.fill(p, item, bold=bold, size=size)
                    tc.append(p)
                tr.append(tc)
            return tr

        tbl.append(make_row(hdr_tr, headers, True, None, True))
        for r in rows:
            tbl.append(make_row(body_tr, r, False, body_size, False))
        return tbl

    def set_cell(self, tbl, row, col, value, bold=False, size=None):
        tr = tbl.findall(W + "tr")[row]
        tc = tr.findall(W + "tc")[col]
        ps = tc.findall(W + "p")
        ref = ps[0]
        rpr = None
        for p in ps:
            if p.find(W + "r") is not None:
                rpr = self._rpr_of(p)
                break
        for p in ps[1:]:
            tc.remove(p)
        self.fill(ref, value, bold=bold, size=size, rpr=rpr)

    # ---------- hình ----------
    def picture(self, ref_p, path, width_cm):
        tmp = self.doc.add_paragraph()
        tmp.add_run().add_picture(path, width=Cm(width_cm))
        new = copy.deepcopy(ref_p)
        for child in list(new):
            if child.tag != W + "pPr":
                new.remove(child)
        self.no_indent(new)
        self.align(new, "center")
        self.keep_next(new, True)
        for r in tmp._p.findall(W + "r"):
            new.append(r)
        self.remove(tmp._p)
        return new
