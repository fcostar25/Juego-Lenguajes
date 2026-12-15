# Cómo usar el caballero en tu escena

1. Arrastra `Jugador.prefab` y `HUDJugador.prefab` a la escena.
2. En la Main Camera agrega `CamaraSeguimiento`, asigna el Jugador en **Objetivo** y define **Limites** (x, y, ancho, alto).
3. El suelo debe estar en el layer **Ground** y tener Collider2D. El jugador ya usa el layer y tag **Player**.

Los sprites van a 16 píxeles por unidad: el caballero mide 1 unidad de alto.

## Activar o quitar habilidades por nivel (Inspector)
- `JugadorMovimiento`: **Puede Dash**, **Puede Doble Salto**
- `JugadorCombate`: **Tiene Espada**, **Tiene Arco**, daño, alma máxima

## Conectar con enemigos, HUD o GameManager
- Para que algo reciba espadazos y flechas, implementa `IDanable` (espacio de nombres `JuegoLenguajes.Comun`).
- Para herir al jugador: `JugadorVida.Actual.RecibirDano(1, transform.position)`; para pinchos: `DanoDePeligro(1)`.
- Punto de guardado: `JugadorVida.Actual.PuntoReaparicion = posicion`.
- Eventos: `OnVidaCambiada`, `OnMuerte`, `OnReaparecer` (JugadorVida) y `OnAlmaCambiada` (JugadorCombate).

## Controles
A/D o flechas: mover · Espacio: saltar · J o clic izquierdo: espada (con W arriba, S en el aire abajo) · K o clic derecho: arco · L o Shift: dash · Q mantenida: curarse · S + Espacio: bajar de un tablón. También funciona con mando.

## Cambiar de nivel
`TransicionNiveles.Ir("Nivel3")` funde a negro, carga la escena y muestra la tarjeta con el nombre del nivel. Los textos de las tarjetas están al inicio de `Scripts/Comun/Transicion/TransicionNiveles.cs`.

## Vida
Se cuenta en medios corazones (5 corazones = 10). `RecibirDano(1, origen)` quita un corazón; `RecibirMedios(1, origen)` quita medio.
Los corazones y el alma extra que se consiguen pasan al siguiente nivel (`ProgresoJugador`) y se borran al volver al menú.

## Los tres niveles usan este mismo jugador
- **Nivel1**: `Superficie.JugadorVida/Movimiento/Arco` son puentes hacia el jugador común. La escena se genera con el menú *Jorge > Construir Nivel Superficie*.
- **Nivel2**: menú *Cueva > Reconstruir nivel*.
- **Nivel3**: `Jugador.cs` es el puente. *Fernando > Adaptar Nivel3* vuelve a crear lo que está dentro del objeto `Mejoras`.

Cada menú regenera su parte: lo que muevas a mano ahí dentro se pierde si lo vuelves a ejecutar.
