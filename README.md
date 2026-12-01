# Jet Flash

โปรแกรม ECU tool สำหรับรถที่ขายในไทย (VB.NET, J2534) — By เปรียว จูนเนอร์

## ฟังก์ชัน
- เมนูยี่ห้อ/รุ่นรถในไทย (กระบะ/เก๋ง) เลือกแล้วตั้งโปรโตคอล (K-line / CAN) อัตโนมัติ
- อ่านโวลต์แบตจากกล่องจริง (J2534 READ_VBATT)
- อ่าน DTC / ลบ DTC (K-line KWP2000 + CAN ISO15765), ข้อมูล ECU
- เปิด/บันทึกไฟล์ .bin, checksum, อ่านรหัสกล่อง
- ระบบ License ผูกเครื่อง, เมนูแอดมิน (ตั้ง LINE/เบอร์ร้าน)
- ตรวจอัปเดตในตัว (อ่าน `version.json` จาก repo นี้)

## ระบบอัปเดต
โปรแกรมจะอ่านไฟล์ `version.json` ใน repo นี้เพื่อเช็คเวอร์ชันล่าสุด

`version.json`:
```json
{"version":"1.2.0","url":"https://github.com/preay25715-a11y/JetFlash/releases"}
```

### วิธีออกเวอร์ชันใหม่
1. แก้โค้ด Jet Flash แล้วบัมป์ค่า `VERSION` ในโค้ด
2. Build Release แล้วอัป `JetFlash.exe` ขึ้นหน้า Releases
3. อัปเดตเลข `version` ใน `version.json` ให้ตรงกัน
4. ลูกค้าเปิดโปรแกรมจะเด้งเตือนอัปเดตอัตโนมัติ

> หมายเหตุ: ตัว Publisher (ออก version.json) ใช้ GitHub token — เก็บไว้ที่ร้านเท่านั้น ห้ามแจกลูกค้า
