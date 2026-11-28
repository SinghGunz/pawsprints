"""Patch Unity WebGL index.html & style.css to exact 16:9 responsive HD-2D Twilight viewport."""
import os
import sys


def patch(webgl_dir):
    idx = os.path.join(webgl_dir, "index.html")
    css = os.path.join(webgl_dir, "TemplateData", "style.css")

    h = open(idx, encoding="utf-8").read()
    h = h.replace('width="960" height="600"', 'width="1280" height="720"')
    old_lf = 'fullscreenContainer.style.width = "960px";\n        fullscreenContainer.style.height = "600px";'
    old_crlf = 'fullscreenContainer.style.width = "960px";\r\n        fullscreenContainer.style.height = "600px";'
    new_js = (
        'fullscreenContainer.style.width = "min(100vw, calc((100vh - 38px) * 16 / 9))";\n'
        '        fullscreenContainer.style.height = "min(calc(100vh - 38px), calc(100vw * 9 / 16))";'
    )
    h = h.replace(old_crlf, new_js).replace(old_lf, new_js)
    open(idx, "w", encoding="utf-8").write(h)

    c = open(css, encoding="utf-8").read()
    c = c.replace("body { padding: 0; margin: 0 }", "body { padding: 0; margin: 0; background: #1C1829; overflow: hidden }")
    if ":fullscreen" not in c:
        c = c.replace(
            "#unity-fullscreen-container { position: relative; }",
            "#unity-fullscreen-container { position: relative; }\n#unity-fullscreen-container:fullscreen { width: 100vw !important; height: 100vh !important; }",
        )
    c = c.replace("background: #1F1F20", "background: #1C1829")
    open(css, "w", encoding="utf-8").write(c)
    print("Patched WebGL 16:9 twilight viewport cleanly ->", webgl_dir)


if __name__ == "__main__":
    patch(sys.argv[1])
