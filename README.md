# Santa Kart 3D — Grand Prix del Polo Norte

Videojuego 3D navideño de carreras estilo *Mario Kart* desarrollado en **Unity 6 (`6000.6.3f1`, URP)** con C# y **Unity Input System**.

## Características principales
- **Circuito cerrado Grand Prix del Polo Norte (463 m):** pista helada con mapas de normales, bordes de bastón de caramelo, arco de meta luminoso, 6 Turbo Boost Pads, rampas, 12 Cajas de Objetos Sorpresa, 16 regalos coleccionables y aldea navideña con cabañas iluminadas, pinos decorados, muñecos de nieve, montañas 360°, nieve cayendo y Aurora Boreal animada.
- **Físicas estilo Mario Kart (`PlayerMovement.cs`):** aceleración/freno, inclinación del trineo, galope de Rudolph y **derrape con Mini-Turbo de 3 niveles** (azul → naranja → morado).
- **Objetos Sorpresa (`ItemBox.cs`):**
  - **Turbo Estrella:** máxima velocidad, invulnerabilidad y sin frenado fuera de pista.
  - **Bola de Nieve:** proyectil guiado que hace girar y frena a los rivales.
  - **Escudo de Hielo:** barrera que absorbe impactos.
- **IA de Carreras y Enemigo NavMesh:** 3 karts rivales (*El Grinch*, *Muñeco Turbo* y *Duende Veloz*) compitiendo por el podio en 3 vueltas + guardián Grinch con máquina de estados (`Patrullar`, `Perseguir`, `Atacar`, `Regresar`) sobre `NavMeshSurface`.
- **Menús, HUD y Audio Procedural:** Menú Principal en vivo (`50cc / 100cc / 150cc`), cuenta regresiva `3-2-1-¡YA!`, HUD con posición, vueltas, velocímetro, barra de derrape/turbo, ranura de objeto, **minimapa en tiempo real**, pausa, pantalla de podio y música/efectos generados proceduralmente.

## Controles
- **`W / S`** o **Flechas ↑ / ↓**: Acelerar / Frenar y reversa
- **`A / D`** o **Flechas ← / →**: Girar
- **`Espacio`**: Saltar / Mantener al girar para **Derrapar (Mini-Turbo)**
- **`Shift`** o **`E`**: Usar Objeto Sorpresa
- **`Esc`** o **`P`**: Pausa
- **`R`**: Reiniciar carrera al finalizar

## Cómo abrir y jugar
1. Abre este proyecto con **Unity 6 (`6000.6.3f1` o compatible con URP)**.
2. Abre la escena `Assets/Scenes/Nivel01.unity`.
3. Pulsa **Play** en el editor, elige tu categoría (`50cc / 100cc / 150cc`) y haz clic en **¡EMPEZAR CARRERA!**.
