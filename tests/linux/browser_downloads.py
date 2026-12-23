import re
from functools import partial
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer
from threading import Thread
from pathlib import Path
import os

from playwright.sync_api import sync_playwright

class QuietHandler(SimpleHTTPRequestHandler):
    def log_message(self, *args):
        pass

    # The deployed page has the README pictures next to it.
    def translate_path(self, path):
        if path.startswith("/gallery/"):
            return str(repository / "docs" / path.split("?")[0].lstrip("/"))
        return super().translate_path(path)


repository = Path(__file__).resolve().parents[2]
site = repository / "site"
server = ThreadingHTTPServer(("127.0.0.1", 0), partial(QuietHandler, directory=site))
Thread(target=server.serve_forever, daemon=True).start()
root = f"http://127.0.0.1:{server.server_port}/"
languages = ("tr", "en", "zh", "hi", "es", "ar", "fr", "bn", "pt", "ru", "ur")

with sync_playwright() as playwright:
    browser = playwright.chromium.launch(executable_path=os.environ.get("BLESSED_CHROMIUM"), args=["--no-sandbox"])
    for locale in languages:
        page = browser.new_page(locale=locale, viewport={"width": 390, "height": 850})
        page.goto(root)
        assert page.locator("html").get_attribute("lang") == locale
        assert page.locator("html").get_attribute("dir") == ("rtl" if locale in ("ar", "ur") else "ltr")
        downloads = page.locator(".download")
        assert downloads.count() == 4
        links = [downloads.nth(index).get_attribute("href") for index in range(4)]
        windows_version = r"/releases/download/v(?P<version>\d+\.\d+\.\d+)-preview/BlessedLine-(?P=version)-win-"
        setup = re.search(windows_version.removesuffix("win-") + r"Setup-x64\.exe$", links[0])
        x64 = re.search(windows_version + r"x64\.7z$", links[1])
        x86 = re.search(windows_version + r"x86\.7z$", links[2])
        assert setup and x64 and x86 and setup["version"] == x64["version"] == x86["version"]
        assert page.locator(".primary").get_attribute("href") == links[0]
        assert re.search(r"/releases/download/v(?P<version>\d+\.\d+\.\d+)-preview/BlessedLine-(?P=version)-linux\.tar\.gz$", links[3])
        assert page.evaluate("document.documentElement.scrollWidth === innerWidth")
        page.close()
    page = browser.new_page(locale="en-US", viewport={"width": 1280, "height": 850})
    page.goto(root)
    assert page.locator("h1").text_content() == "Track your internet usage."
    page.select_option("#language", "tr")
    assert page.locator("h1").text_content() == "İnternet kullanımını takip et."
    assert page.url.endswith("?lang=tr")
    for language in ("en", "tr"):
        page.click(f"[data-language={language}]")
        assert page.locator("html").get_attribute("lang") == language
        pictures = page.locator("[data-picture]")
        for index in range(pictures.count()):
            picture = pictures.nth(index)
            assert re.search(rf"[-/]{language}[./]", picture.get_attribute("src"))
            picture.scroll_into_view_if_needed()
            picture.evaluate("image => image.decode()")
    browser.close()

server.shutdown()
server.server_close()
print("11 language layouts, mobile bounds, language switching, pictures and download targets passed.")
