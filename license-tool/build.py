#!/usr/bin/env python3
"""Builds the one-file tool:  html/template.html + vendor/nacl-fast.min.js + assets/logo_small.b64  ->
   android/app/src/main/assets/index.html (inside the APK)  and  dist/Jet_License_Mobile.html (the same page for a phone browser).
No key / secret is ever read or written here: the tool asks for them on the phone."""
import pathlib
B = pathlib.Path(__file__).parent
t = (B / 'html' / 'template.html').read_text(encoding='utf-8')
nacl = (B / 'vendor' / 'nacl-fast.min.js').read_text(encoding='utf-8').replace('</script', '<\\/script')
logo = (B / 'assets' / 'logo_small.b64').read_text().strip()
ver = (B / 'VERSION').read_text().strip()
out = t.replace('@@NACL@@', nacl).replace('@@LOGO@@', logo).replace('@@VERSION@@', ver)
assert '@@' not in out
(B / 'dist').mkdir(exist_ok=True); (B / 'dist' / 'Jet_License_Mobile.html').write_text(out, encoding='utf-8')
a = B / 'android' / 'app' / 'src' / 'main' / 'assets'; a.mkdir(parents=True, exist_ok=True); (a / 'index.html').write_text(out, encoding='utf-8')
print('ok', len(out), 'bytes, version', ver)
