"""CSP for self-contained LogGuard documents. No network or external dependencies."""
import base64
import hashlib
import re
from html.parser import HTMLParser


class InlineBlocks(HTMLParser):
    """Collect the exact inline script and stylesheet text, excluding inert JSON."""
    def __init__(self):
        super().__init__(convert_charrefs=False)
        self.blocks = {"script": [], "style": []}
        self.active = None

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag in self.blocks and not (tag == "script" and attrs.get("type") == "application/json"):
            if "src" in attrs:
                raise ValueError("External scripts are forbidden.")
            self.active = tag

    def handle_data(self, text):
        if self.active:
            digest = hashlib.sha256(text.encode("utf-8")).digest()
            self.blocks[self.active].append("'sha256-" + base64.b64encode(digest).decode("ascii") + "'")

    def handle_endtag(self, tag):
        if tag == self.active:
            self.active = None


def protect(html, *, embedded_picture=False):
    """Recalculate pins after localization. Insert the policy before any resources."""
    html = html.replace("\r\n", "\n").replace("\r", "\n")
    html = re.sub(r'<meta http-equiv="Content-Security-Policy" content="[^"]*">\n?', '', html)
    parser = InlineBlocks()
    parser.feed(html)
    parser.close()
    directives = [
        "default-src 'none'", "connect-src 'none'", "form-action 'none'", "base-uri 'none'",
        "object-src 'none'", "frame-src 'none'", "worker-src 'none'", "manifest-src 'none'",
        "media-src 'none'", "font-src 'none'", "img-src data:" if embedded_picture else "img-src 'none'",
        "script-src-attr 'none'", "style-src-attr 'none'",
    ]
    for tag, pins in parser.blocks.items():
        directives.append(tag + "-src " + (" ".join(pins) or "'none'"))
    policy = '<meta http-equiv="Content-Security-Policy" content="' + "; ".join(directives) + '">'
    if '<meta name="referrer"' not in html:
        policy += '\n<meta name="referrer" content="no-referrer">'
    if '<meta http-equiv="x-dns-prefetch-control"' not in html:
        policy += '\n<meta http-equiv="x-dns-prefetch-control" content="off">'
    lines = html.split("\n", 2)
    if len(lines) != 3 or '<meta charset="utf-8">' not in lines[1]:
        raise ValueError("Expected the charset and viewport on line two.")
    return "\n".join([*lines[:2], policy, lines[2]])
