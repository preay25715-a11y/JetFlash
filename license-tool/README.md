# Jet License — ตัวออก License บนมือถือ (เปรียวจูนเนอร์)

แอป Android (APK) ใช้ออก License ให้ลูกค้าจากมือถือของร้าน (อยู่ในโฟลเดอร์ `license-tool/` ของ repo JetFlash ซึ่งเป็น **สาธารณะ**)

> ในนี้มีแต่โค้ดตัวออก License — **ไม่มีกุญแจ/SECRET ใด ๆ** ห้ามเพิ่มกุญแจหรือไฟล์ `.jks` ลงใน repo นี้เด็ดขาด

## ออกได้ 4 แบบ
| ผลิตภัณฑ์ | รูปแบบคีย์ | ต้องมีอะไรในแอป |
|---|---|---|
| Honda App — **คีย์สั้น** | `PERM-AB12CD34` / `20271231-AB12CD34` (HMAC-SHA256 ของ `HONDA\|รหัสเครื่อง\|วันหมดอายุ`) | SECRET (ตัวเดียวกับ Actions secret `HONDA_LICENSE_SECRET` ของ repo Jet_HONDA_APP) |
| Honda App — คีย์ยาว (เดิม) | `base64url(JSON).base64url(ลายเซ็น Ed25519)` | Private seed 64 ตัว (ไฟล์ `JET_LICENSE_PRIVATE_SEED.txt`) |
| Jet Flash | `PERM-AB12CD34` / `yyyymmdd-AB12CD34` (HMAC-SHA256 ของ `MID\|วันหมดอายุ`) | SECRET ของ Jet Flash |
| Jet ECU Remap | `JET1-<payload>.<ลายเซ็น>` — ECDSA P-256/SHA-256 (r‖s) ของ `รหัสเครื่อง16ตัว\|Jet ECU Remap\|yyyyMMdd หรือ 0\|ชื่อ` (ตรงกับ `License.vb` ของ JetECURemap) | กุญแจส่วนตัวกลางจาก LicenseMaker (วางได้ทั้ง PEM / base64 / JWK / hex) — แอปตรวจว่าเป็นคู่กับกุญแจสาธารณะของ Jet ECU Remap ก่อนบันทึก |

## กุญแจอยู่ที่ไหน
**ไม่มีกุญแจ/SECRET ใดอยู่ใน repo หรือใน APK** — ผู้ใช้วางเองในแอปครั้งเดียว (⚙) เก็บในมือถือเครื่องนั้น ตั้งรหัสผ่านเพื่อเข้ารหัสกุญแจได้ (PBKDF2-SHA256 200000 รอบ → AES-GCM)
- แอปปิดการแคปหน้าจอ (FLAG_SECURE) ปิดการสำรองข้อมูล (`allowBackup=false`) และหน้าเว็บในแอปเชื่อมต่อเซิร์ฟเวอร์ใดไม่ได้ (CSP + ตัวกรองคำขอใน `MainActivity`)
- ถอนการติดตั้งแอป = กุญแจและประวัติในเครื่องหายหมด (เก็บ SECRET/seed สำรองไว้ที่ปลอดภัย)
- กุญแจเซ็น APK ไม่อยู่ใน repo: ถ้าต้องการให้อัปเดตทับแอปเดิมได้โดยกุญแจในเครื่องไม่หาย ให้เพิ่ม Actions secret `LICENSE_TOOL_KEYSTORE_B64` (ไฟล์ .jks เข้ารหัส base64, alias `jetlic`) และ `LICENSE_TOOL_KEYSTORE_PASSWORD` · ถ้าไม่มี workflow จะเซ็นด้วยกุญแจ debug ชั่วคราว (ติดตั้งได้ แต่รุ่นใหม่ต้องถอนรุ่นเก่าก่อน)

## สร้างแอป
GitHub Actions `.github/workflows/license-tool-apk.yml` (ทำงานเฉพาะเมื่อมีการแก้ไฟล์ใน `license-tool/`) รัน `python3 build.py` แล้วสร้าง APK เก็บเป็น artifact `Jet_License-apk` (**ไม่สร้าง Release/tag** เพื่อไม่ไปปนกับระบบอัปเดตของ Jet Flash ซึ่งอ่าน `version.json` และ Releases ของ repo นี้)
- เปลี่ยนหน้าตา/การทำงาน: แก้ `html/template.html` → `python3 build.py` → เพิ่มเลข `VERSION` (ของโฟลเดอร์นี้ ไม่ใช่ `VERSION` ที่รากของ repo)
- `build.py` สร้าง `dist/Jet_License_Mobile.html` (เปิดในเบราว์เซอร์มือถือได้เหมือนกัน) และ `android/app/src/main/assets/index.html`
- ไอคอน: `python3 tools/make_icons.py`
