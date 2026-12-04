"""Serve a Lifetopia Web build locally for browser tests (Playwright) - Python standard library only.

Usage (from the repository root):
    python -I Tools/Web/serve_build.py Builds/Web/<BuildName> [port]

- Binds to 127.0.0.1 only (default port 8765).
- Sends `Content-Encoding: br` for *.br files and the correct Content-Type (wasm, js, data), like
  Cloudflare Pages does for this project. Never open a build with file://.
- `Cache-Control: no-cache` on every response, as on production (see WEB-DEPLOYMENT.md).
"""
import http.server
import os
import sys

TYPES = {
    ".wasm": "application/wasm",
    ".js": "application/javascript",
    ".data": "application/octet-stream",
    ".json": "application/json",
    ".html": "text/html; charset=utf-8",
    ".svg": "image/svg+xml",
    ".png": "image/png",
}


class BuildHandler(http.server.SimpleHTTPRequestHandler):
    def guess_type(self, path):
        base = path[:-3] if path.endswith(".br") else path
        return TYPES.get(os.path.splitext(base)[1].lower(), "application/octet-stream")

    def end_headers(self):
        if self.path.split("?")[0].endswith(".br"):
            self.send_header("Content-Encoding", "br")
        self.send_header("Cache-Control", "no-cache")
        super().end_headers()

    def log_message(self, fmt, *args):
        pass


def main():
    if len(sys.argv) < 2 or not os.path.isdir(sys.argv[1]):
        print("usage: serve_build.py <build folder> [port]")
        return 1
    port = int(sys.argv[2]) if len(sys.argv) > 2 else 8765
    root = os.path.abspath(sys.argv[1])
    handler = lambda *a, **k: BuildHandler(*a, directory=root, **k)
    with http.server.ThreadingHTTPServer(("127.0.0.1", port), handler) as httpd:
        print(f"Serving {root} on http://127.0.0.1:{port}/", flush=True)
        httpd.serve_forever()
    return 0


if __name__ == "__main__":
    sys.exit(main())
