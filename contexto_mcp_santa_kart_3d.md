# Contexto Maestro para Desarrollo en Unity vía MCP: "Santa Kart 3D"

## 1. Rol y Reglas de Operación para el Agente (Antigravity + Unity MCP)
Actúa como un desarrollador senior de Unity (URP / C#) conectado al editor mediante **MCP for Unity (`CoplayDev/unity-mcp`)**.
Tu objetivo es construir un prototipo funcional, completo y sin errores de compilación de un videojuego 3D navideño estilo *Mario Kart* ("El Trineo de Santa"), cumpliendo estrictamente con los requisitos técnicos académicos detallados abajo.

### Reglas estrictas de ejecución:
1. **Inspecciona antes de actuar:** Primero revisa la escena activa, la estructura de carpetas y la consola de Unity.
2. **Ejecución por fases:** Trabaja fase por fase. Al terminar cada fase, verifica la consola de Unity para asegurar **0 errores de compilación**.
3. **Sistema de Entrada:** Utiliza el nuevo **Unity Input System (`UnityEngine.InputSystem`)** en los scripts de movimiento.
4. **No elimines recursos existentes sin avisar:** Mantén el orden en la jerarquía usando objetos vacíos como contenedores (`Escenario`, `Obstaculos`, `Regalos`, `PuntosPatrulla`).
5. **Prototipado visual limpio:** Como no hay modelos externos importados inicialmente, construye los elementos (Trineo de Santa, Árboles de Navidad, Muñecos de Nieve, Regalos, Enemigo) combinando primitivas 3D con materiales URP de colores vibrantes y contrastantes para que el juego se vea atractivo desde el primer minuto.

---

## 2. Concepto del Juego: "El Trineo de Santa" (Estilo Mario Kart Navideño)
- **Temática:** Navidad / Polo Norte nocturno o nevado.
- **Jugador:** Santa Claus conduciendo su trineo rojo (con detalle de reno al frente y estelas opcionales).
- **Mecánica principal:** Conducir el trineo por una pista/arena nevada con rampas y plataformas de hielo, esquivar obstáculos navideños, recolectar todos los regalos (`Regalos`) y escapar de un NPC enemigo (El Grinch / Muñeco de Nieve Malvado) que patrulla la zona.
- **Condición de Victoria:** Recoger todos los regalos del nivel.
- **Condición de Derrota:** Perder todas las vidas al ser atacado por el enemigo (o quedarse sin tiempo).

---

## 3. Arquitectura y Estructura del Proyecto (Obligatorio)
Asegúrate de crear y respetar esta estructura dentro de `Assets/`:
```text
Assets/
├── Scenes/
│   └── Nivel01.unity
├── Scripts/
│   ├── PlayerMovement.cs
│   ├── PlayerStats.cs
│   ├── CameraFollow.cs
│   ├── EnemyAI.cs
│   ├── GiftCollectible.cs
│   └── GameManager.cs
├── Materials/
│   ├── MatNieve (Blanco/Azul muy claro - Suelo)
│   ├── MatHielo (Cian brillante - Plataformas/Rampas)
│   ├── MatTrineoRojo (Rojo navideño - Player)
│   ├── MatOro (Amarillo/Dorado - Detalles del trineo / Regalos)
│   ├── MatPinoVerde (Verde oscuro - Árboles)
│   ├── MatMadera (Café - Troncos / Cabañas)
│   ├── MatEnemigo (Rojo intenso o Verde Grinch - Enemy)
│   └── MatObstaculo (Naranja/Morado o Blanco nieve - Obstáculos)
└── Prefabs/
```

---

## 4. Plan de Implementación por Fases (Ejecutar en Orden)

### FASE 1: Escenario, Plataformas y Obstáculos Navideños
1. **Suelo (`Suelo`):**
   - Crear un `Plane` en posición `(0, 0, 0)` con escala `(6, 1, 6)` (amplio para conducir el trineo cómodamente). Asignar `MatNieve`.
2. **Plataformas / Rampas de Hielo (Mínimo 3, requisito obligatorio):**
   - Crear dentro de un contenedor `Plataformas`:
     - `Plataforma01`: Cubo en `(0, 0.5, 10)`, escala `(6, 1, 6)`, material `MatHielo`.
     - `Plataforma02`: Cubo en `(5, 1.5, 18)`, escala `(6, 1, 6)`, material `MatHielo`.
     - `Plataforma03`: Cubo en `(0, 2.5, 26)`, escala `(6, 1, 6)`, material `MatHielo`.
   - *Opcional:* Agregar cubos inclinados (rotación en X de `-15°`) frente a las plataformas para que funcionen como rampas estilo Mario Kart, manteniendo la posibilidad de saltar con Espacio.
3. **Obstáculos Navideños (Mínimo 5, requisito obligatorio):**
   - Crear dentro de un contenedor `Obstaculos` (todos deben tener su `Collider` activo):
     - Al menos **3 Árboles de Navidad** (cilindro café como tronco + cubos/esferas/cápsulas verdes apiladas).
     - Al menos **2 Muñecos de Nieve o Bloques de Hielo** (esferas blancas apiladas o cubos/cilindros).
     - **Paredes o pasillos de hielo** que obliguen tanto al jugador como al enemigo (NavMesh) a rodearlos.

---

### FASE 2: Jugador (`Player` - Trineo de Santa) y Cámara
1. **Objeto `Player`:**
   - Crear un objeto `Player` en `(0, 2, 0)` con componente **`CharacterController`** (sin `Rigidbody` y sin `CapsuleCollider` duplicado, cumpliendo la práctica).
   - **Visual del Trineo (hijos de `Player` sin colisionadores que estorben):**
     - Base del trineo (Cubo rojo `MatTrineoRojo` escala `1.2, 0.5, 2`).
     - Asiento/Santa (Cápsula/Esfera roja y blanca).
     - Patines del trineo (2 cubos delgados dorados `MatOro` abajo).
     - Reno al frente (pequeño cubo café `MatMadera` adelante del trineo).
2. **Script `PlayerMovement.cs`:**
   - Usar `UnityEngine.InputSystem` (`Keyboard.current`).
   - Permitir movimiento fluido con **WASD** (con rotación suave del trineo hacia la dirección de movimiento para darle sensación de kart) y **Salto con Barra Espaciadora** usando `CharacterController.Move()` y gravedad (`-9.81f`).
   - Parámetros públicos: `velocidad = 10f`, `velocidadRotacion = 10f`, `fuerzaSalto = 2.5f`, `gravedad = -15f`.
3. **Script `PlayerStats.cs`:**
   - Administrar vidas del jugador (`vidasMaximas = 3`, `vidasActuales = 3`).
   - Método público obligatorio: `public void RecibirDanio(int danio)` (requerido por `EnemyAI.cs`).
   - Incluir un breve tiempo de invulnerabilidad tras recibir daño y notificar al `GameManager` para actualizar la UI o activar Game Over si `vidasActuales <= 0`.
4. **Cámara en Tercera Persona (`CameraFollow.cs`):**
   - Asignar a `Main Camera`.
   - Campos: `Transform objetivo` (asignar `Player`), `Vector3 distancia = new Vector3(0, 6, -10)`, `float suavidad = 5f`.
   - Usar `LateUpdate()` con `Vector3.Lerp` y `transform.LookAt(objetivo.position)`.

---

### FASE 3: Sistema de Regalos Coleccionables y UI (`GameManager`)
1. **Regalos (`GiftCollectible.cs`):**
   - Crear un contenedor `Regalos` con al menos **6 a 8 cajas de regalo** (Cubos con `MatOro` o colores llamativos, `BoxCollider` con `Is Trigger = true`) distribuidos por el suelo y sobre las plataformas (`Plataforma01`, `Plataforma02`, `Plataforma03`).
   - El script hace rotar suavemente el regalo y, al entrar en contacto con `Player` (`OnTriggerEnter`), suma 1 al `GameManager` y destruye el regalo.
2. **Interfaz de Usuario (UI) y `GameManager.cs`:**
   - Crear un `Canvas` sencillo que muestre:
     - **Regalos:** `Regalos: 0 / X`
     - **Vidas:** `Vidas: 3`
     - **Tiempo:** Temporizador (ej. `02:00` en cuenta regresiva).
     - Paneles simples de **¡Victoria! (Todos los regalos recogidos)** y **Game Over** con opción de reiniciar la escena (`SceneManager.LoadScene`).

---

### FASE 4: NPC Enemigo con NavMesh y Máquina de Estados (FSM)
Esta fase debe cumplir **exactamente** con los requisitos de la práctica de IA:
1. **NavMesh (`Navigation`):**
   - Verificar que el paquete `AI Navigation` (`com.unity.ai.navigation`) esté instalado.
   - Crear un objeto vacío `Navigation` con el componente `NavMeshSurface` (`Collect Objects = All Game Objects`, `Agent Type = Humanoid`).
   - **Nota importante:** Si MCP no puede presionar el botón `Bake` automáticamente, avisar al usuario para que haga clic en `Bake` en el Inspector de `Navigation`.
2. **Puntos de Patrulla (`PuntosPatrulla`):**
   - Crear objeto vacío `PuntosPatrulla` con 3 hijos vacíos sobre la superficie plana navegable:
     - `Punto01` en `(-10, 0, 5)`
     - `Punto02` en `(10, 0, 5)`
     - `Punto03` en `(10, 0, -10)`
3. **Objeto `Enemy` (Grinch / Muñeco Malvado):**
   - Crear una `Capsule` renombrada como `Enemy` en una zona plana del suelo (ej. `(10, 1, 5)`), asignar `MatEnemigo`.
   - Mantener `CapsuleCollider` (NO agregar `CharacterController` ni `Rigidbody`).
   - Agregar `NavMeshAgent` con: `Speed = 3.5`, `Angular Speed = 360`, `Acceleration = 8`, `Stopping Distance = 0.5`, `Radius = 0.5`, `Height = 2`.
4. **Script `EnemyAI.cs` (Máquina de Estados Finitos):**
   - Implementar el `enum EstadoEnemigo { Patrullar, Perseguir, Atacar, Regresar }`.
   - Campos serializados:
     - `Transform jugador` (asignar `Player`)
     - `Transform[] puntosPatrulla` (asignar `Punto01`, `Punto02`, `Punto03`)
     - `rangoDeteccion = 8f`, `rangoPerdida = 12f`, `rangoAtaque = 1.8f`
     - `velocidadPatrulla = 3f`, `velocidadPersecucion = 5f`
     - `danio = 1`, `tiempoEntreAtaques = 2f`
   - Transiciones exactas:
     - `Patrullar` -> `Perseguir` (si distancia <= `rangoDeteccion`)
     - `Perseguir` -> `Atacar` (si distancia <= `rangoAtaque`) o `Regresar` (si distancia > `rangoPerdida`)
     - `Atacar` -> llama a `estadisticasJugador.RecibirDanio(danio)` cada `tiempoEntreAtaques`, vuelve a `Perseguir` si se aleja o `Regresar` si escapa.
     - `Regresar` -> vuelve al punto de patrulla actual y cambia a `Patrullar` al llegar (o a `Perseguir` si detecta al jugador de nuevo).
   - Mostrar cambios de estado con `Debug.Log("Estado enemigo: " + estadoActual);`.

---

## 5. Checklist de Verificación Final
Al terminar todas las fases, el agente debe comprobar e informar al usuario:
- [ ] Consola de Unity libre de errores de compilación.
- [ ] Escena guardada en `Assets/Scenes/Nivel01.unity`.
- [ ] `Player` se mueve con WASD, salta con Espacio y tiene `PlayerStats`.
- [ ] `Main Camera` tiene `CameraFollow` apuntando a `Player`.
- [ ] Existen mínimo 3 plataformas y 5 obstáculos con Colliders y materiales asignados.
- [ ] `Enemy` tiene `NavMeshAgent` y `EnemyAI` con las referencias (`jugador` y `puntosPatrulla`) correctamente enlazadas en el Inspector.
- [ ] Recordar al usuario hacer `Bake` en `Navigation` (si no se hizo vía código) y realizar un `git commit` de los cambios.