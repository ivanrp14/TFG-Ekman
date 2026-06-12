UNITY CANYON TERRAIN TEXTURES

Incluye:
- T_CanyonSand: suelo base del cañón.
- T_RedSandstoneCliff: paredes rojas y pendientes.
- T_LooseCanyonGravel: bordes, piedras y zonas peligrosas.
- T_DarkCanyonCrevice: grietas, sombra y paredes muy verticales.
- T_PaleDesertDust: zonas altas secas y planas.
- T_WeatheredWood_Plank: material opcional para la tabla/puente.

Importación Unity:
- BaseColor: Texture Type = Default.
- Normal: Texture Type = Normal Map.
- Roughness: opcional; en URP puedes usarlo con un shader compatible o dejar Smoothness bajo.

Tile Size recomendado en Terrain Layer:
- CanyonSand: 8 x 8
- RedSandstoneCliff: 12 x 12
- LooseCanyonGravel: 4 x 4
- DarkCanyonCrevice: 10 x 10
- PaleDesertDust: 14 x 14

Reglas recomendadas para Procedural Terrain Painter:
1. PaleDesertDust: pendiente 0-12 grados, zonas altas.
2. CanyonSand: pendiente 0-25 grados, suelo general.
3. LooseCanyonGravel: pendiente 10-35 grados, bordes y caminos.
4. RedSandstoneCliff: pendiente 35-75 grados.
5. DarkCanyonCrevice: pendiente 65-90 grados o zonas bajas/sombrías.

Consejo VR:
No pongas normales demasiado fuertes ni demasiada textura pequeña, porque en Quest/VR puede parpadear o verse ruidoso.
