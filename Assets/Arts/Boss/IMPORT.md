# Boss + enemy VFX sheets (2026-11-27)

All sheets: Sprite Mode Multiple, Grid By Cell Size, PPU 320, Filter Bilinear, Compression None, Max Size 4096.

| Sheet | Cell | Frames | Pivot | Frame time |
|---|---|---|---|---|
| Boss_Idle | 640 | 4 | (0.5, 0.12) | 111 ms |
| Boss_Run | 640 | 6 | (0.5, 0.12) | 111 ms |
| Boss_Attack | 640 | 5 | (0.5, 0.12) | 111 ms (hold timing set in code) |
| Boss_ComboWombo | 640 | 17 | (0.5, 0.12) | 111 ms |
| Boss_Jump_Attack | 640 | 10 | (0.5, 0.12) | 111 ms |
| Boss_Cast | 640 | 4 | (0.5, 0.12) | 250 ms |
| Boss_Die | 640 | 8 | (0.5, 0.12) | 111 ms |
| Boss_SlashCombo1/2/3 | 640 | 1 each | (0.5, 0.12), drawn aligned over boss frame | - |
| Boss_Projectile (">") | 640 | 3 | centre | 111 ms |
| Boss_JumpSlam_Projectile | 640 | 1 | centre | - |
| FX_Death_Particle | 320 | 1 | centre | - |
| Enemy_Melee_Slash / Enemy_Swipe_Attack / Enemy_Muscle_Flash / Enemy_Projectile_Bullet | 320 | 1 | centre | - |

VFX/projectiles are pure white (RGB forced to white, alpha kept) for code tinting/glow.
Enemy_Projectile_Bullet came as an mp4 (white on black); converted luminance -> alpha.
Per-sheet data: sheets.json. Previews: ../../preview/boss/*.gif and ALL_check.png.
