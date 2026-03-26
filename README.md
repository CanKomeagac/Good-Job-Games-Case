## Uygulanan Özellikler
- 2+ blok ile çalışan collapse / blast mekaniği
- Blokların üstten spawn olup aşağı doğru düşmesi
- Grup büyüklüğüne göre ikon seviyeleri (A / B / C)
- Deadlock (hamle kalmaması) tespiti
- Rastgele tekrarlar yerine deterministik shuffle çözümü
- Deadlock durumunda shuffle paneli
- Test amaçlı özel shuffle test leveli

## Performans
- Rigidbody / fizik sistemi kullanmadım.
- Düşme animasyonları manuel pozisyon interpolasyonu ile yaptım.
- Tile, balon ve VFX için object pooling kullandım.
- Oyun sırasında allocation minimumda tuttum.

## Notlar
- UI kısmını öncelik tutmadığım için güzel olmadığının farkındayım.
- Projeyi Library klasörü hariç paylaştım.
- Free Asset kullandım.
- Deadlock test edilmesi için Shuffle Button Level ayarladım. Level kısmında görebilirsiniz.

Teşekkürler
Can Kömeağaç