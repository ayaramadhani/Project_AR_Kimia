# Atomika — Game Edukasi Kimia Berbasis Augmented Reality

**Atomika** adalah aplikasi permainan edukasi kimia interaktif berbasis *Augmented Reality* (*marker-based AR*) untuk perangkat Android. Mengusung konsep visual **Jurnal Alkemis** (*Alchemist Journal*), Atomika membantu pelajar memahami struktur atom serta proses pembentukan senyawa kimia secara visual melalui pemindaian kartu fisik.

Proyek ini dikembangkan untuk mendukung literasi sains yang interaktif dan mudah diakses sesuai tujuan **SDG 4 (*Quality Education*)**.

---

## Fitur Utama

* **Eksplorasi Atom 3D (*AR Card Scanning*):** Memindai kartu unsur fisik untuk menampilkan model 3D atom secara *real-time*.
* **Sintesis Senyawa (*Compound Crafting*):** Menggabungkan beberapa kartu unsur dan mengatur jumlah atom (*counter*) untuk membentuk molekul senyawa
* **Ensiklopedia Interaktif:** Buku panduan digital di dalam aplikasi yang memuat detail serta karakteristik tiap unsur maupun senyawa.
* **Mode Quiz:**
  * 15 soal pilihan ganda yang diacak tanpa duplikat dari bank soal lokal (25 soal).
  * Umpan balik jawaban langsung dengan indikator visual dan jeda otomatis 1,5–2 detik antar soal.
  * Sistem penilaian skala `0–100` dengan penyimpanan **Nilai Tertinggi (*High Score*)** secara persisten di penyimpanan lokal perangkat.

---

## Panduan Kartu Marker Fisik

* **Cara Penggunaan:**
  1. Buka aplikasi **Atomika** di perangkat Android dan pilih mode eksplorasi AR.
  2. Arahkan kamera ke permukaan kartu marker dengan pencahayaan ruangan yang merata.
  3. Letakkan beberapa kartu secara berdampingan dan gunakan panel penggabungan untuk membentuk senyawa kimia baru.

---

## Teknologi yang Digunakan

* **Game Engine:** Unity (C#)
* **AR SDK:** Vuforia Engine
* **3D Modeling:** Blender
* **UI/UX & Desain Kartu:** Figma
