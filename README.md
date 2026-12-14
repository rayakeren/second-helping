# Second Helping

Visual novel roguelite (vertical slice). Pemain adalah tamu di jamuan makan malam tahun 1920-an yang selalu berakhir dengan insiden di tengah malam. Malam itu terus berulang, dan yang terbawa ke malam berikutnya hanyalah apa yang sudah pemain ketahui.

Proyek mata kuliah Workshop Kecerdasan Buatan Generatif untuk Game, PENS.

## Kelompok Be FRR

| Nama | NRP |
|---|---|
| Muhammad Raya Ramadan | 5224600110 |
| Rafie Mujahidul Husna | 5224600091 |
| M. Fahril Ilmi | 5224600104 |

## Menjalankan project

- Unity **6000.3.9f1** (2D, URP)
- Buka folder ini lewat Unity Hub (Add project from disk). Pembukaan pertama butuh beberapa menit karena `Library/` dibuat ulang.
- Build target: WebGL

## Struktur folder

| Folder | Isi |
|---|---|
| `Assets/Art/Characters` | Sprite tamu (Fooocus, background dihapus) |
| `Assets/Art/Backgrounds` | Background adegan |
| `Assets/Art/UI` | Ikon dan elemen UI |
| `Assets/Resources/Audio` | Musik latar (Suno) dan efek suara (ElevenLabs), dimuat lewat nama file; node dialog bisa memutar efek dengan field `"sfx"` |
| `Assets/Resources/Dialogue` | Naskah dialog per adegan (JSON) |
| `Assets/Scripts` | Kode game |
| `Assets/Scenes` | Scene |

## Link

- Playable build (itch.io): _belum ada_
- Playlist video tutorial (YouTube): _belum ada_
