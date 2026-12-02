# Jet Flash

โปรแกรม ECU tool สำหรับรถที่ขายในไทย (VB.NET, J2534) — By เปรียว จูนเนอร์

## ฟังก์ชัน
- เมนูยี่ห้อ/รุ่นรถในไทย (กระบะ/เก๋ง) เลือกแล้วตั้งโปรโตคอล (K-line / CAN) อัตโนมัติ
- อ่านโวลต์แบตจากกล่องจริง (J2534 READ_VBATT)
- อ่าน DTC / ลบ DTC (K-line KWP2000 + CAN ISO15765), ข้อมูล ECU
- เปิด/บันทึกไฟล์ .bin, checksum, อ่านรหัสกล่อง
- หลอดแสดง % ตอนดูด/อัด, UI สเกลตามขนาดจอ
- ระบบ License ผูกเครื่อง (HMAC), เมนูแอดมิน + ตัวออก License ในแอป
- ตรวจอัปเดต + auto-update (โหลด+ติดตั้งทับในโปรแกรม)

## ปล่อยเวอร์ชันใหม่ (อัตโนมัติด้วย GitHub Actions)
1. แก้โค้ด `JetFlash.vb` ในเครื่อง → commit + push ขึ้น repo (branch main)
2. GitHub → Releases → **Draft a new release**
3. ตั้ง tag เช่น `v1.3.2` → เขียน release note → **Publish**
4. GitHub Actions จะ build `JetFlash.exe` ให้อัตโนมัติ, แนบขึ้น release, และอัปเดต `version.json`
5. ลูกค้าเปิดโปรแกรม → เด้งเตือน → โหลดติดตั้งทับเอง

> เลขเวอร์ชันในโปรแกรมดึงจาก tag อัตโนมัติ (ไม่ต้องแก้ `VERSION` ในโค้ด)

## ตั้งค่าครั้งเดียว (จำเป็น)
เพิ่ม repository secret ชื่อ **`LICENSE_SECRET`** ที่
Settings → Secrets and variables → Actions → New repository secret
ค่าต้องตรงกับ `const SECRET` ในไฟล์ `JetFlash_License.html` (ตัวออก License ฝั่งร้าน)

ซอร์สในนี้เก็บ SECRET เป็น `__SECRET__` (placeholder) — กุญแจจริงอยู่ใน Actions secret เท่านั้น

## ไฟล์
- `JetFlash.vb` — ซอร์สโปรแกรม
- `JetFlash.vbproj` — ไฟล์โปรเจกต์ (ใช้ build)
- `.github/workflows/release.yml` — build + release อัตโนมัติ
- `version.json` — เวอร์ชันล่าสุด (โปรแกรมอ่านเพื่อตรวจอัปเดต, Actions อัปเดตให้เอง)
